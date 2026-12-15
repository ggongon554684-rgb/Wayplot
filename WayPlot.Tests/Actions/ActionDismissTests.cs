using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.Tests.UI;

namespace WayPlot.Tests.Actions;

/// <summary>
/// The dismiss path end to end over a fake unit of work: the per-person store, the scope refusal, and
/// the Setting row the service writes. No database and no screen.
/// </summary>
public sealed class ActionDismissTests
{
    private static readonly DateTime LocalNow = new(2026, 11, 27, 9, 0, 0, DateTimeKind.Local);

    [Fact]
    public async Task One_agents_dismissal_leaves_the_admins_inbox_alone()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var agent = new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId);
        var admin = new FakeCurrentUser(Roles.TenantAdmin, Tier.B, userId: Guid.NewGuid());
        var lead = QuietLead(agentId);
        var agentService = Service(store, agent, lead);
        var adminService = Service(store, admin, lead);

        var agentItem = Assert.Single((await agentService.LoadAsync()).Value!.Items);
        var adminItem = Assert.Single((await adminService.LoadAsync()).Value!.Items);
        Assert.Equal(agentItem.Signature, adminItem.Signature);

        var dismissed = await agentService.DismissAsync(agentItem.Signature);

        Assert.True(dismissed.Ok, dismissed.Message);
        Assert.Empty((await agentService.LoadAsync()).Value!.Items);
        Assert.Single((await adminService.LoadAsync()).Value!.Items);

        // The admin clearing it afterwards empties only the admin's inbox.
        Assert.True((await adminService.DismissAsync(adminItem.Signature)).Ok);
        Assert.Empty((await adminService.LoadAsync()).Value!.Items);
        Assert.Empty((await agentService.LoadAsync()).Value!.Items);
    }

    [Fact]
    public async Task A_dismissal_is_stored_against_the_staff_who_cleared_it()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var agent = new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId);
        var service = Service(store, agent, QuietLead(agentId));

        var item = Assert.Single((await service.LoadAsync()).Value!.Items);
        Assert.True((await service.DismissAsync(item.Signature)).Ok);

        var stored = Assert.Single(store.Dismissals);
        Assert.Equal(agentId, stored.StaffId);
        Assert.Equal(item.Signature, stored.Signature);
    }

    [Fact]
    public async Task The_bell_count_follows_each_users_own_inbox()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var lead = QuietLead(agentId);
        var agent = Service(store, new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId), lead);
        var admin = Service(store, new FakeCurrentUser(Roles.TenantAdmin, Tier.B, userId: Guid.NewGuid()), lead);

        Assert.Single((await agent.LoadAsync()).Value!.Items);
        Assert.Single((await admin.LoadAsync()).Value!.Items);

        var item = Assert.Single((await agent.LoadAsync()).Value!.Items);
        Assert.True((await agent.DismissAsync(item.Signature)).Ok);

        // The bell's badge and panel read the same inbox, so a dismissal empties one person's view only.
        Assert.Empty((await agent.LoadAsync()).Value!.Items);
        Assert.Single((await admin.LoadAsync()).Value!.Items);
    }

    [Fact]
    public async Task A_role_outside_the_tenant_gets_no_bell_count()
    {
        var service = Service(new FakeSettingStore(),
            new FakeCurrentUser(Roles.SuperAdmin, Tier.B, userId: Guid.NewGuid()), QuietLead(null));

        var result = await service.LoadAsync();

        Assert.False(result.Ok);
        Assert.Contains("Super Admin", result.Message);
    }

    [Fact]
    public async Task A_signature_outside_the_callers_inbox_is_refused()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var service = Service(store, new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId),
            QuietLead(agentId));
        Assert.Single((await service.LoadAsync()).Value!.Items);

        var result = await service.DismissAsync("quiet|not-my-reminder|123");

        Assert.False(result.Ok);
        Assert.Contains("no longer in your list", result.Message);
        Assert.Empty(store.Dismissals);
    }

    [Fact]
    public async Task A_branch_manager_cannot_dismiss()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var lead = QuietLead(agentId);

        // The Agent sees the reminder; the Branch Manager is refused before any write.
        var agentService = Service(store, new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId), lead);
        var item = Assert.Single((await agentService.LoadAsync()).Value!.Items);

        var branchManager = Service(
            store, new FakeCurrentUser(Roles.BranchManager, Tier.B, userId: Guid.NewGuid()), lead);
        var result = await branchManager.DismissAsync(item.Signature);

        Assert.False(result.Ok);
        Assert.Contains("read-only", result.Message);
        Assert.Empty(store.Dismissals);
    }

    [Fact]
    public async Task An_empty_signature_is_refused_without_touching_the_setting()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var service = Service(store, new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId),
            QuietLead(agentId));

        var result = await service.DismissAsync("  ");

        Assert.False(result.Ok);
        Assert.Equal("Select a reminder to dismiss.", result.Message);
        Assert.Empty(store.Dismissals);
    }

    [Fact]
    public async Task Undo_puts_back_only_the_persons_own_dismissal()
    {
        var store = new FakeSettingStore();
        var agentId = Guid.NewGuid();
        var lead = QuietLead(agentId);
        var agent = Service(store, new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId), lead);
        var admin = Service(store,
            new FakeCurrentUser(Roles.TenantAdmin, Tier.B, userId: Guid.NewGuid()), lead);

        var item = Assert.Single((await agent.LoadAsync()).Value!.Items);
        Assert.True((await agent.DismissAsync(item.Signature)).Ok);
        Assert.Empty((await agent.LoadAsync()).Value!.Items);

        // The Admin never dismissed this reminder, so there is nothing of theirs to put back and the
        // Agent's clearance must survive the attempt.
        var foreign = await admin.RestoreAsync(item.Signature);
        Assert.False(foreign.Ok);
        Assert.Contains("already back", foreign.Message);
        Assert.Empty((await agent.LoadAsync()).Value!.Items);

        var own = await agent.RestoreAsync(item.Signature);
        Assert.True(own.Ok, own.Message);
        Assert.Single((await agent.LoadAsync()).Value!.Items);
    }

    [Fact]
    public async Task Undo_is_refused_for_a_reminder_that_was_never_dismissed()
    {
        var agentId = Guid.NewGuid();
        var service = Service(new FakeSettingStore(),
            new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId), QuietLead(agentId));

        var result = await service.RestoreAsync("quiet|never-touched|123");

        Assert.False(result.Ok);
        Assert.Contains("already back", result.Message);
    }

    [Fact]
    public async Task Undo_is_refused_outside_the_tenant_and_for_an_empty_signature()
    {
        var superAdmin = Service(new FakeSettingStore(),
            new FakeCurrentUser(Roles.SuperAdmin, Tier.B, userId: Guid.NewGuid()), QuietLead(null));
        var outside = await superAdmin.RestoreAsync("quiet|x|1");
        Assert.False(outside.Ok);
        Assert.Contains("Super Admin", outside.Message);

        var agentId = Guid.NewGuid();
        var agent = Service(new FakeSettingStore(),
            new FakeCurrentUser(Roles.Agent, Tier.B, userId: agentId), QuietLead(agentId));
        var empty = await agent.RestoreAsync("  ");
        Assert.False(empty.Ok);
        Assert.Equal("Select a reminder to restore.", empty.Message);
    }

    [Fact]
    public void Removing_one_dismissal_leaves_the_other_people_alone()
    {
        var agentId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var stored = new[]
        {
            new ActionDismissal("quiet|lead|1", LocalNow, agentId),
            new ActionDismissal("quiet|lead|1", LocalNow, adminId)
        };

        var kept = ActionDismissalJson.Remove(stored, "quiet|lead|1", agentId);

        var remaining = Assert.Single(kept);
        Assert.Equal(adminId, remaining.StaffId);
    }

    private static ActionInboxService Service(
        FakeSettingStore store, FakeCurrentUser user, params Lead[] leads) =>
        new(new FakeUnitOfWorkFactory(store, leads), new TenantAccessPolicy(user),
            new FixedTimeProvider(LocalNow));

    private static Lead QuietLead(Guid? assignedStaffId) => new()
    {
        Id = Guid.NewGuid(),
        Contact = new Contact { FullName = "Maria Santos" },
        Parcel = new Parcel { Label = "Blk 1 Lot 2" },
        Stage = LeadStage.Contacted,
        LastActivityAtUtc = LocalNow.AddDays(-6).ToUniversalTime(),
        AssignedStaffId = assignedStaffId
    };

    /// <summary>A fixed clock so "six days quiet" is the same on every machine.</summary>
    private sealed class FixedTimeProvider(DateTime localNow) : TimeProvider
    {
        private readonly DateTimeOffset _utc =
            new(DateTime.SpecifyKind(localNow, DateTimeKind.Local).ToUniversalTime());

        public override DateTimeOffset GetUtcNow() => _utc;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;
    }

    private sealed class FakeSettingStore
    {
        public Dictionary<string, Setting> Rows { get; } = new(StringComparer.Ordinal);
        public List<ActionDismissalRecord> Dismissals { get; } = [];
    }

    private sealed class FakeUnitOfWorkFactory(FakeSettingStore store, IReadOnlyList<Lead> leads)
        : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => new FakeUnitOfWork(store, leads);
    }

    private sealed class FakeUnitOfWork : ITenantUnitOfWork
    {
        private readonly FakeLeadRepository _leads;
        private readonly FakeSettingRepository _settings;
        private readonly FakeActionDismissalRepository _dismissals;
        private readonly FakeDealRepository _deals = new();
        private readonly FakeStaffRepository _staff = new();

        public FakeUnitOfWork(FakeSettingStore store, IReadOnlyList<Lead> leads)
        {
            _leads = new FakeLeadRepository(leads);
            _settings = new FakeSettingRepository(store);
            _dismissals = new FakeActionDismissalRepository(store);
        }

        ILeadRepository ITenantUnitOfWork.Leads => _leads;
        IDealRepository ITenantUnitOfWork.Deals => _deals;
        IStaffRepository ITenantUnitOfWork.Staff => _staff;
        ISettingRepository ITenantUnitOfWork.Settings => _settings;
        IActionDismissalRepository ITenantUnitOfWork.ActionDismissals => _dismissals;

        public IOwnerRepository Owners => throw new NotSupportedException();
        public IParcelRepository Parcels => throw new NotSupportedException();
        public IUtilityRepository Utilities => throw new NotSupportedException();
        public IParcelPhotoRepository ParcelPhotos => throw new NotSupportedException();
        public IDocumentRepository Documents => throw new NotSupportedException();
        public IContactRepository Contacts => throw new NotSupportedException();
        public IExternalReferrerRepository ExternalReferrers => throw new NotSupportedException();
        public IBranchRepository Branches => throw new NotSupportedException();
        public IInteractionRepository Interactions => throw new NotSupportedException();
        public IStageHistoryRepository StageHistories => throw new NotSupportedException();
        public IDuplicateInquiryRepository DuplicateInquiries => throw new NotSupportedException();
        public IPaymentRepository Payments => throw new NotSupportedException();
        public ILandownerPayoutRepository LandownerPayouts => throw new NotSupportedException();
        public ICommissionRepository Commissions => throw new NotSupportedException();
        public ICommissionRuleRepository CommissionRules => throw new NotSupportedException();
        public IReferralBonusRepository ReferralBonuses => throw new NotSupportedException();
        public ICampaignRepository Campaigns => throw new NotSupportedException();
        public IMessageLogRepository MessageLogs => throw new NotSupportedException();
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();

        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeLeadRepository(IReadOnlyList<Lead> leads) : ILeadRepository
    {
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) =>
            Task.FromResult<IReadOnlyList<Lead>>(
                scope.Kind == TenantDataScopeKind.Agent && scope.StaffId is { } staffId
                    ? leads.Where(lead => lead.AssignedStaffId == staffId).ToList()
                    : leads.ToList());

        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListAsync(
            LeadStage? stage, string? search, Guid? assignedStaffId = null,
            TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) =>
            throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) =>
            throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Lead lead) => throw new NotSupportedException();
    }

    private sealed class FakeDealRepository : IDealRepository
    {
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) =>
            Task.FromResult<IReadOnlyList<Deal>>([]);

        public Task<Deal?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() =>
            throw new NotSupportedException();
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public void Add(Deal deal) => throw new NotSupportedException();
        public void Touch(Deal deal) => throw new NotSupportedException();
    }

    private sealed class FakeStaffRepository : IStaffRepository
    {
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) =>
            Task.FromResult<IReadOnlyList<Staff>>([]);

        public Task<Staff?> GetAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() => throw new NotSupportedException();
        public Task<bool> IsActiveAgentAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) =>
            throw new NotSupportedException();
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() => throw new NotSupportedException();
    }

    private sealed class FakeSettingRepository(FakeSettingStore store) : ISettingRepository
    {
        public Task<Setting?> GetForDisplayAsync(string key) =>
            Task.FromResult(store.Rows.GetValueOrDefault(key));
        public Task<Setting?> GetByKeyAsync(string key) =>
            Task.FromResult(store.Rows.GetValueOrDefault(key));
        public void Add(Setting setting) => store.Rows[setting.Key] = setting;
    }

    private sealed class FakeActionDismissalRepository(FakeSettingStore store) : IActionDismissalRepository
    {
        public Task<IReadOnlyList<ActionDismissalRecord>> ListForStaffAsync(Guid staffId) =>
            Task.FromResult<IReadOnlyList<ActionDismissalRecord>>(
                store.Dismissals.Where(d => d.StaffId == staffId).ToList());
        public Task<IReadOnlyList<ActionDismissalRecord>> ListAllAsync() =>
            Task.FromResult<IReadOnlyList<ActionDismissalRecord>>(store.Dismissals.ToList());
        public Task<ActionDismissalRecord?> GetAsync(Guid staffId, string signature) =>
            Task.FromResult(store.Dismissals.FirstOrDefault(d => d.StaffId == staffId && d.Signature == signature));
        public void Add(ActionDismissalRecord record) => store.Dismissals.Add(record);
        public void Remove(ActionDismissalRecord record) => store.Dismissals.Remove(record);
    }
}
