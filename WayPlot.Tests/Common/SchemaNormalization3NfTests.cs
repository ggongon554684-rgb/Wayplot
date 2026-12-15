using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Campaigns;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.infrastructure.Data;
using WayPlot.infrastructure.Identity;
using Xunit;
using System.Data;

namespace WayPlot.Tests.Common;

/// <summary>
/// Pins the Practical 3NF schema invariants across BOTH MasterDbContext and TenantDbContext, plus
/// round-trip domain behavior for the normalized junction and lookup tables. No live database needed.
/// </summary>
public sealed class SchemaNormalization3NfTests
{
    private static MasterDbContext CreateMasterContext()
    {
        var options = new DbContextOptionsBuilder<MasterDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master_3NF_ModelTest;Trusted_Connection=True")
            .Options;
        return new MasterDbContext(options);
    }

    private static TenantDbContext CreateTenantContext()
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Tenant_3NF_ModelTest;Trusted_Connection=True")
            .Options;
        return new TenantDbContext(options, new SystemUser(), new FixedClock());
    }

    // ---- Master 3NF (M-01, M-02) ---------------------------------------------------------------

    [Fact]
    public void Master_model_removes_duplicate_tenant_billing_columns_and_dead_user_branch_id()
    {
        using var db = CreateMasterContext();

        var tables = db.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(11, tables.Count);

        var tenant = db.Model.FindEntityType(typeof(Tenant))!;
        Assert.Null(tenant.FindProperty("PlanId"));
        Assert.Null(tenant.FindProperty("ExpiresAtUtc"));
        Assert.DoesNotContain(tenant.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Plan));

        var user = db.Model.FindEntityType(typeof(AppUser))!;
        Assert.Null(user.FindProperty("BranchId"));

        var reg = db.Model.FindEntityType(typeof(TenantRegistration))!;
        Assert.Contains(reg.GetForeignKeys(), fk =>
            fk.PrincipalEntityType.ClrType == typeof(AppUser)
            && fk.Properties.Single().Name == nameof(TenantRegistration.ReviewedByUserId)
            && fk.DeleteBehavior == DeleteBehavior.Restrict);

        var pendingEmailUx = reg.GetIndexes().Single(i => i.GetDatabaseName() == "UX_TenantRegistrations_PendingEmail");
        Assert.True(pendingEmailUx.IsUnique);
        Assert.Equal("[Status] = N'Pending'", pendingEmailUx.GetFilter());

        var tenantIdUx = reg.GetIndexes().Single(i => i.GetDatabaseName() == "UX_TenantRegistrations_TenantId");
        Assert.True(tenantIdUx.IsUnique);
        Assert.Equal("[TenantId] IS NOT NULL", tenantIdUx.GetFilter());
    }

    // ---- Tenant 3NF (36 tables, BranchCommissionSplits + 4 business-rule M:N junctions, constraints) ---

    [Fact]
    public void Tenant_model_has_exactly_36_tables_with_no_cascade_deletes_and_text_enums()
    {
        using var db = CreateTenantContext();

        var tables = db.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(36, tables.Count);

        // Verify all 11 normalized/Tier-C tables exist.
        string[] newTables =
        [
            "ActionDismissals",
            "BranchCommissionSplits",
            "CommissionRuleVersions",
            "CommissionRuleAgentOverrides",
            "CommissionRuleParcelOverrides",
            "ExternalReferrers",
            "ContactReferrals",
            "Utilities",
            "ParcelUtilities",
            "CampaignFilterParcels",
            "CampaignFilterTemperatures"
        ];
        foreach (var table in newTables)
            Assert.Contains(table, tables);

        // History is kept: zero cascade deletes anywhere in the tenant model.
        foreach (var fk in db.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);

        // New enums are stored as text, never integers.
        Assert.Equal("nvarchar(30)", db.Model.FindEntityType(typeof(ContactReferral))!
            .FindProperty(nameof(ContactReferral.Kind))!.GetColumnType());
        Assert.Equal("nvarchar(30)", db.Model.FindEntityType(typeof(ReferralBonus))!
            .FindProperty(nameof(ReferralBonus.ReferrerKind))!.GetColumnType());
        Assert.Equal("nvarchar(30)", db.Model.FindEntityType(typeof(Commission))!
            .FindProperty(nameof(Commission.RecipientKind))!.GetColumnType());
        Assert.Equal("nvarchar(30)", db.Model.FindEntityType(typeof(CampaignFilterTemperature))!
            .FindProperty(nameof(CampaignFilterTemperature.Temperature))!.GetColumnType());
        Assert.Equal("nvarchar(30)", db.Model.FindEntityType(typeof(CommissionRuleVersionRecord))!
            .FindProperty(nameof(CommissionRuleVersionRecord.CommissionType))!.GetColumnType());
        Assert.Equal("nvarchar(30)", db.Model.FindEntityType(typeof(CommissionRuleVersionRecord))!
            .FindProperty(nameof(CommissionRuleVersionRecord.PayableTiming))!.GetColumnType());
    }

    [Fact]
    public void BranchId_exists_only_on_the_seven_root_tables_and_every_one_has_a_Branch_FK()
    {
        using var db = CreateTenantContext();

        var expectedRoots = new HashSet<string>(StringComparer.Ordinal)
        {
            "Staffs", "Parcels", "Contacts", "Leads", "Deals", "Campaigns", "ServiceCases",
            "BranchCommissionSplits"
        };

        foreach (var entity in db.Model.GetEntityTypes())
        {
            var tableName = entity.GetTableName()!;
            var branchProp = entity.FindProperty("BranchId");
            if (expectedRoots.Contains(tableName))
            {
                Assert.NotNull(branchProp);
                Assert.Contains(entity.GetForeignKeys(), fk =>
                    fk.PrincipalEntityType.ClrType == typeof(Branch)
                    && fk.Properties.Single().Name == "BranchId");
            }
            else
            {
                Assert.True(branchProp is null, $"Table {tableName} should not carry redundant BranchId.");
            }
        }
    }

    [Fact]
    public void Tenant_constraints_and_dropped_columns_match_all_approved_3NF_findings()
    {
        using var db = CreateTenantContext();
        var model = db.GetService<IDesignTimeModel>().Model;

        // N-03 & N-04: Referrer exclusive arc.
        var contact = model.FindEntityType(typeof(Contact))!;
        Assert.Null(contact.FindProperty("ReferrerContactId"));
        Assert.Null(contact.FindProperty("ReferrerStaffId"));
        Assert.Null(contact.FindProperty("ReferrerName"));
        Assert.Null(contact.FindProperty("ReferrerPhone"));

        var contactReferral = model.FindEntityType(typeof(ContactReferral))!;
        Assert.Contains(contactReferral.GetCheckConstraints(), c => c.Name == "CK_ContactReferrals_ExactlyOneReferrer");
        Assert.Contains(contactReferral.GetIndexes(), i => i.GetDatabaseName() == "UX_ContactReferrals_ContactId" && i.IsUnique);

        var bonus = model.FindEntityType(typeof(ReferralBonus))!;
        Assert.Contains(bonus.GetCheckConstraints(), c => c.Name == "CK_ReferralBonuses_ExactlyOneReferrer");
        Assert.Contains(bonus.GetIndexes(), i => i.GetDatabaseName() == "UX_ReferralBonuses_DealId" && i.IsUnique);
        Assert.Contains(bonus.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Contact));
        Assert.Contains(bonus.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Staff));
        Assert.Contains(bonus.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(ExternalReferrer));

        // N-06 & N-18: Campaigns and CampaignAudience cleanup.
        var campaign = model.FindEntityType(typeof(Campaign))!;
        Assert.Null(campaign.FindProperty("AudienceJson"));
        Assert.Null(campaign.FindProperty("RecipientCount"));
        Assert.NotNull(campaign.FindProperty(nameof(Campaign.AudienceFilterSet)));
        Assert.NotNull(campaign.FindProperty(nameof(Campaign.AudienceFilterSource)));

        var audience = model.FindEntityType(typeof(CampaignAudienceMember))!;
        Assert.Null(audience.FindProperty("Channel"));
        Assert.Null(audience.FindProperty("ConsentSnapshotAtUtc"));
        Assert.DoesNotContain(audience.GetIndexes(), i => i.GetDatabaseName() == "UX_CampaignAudience_Campaign_Contact_Channel");
        Assert.Contains(audience.GetIndexes(), i => i.GetDatabaseName() == "UX_CampaignAudience_Campaign_Contact" && i.IsUnique);

        // N-08: LandownerPayouts drops transitive OwnerId.
        var payout = model.FindEntityType(typeof(LandownerPayout))!;
        Assert.Null(payout.FindProperty("OwnerId"));

        // N-10: Parcel Utilities M:N junction.
        var parcel = model.FindEntityType(typeof(Parcel))!;
        Assert.Null(parcel.FindProperty("Utilities"));
        Assert.Contains(model.FindEntityType(typeof(ParcelUtility))!.GetIndexes(),
            i => i.GetDatabaseName() == "UX_ParcelUtilities_Parcel_Utility" && i.IsUnique);

        // N-11: StoragePath dropped; Document type-target CHECK added.
        var document = model.FindEntityType(typeof(Document))!;
        Assert.Null(document.FindProperty("StoragePath"));
        Assert.Contains(document.GetCheckConstraints(), c => c.Name == "CK_Documents_TypeMatchesTarget");
        Assert.Null(model.FindEntityType(typeof(ParcelPhoto))!.FindProperty("StoragePath"));

        // N-12: Commissions drops transitive RecipientRole and adds RecipientKind CHECK.
        var commission = model.FindEntityType(typeof(Commission))!;
        Assert.Null(commission.FindProperty("RecipientRole"));
        Assert.Contains(commission.GetCheckConstraints(), c => c.Name == "CK_Commissions_RecipientKind");

        // N-19: Missing Staff FKs and Outbox.ChangeId unique index.
        Assert.Contains(campaign.GetForeignKeys(), fk => fk.Properties.Single().Name == nameof(Campaign.SubmittedByStaffId));
        Assert.Contains(campaign.GetForeignKeys(), fk => fk.Properties.Single().Name == nameof(Campaign.ReviewedByStaffId));
        Assert.Contains(campaign.GetForeignKeys(), fk => fk.Properties.Single().Name == nameof(Campaign.MarkedSentByStaffId));
        var serviceCase = model.FindEntityType(typeof(ServiceCase))!;
        Assert.Contains(serviceCase.GetForeignKeys(), fk => fk.Properties.Single().Name == nameof(ServiceCase.ArchivedByStaffId));
        var outbox = model.FindEntityType(typeof(OutboxEntry))!;
        Assert.Contains(outbox.GetIndexes(), i => i.GetDatabaseName() == "UX_Outbox_ChangeId" && i.IsUnique);
    }

    // ---- Behavioral tests for normalized utilities & commission rule junctions -----------------

    [Fact]
    public void ParcelUtilityNames_parses_dedupes_trims_and_formats_cleanly()
    {
        var parsed = ParcelUtilityNames.Parse(" Water,  electricity ; WATER / Fiber   Internet ; ");
        Assert.Equal(["Water", "electricity", "Fiber Internet"], parsed);

        var links = parsed.Select(name => new ParcelUtility
        {
            Utility = new Utility { Name = name }
        }).ToList();
        Assert.Equal("electricity, Fiber Internet, Water", ParcelUtilityNames.Format(links));
        Assert.Equal(string.Empty, ParcelUtilityNames.Format(null));
    }

    [Fact]
    public async Task CommissionService_persists_agent_and_parcel_overrides_into_normalized_junction_tables()
    {
        var agentId = Guid.NewGuid();
        var parcelId = Guid.NewGuid();
        var uow = new RuleTestUnitOfWork(agentId, parcelId);
        var user = new AdminUser();
        var service = new CommissionService(
            new SingleUowFactory(uow), user, new FixedClock(),
            new TenantFeatures(Tier.B), new TenantAccessPolicy(user), new NoopEvents());

        var request = new CommissionRulesRequest(
            CommissionCalculationType.Percent, 5m, 50m, 50m, 0m,
            CommissionCalculationType.Fixed, 1000m, CommissionPayableTiming.OnConfirmation,
            ExpectedVersion: 0,
            Overrides:
            [
                new CommissionRuleOverride(CommissionOverrideScope.Agent, agentId, CommissionCalculationType.Percent, 7m),
                new CommissionRuleOverride(CommissionOverrideScope.Parcel, parcelId, CommissionCalculationType.Fixed, 15000m)
            ]);

        var saved = await service.SaveRulesAsync(request);
        Assert.True(saved.Ok, saved.Message);

        var storedVersion = Assert.Single(uow.CommissionRuleRepo.Versions);
        Assert.Equal(1, storedVersion.RuleVersion);
        var agentOv = Assert.Single(storedVersion.AgentOverrides);
        Assert.Equal(agentId, agentOv.StaffId);
        Assert.Equal(7m, agentOv.Amount);
        var parcelOv = Assert.Single(storedVersion.ParcelOverrides);
        Assert.Equal(parcelId, parcelOv.ParcelId);
        Assert.Equal(15000m, parcelOv.Amount);

        var loaded = await service.GetRulesAsync();
        Assert.True(loaded.Ok, loaded.Message);
        Assert.Equal(2, loaded.Value!.Current!.Overrides!.Count);
        Assert.Contains(loaded.Value.Current.Overrides, o => o.Scope == CommissionOverrideScope.Agent && o.TargetId == agentId && o.Amount == 7m);
        Assert.Contains(loaded.Value.Current.Overrides, o => o.Scope == CommissionOverrideScope.Parcel && o.TargetId == parcelId && o.Amount == 15000m);
    }

    [Fact]
    public void CampaignService_FilterOf_reconstructs_typed_filter_from_normalized_junction_rows()
    {
        var parcelA = Guid.NewGuid();
        var parcelB = Guid.NewGuid();
        var campaign = new Campaign
        {
            AudienceFilterSet = true,
            AudienceFilterSource = LeadSource.Facebook,
            FilterParcels =
            [
                new CampaignFilterParcel { ParcelId = parcelA },
                new CampaignFilterParcel { ParcelId = parcelB }
            ],
            FilterTemperatures =
            [
                new CampaignFilterTemperature { Temperature = LeadTemperature.Hot },
                new CampaignFilterTemperature { Temperature = LeadTemperature.Warm }
            ]
        };

        var filter = CampaignService.FilterOf(campaign);
        Assert.Equal(LeadSource.Facebook, filter.Source);
        Assert.Equal([parcelA, parcelB], filter.ParcelIdList);
        Assert.Equal([LeadTemperature.Hot, LeadTemperature.Warm], filter.TemperatureList);
    }

    // ---- Test doubles --------------------------------------------------------------------------

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class SystemUser : ICurrentUser
    {
        public Guid? UserId => null;
        public string UserName => "system";
        public Guid? TenantId => null;
        public Guid? BranchId => null;
        public string Role => Roles.TenantAdmin;
        public Tier? Tier => WayPlot.domain.Common.Tier.C;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => true;
    }

    private sealed class AdminUser : ICurrentUser
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public string UserName => "admin.b";
        public Guid? TenantId { get; } = Guid.NewGuid();
        public Guid? BranchId => null;
        public string Role => Roles.TenantAdmin;
        public Tier? Tier => WayPlot.domain.Common.Tier.B;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class NoopEvents : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class SingleUowFactory(ITenantUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class RuleTestUnitOfWork(Guid agentId, Guid parcelId) : ITenantUnitOfWork
    {
        public FakeCommissionRuleRepo CommissionRuleRepo { get; } = new();
        public ICommissionRuleRepository CommissionRules => CommissionRuleRepo;
        public IStaffRepository Staff { get; } = new FakeStaffRepo(agentId);
        public IParcelRepository Parcels { get; } = new FakeParcelRepo(parcelId);

        public IOwnerRepository Owners => null!;
        public IUtilityRepository Utilities => null!;
        public IParcelPhotoRepository ParcelPhotos => null!;
        public IDocumentRepository Documents => null!;
        public IContactRepository Contacts => null!;
        public IExternalReferrerRepository ExternalReferrers => null!;
        public IBranchRepository Branches => null!;
        public ISettingRepository Settings => null!;
        public IActionDismissalRepository ActionDismissals => null!;
        public ILeadRepository Leads => null!;
        public IInteractionRepository Interactions => null!;
        public IStageHistoryRepository StageHistories => null!;
        public IDuplicateInquiryRepository DuplicateInquiries => null!;
        public IDealRepository Deals => null!;
        public IPaymentRepository Payments => null!;
        public ILandownerPayoutRepository LandownerPayouts => null!;
        public ICommissionRepository Commissions => null!;
        public IReferralBonusRepository ReferralBonuses => null!;
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;
        public IServiceCaseRepository ServiceCases => null!;

        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeCommissionRuleRepo : ICommissionRuleRepository
    {
        public List<CommissionRuleVersionRecord> Versions { get; } = [];
        public Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync() =>
            Task.FromResult<IReadOnlyList<CommissionRuleVersionRecord>>(Versions.ToList());
        public void AddVersion(CommissionRuleVersionRecord version) => Versions.Add(version);
    }

    private sealed class FakeStaffRepo(Guid agentId) : IStaffRepository
    {
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() =>
            Task.FromResult<IReadOnlyList<Staff>>([new Staff { Id = agentId, FullName = "Ana", Role = Roles.Agent, IsActive = true }]);
        public Task<Staff?> GetAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<bool> IsActiveAgentAsync(Guid staffId) => Task.FromResult(staffId == agentId);
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) => throw new NotSupportedException();
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() => throw new NotSupportedException();
    }

    private sealed class FakeParcelRepo(Guid parcelId) : IParcelRepository
    {
        public Task<IReadOnlyList<Parcel>> ListAsync() =>
            Task.FromResult<IReadOnlyList<Parcel>>([new Parcel { Id = parcelId, Label = "Lot 1" }]);
        public Task<Parcel?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<WayPlot.domain.Contracts.Staff.DataCollection.ParcelFilterOption>> ListFilterOptionsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<WayPlot.domain.Contracts.Staff.DataCollection.ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null) => throw new NotSupportedException();
        public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public void Add(Parcel parcel) => throw new NotSupportedException();
        public void Touch(Parcel parcel) => throw new NotSupportedException();
    }
}
