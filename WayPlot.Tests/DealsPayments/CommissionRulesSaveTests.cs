using System.Data;
using System.Reflection;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

public sealed class CommissionRulesSaveTests
{
    [Fact]
    public async Task SaveRules_reads_normalized_rule_versions_and_persists_new_version_row()
    {
        var uow = new FakeUnitOfWork();
        var service = CreateService(uow);
        var request = ValidRequest();

        await service.SaveRulesAsync(request);

        Assert.True(uow.CommissionRules.ListedVersions);
        var saved = Assert.Single(uow.CommissionRules.Versions);
        Assert.Equal(1, saved.RuleVersion);
    }

    [Fact]
    public async Task SaveRules_persists_the_new_rules_version()
    {
        var uow = new FakeUnitOfWork();
        var service = CreateService(uow);

        var result = await service.SaveRulesAsync(ValidRequest());

        Assert.True(result.Ok, result.Message);
        Assert.Equal(1, uow.Saves);
        Assert.NotNull(result.Value?.Current);
        Assert.Equal(1, result.Value.Current!.Version);
        var stored = Assert.Single(uow.CommissionRules.Versions);
        Assert.Equal(1, stored.RuleVersion);
        Assert.Equal(500m, stored.ReferralAmount);
    }

    [Fact]
    public async Task SaveRules_refuses_a_stale_expected_version_without_saving()
    {
        var uow = new FakeUnitOfWork();
        var service = CreateService(uow);
        var request = ValidRequest() with { ExpectedVersion = 3 };

        var result = await service.SaveRulesAsync(request);

        Assert.False(result.Ok);
        Assert.Contains("changed concurrently", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task SaveRules_refuses_a_read_only_workspace_before_validation()
    {
        var uow = new FakeUnitOfWork();
        var service = CreateService(uow, readOnly: true);

        var result = await service.SaveRulesAsync(ValidRequest());

        Assert.False(result.Ok);
        Assert.Contains("read-only", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task GetRules_returns_safe_defaults_when_no_rules_have_been_saved()
    {
        var uow = new FakeUnitOfWork();
        var service = CreateService(uow);

        var result = await service.GetRulesAsync();

        Assert.True(result.Ok, result.Message);
        var current = Assert.IsType<CommissionRulesVersion>(result.Value!.Current);
        Assert.Equal(0, current.Version);
        Assert.Equal(CommissionCalculationType.Percent, current.CommissionType);
        Assert.Equal(5m, current.CommissionAmount);
        Assert.Equal(50m, current.AgentSharePercent);
        Assert.Equal(50m, current.CompanySharePercent);
        Assert.Equal(0m, current.BranchManagerSharePercent);
        Assert.Equal(CommissionCalculationType.Fixed, current.ReferralType);
        Assert.Equal(100m, current.ReferralAmount);
        Assert.Equal(CommissionPayableTiming.AfterDownPayment, current.PayableTiming);
    }

    [Fact]
    public async Task AddForConfirmedDeal_generates_payouts_with_default_rules_when_none_are_saved()
    {
        var uow = new FakeUnitOfWork();
        var service = CreateService(uow);
        var deal = DealWithReferrer();
        var method = typeof(CommissionService).GetMethod(
                "AddForConfirmedDealAsync", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Commission payout generator was not found.");

        var task = (Task<ServiceResult<bool>>)method.Invoke(service, [uow, deal])!;
        var result = await task;

        Assert.True(result.Ok, result.Message);
        Assert.Equal(2, uow.Commissions.Added.Count);
        Assert.All(uow.Commissions.Added, commission => Assert.Equal(25m, commission.Amount));
        var bonus = Assert.Single(uow.ReferralBonuses.Added);
        Assert.Equal(100m, bonus.Amount);
        Assert.Equal("Ana's friend", bonus.ReferrerName);
    }

    private static Deal DealWithReferrer()
    {
        var contactId = Guid.NewGuid();
        var external = new ExternalReferrer { FullName = "Ana's friend", Phone = "09171234567", PhoneNormalized = "09171234567" };
        var contact = new Contact
        {
            Id = contactId,
            FullName = "Buyer",
            Referral = new ContactReferral
            {
                ContactId = contactId,
                Kind = ReferrerKind.External,
                ExternalReferrerId = external.Id,
                ExternalReferrer = external
            }
        };
        return new()
        {
            Id = Guid.NewGuid(),
            LeadId = Guid.NewGuid(),
            ParcelId = Guid.NewGuid(),
            ContactId = contactId,
            AgentStaffId = Guid.NewGuid(),
            Price = 1000m,
            Lead = new Lead
            {
                Contact = contact,
                Parcel = new Parcel { Label = "Lot 1" }
            }
        };
    }

    private static CommissionService CreateService(FakeUnitOfWork uow, bool readOnly = false)
    {
        var user = new TestUser(readOnly);
        return new CommissionService(
            new FakeUnitOfWorkFactory(uow),
            user,
            new TestClock(),
            new TenantFeatures(Tier.A),
            new TenantAccessPolicy(user),
            new EventCollector());
    }

    private static CommissionRulesRequest ValidRequest() => new(
        CommissionCalculationType.Percent, 5m, 50m, 50m, 0m,
        CommissionCalculationType.Fixed, 500m, CommissionPayableTiming.AfterDownPayment);

    private sealed class FakeUnitOfWorkFactory(FakeUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class FakeUnitOfWork : ITenantUnitOfWork
    {
        public FakeSettingRepository Settings { get; } = new();
        public FakeCommissionRepository Commissions { get; } = new();
        public FakeCommissionRuleRepository CommissionRules { get; } = new();
        public FakeReferralBonusRepository ReferralBonuses { get; } = new();
        public int Saves { get; private set; }

        ISettingRepository ITenantUnitOfWork.Settings => Settings;
        ICommissionRepository ITenantUnitOfWork.Commissions => Commissions;
        ICommissionRuleRepository ITenantUnitOfWork.CommissionRules => CommissionRules;
        IReferralBonusRepository ITenantUnitOfWork.ReferralBonuses => ReferralBonuses;
        public ICampaignRepository Campaigns => null!;
        public IMessageLogRepository MessageLogs => null!;
        public IServiceCaseRepository ServiceCases => null!;

        public Task<int> SaveAsync()
        {
            Saves++;
            return Task.FromResult(1);
        }

        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public IOwnerRepository Owners => throw new NotSupportedException();
        public IParcelRepository Parcels => throw new NotSupportedException();
        public IUtilityRepository Utilities => throw new NotSupportedException();
        public IParcelPhotoRepository ParcelPhotos => throw new NotSupportedException();
        public IDocumentRepository Documents => throw new NotSupportedException();
        public IContactRepository Contacts => throw new NotSupportedException();
        public IExternalReferrerRepository ExternalReferrers => throw new NotSupportedException();
        public IStaffRepository Staff => throw new NotSupportedException();
        public IBranchRepository Branches => throw new NotSupportedException();
        public IActionDismissalRepository ActionDismissals => throw new NotSupportedException();
        public ILeadRepository Leads => throw new NotSupportedException();
        public IInteractionRepository Interactions => throw new NotSupportedException();
        public IStageHistoryRepository StageHistories => throw new NotSupportedException();
        public IDuplicateInquiryRepository DuplicateInquiries => throw new NotSupportedException();
        public IDealRepository Deals => throw new NotSupportedException();
        public IPaymentRepository Payments => throw new NotSupportedException();
        public ILandownerPayoutRepository LandownerPayouts => throw new NotSupportedException();
    }

    private sealed class FakeCommissionRuleRepository : ICommissionRuleRepository
    {
        public List<CommissionRuleVersionRecord> Versions { get; } = [];
        public bool ListedVersions { get; private set; }

        public Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync()
        {
            ListedVersions = true;
            return Task.FromResult<IReadOnlyList<CommissionRuleVersionRecord>>(Versions.ToList());
        }

        public void AddVersion(CommissionRuleVersionRecord version) => Versions.Add(version);
    }

    private sealed class FakeCommissionRepository : ICommissionRepository
    {
        public List<Commission> Added { get; } = [];

        public Task<Commission?> GetAsync(Guid id) => Task.FromResult<Commission?>(null);
        public Task<IReadOnlyList<Commission>> ListAsync(Guid? recipientStaffId, Guid? branchId, bool includeCompanyShares) =>
            Task.FromResult<IReadOnlyList<Commission>>(Added);
        public Task<IReadOnlyList<Commission>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<Commission>>(Added.Where(item => item.DealId == dealId).ToList());
        public Task<bool> ExistsForDealAsync(Guid dealId) =>
            Task.FromResult(Added.Any(item => item.DealId == dealId));
        public void Add(Commission commission) => Added.Add(commission);
    }

    private sealed class FakeReferralBonusRepository : IReferralBonusRepository
    {
        public List<ReferralBonus> Added { get; } = [];

        public Task<ReferralBonus?> GetAsync(Guid id) => Task.FromResult<ReferralBonus?>(null);
        public Task<IReadOnlyList<ReferralBonus>> ListAsync(Guid? referrerStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<ReferralBonus>>(Added);
        public Task<IReadOnlyList<ReferralBonus>> ListByDealAsync(Guid dealId) =>
            Task.FromResult<IReadOnlyList<ReferralBonus>>(Added.Where(item => item.DealId == dealId).ToList());
        public Task<bool> ExistsForDealAsync(Guid dealId) =>
            Task.FromResult(Added.Any(item => item.DealId == dealId));
        public void Add(ReferralBonus bonus) => Added.Add(bonus);
    }

    private sealed class FakeSettingRepository : ISettingRepository
    {
        public Setting? Tracked { get; private set; }
        public bool UsedTrackedRead { get; private set; }

        public Task<Setting?> GetForDisplayAsync(string key) => Task.FromResult<Setting?>(null);

        public async Task<Setting?> GetByKeyAsync(string key)
        {
            UsedTrackedRead = true;
            Tracked ??= new Setting { Key = key, Value = string.Empty };
            return await Task.FromResult<Setting?>(Tracked);
        }

        public void Add(Setting setting) => Tracked = setting;
    }

    private sealed class TestUser(bool readOnly) : ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid();
        public string UserName => "Admin";
        public Guid? TenantId => Guid.NewGuid();
        public Guid? BranchId => null;
        public string Role => Roles.TenantAdmin;
        public Tier? Tier => WayPlot.domain.Common.Tier.A;
        public bool IsAuthenticated => true;
        public bool ReadOnly => readOnly;
        public bool IsSystemOperation => false;
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow => new(2026, 11, 19, 0, 0, 0, DateTimeKind.Utc);
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default) => Task.CompletedTask;
    }
}
