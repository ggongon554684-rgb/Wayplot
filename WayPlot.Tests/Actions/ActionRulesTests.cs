using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;

namespace WayPlot.Tests.Actions;

/// <summary>
/// The Tenant Admin reminder-rules editor. The JSON contract is the documented one: the three period
/// names are unchanged, and the version metadata sits beside them, so a hand-written row still loads.
/// </summary>
public sealed class ActionRulesTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Save_writes_the_next_version_under_the_documented_field_names()
    {
        var uow = new FakeUnitOfWork();
        var events = new EventCollector();
        var service = Service(uow, events: events);

        var result = await service.SaveAsync(new ActionRulesRequest(5, 10, 2, 0));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(1, uow.Saves);
        var value = Assert.Single(uow.Settings.Rows).Value.Value!;
        Assert.Contains("\"QuietDays\":5", value, StringComparison.Ordinal);
        Assert.Contains("\"ViewingLeadDays\":10", value, StringComparison.Ordinal);
        Assert.Contains("\"PaymentLeadDays\":2", value, StringComparison.Ordinal);
        Assert.Contains("\"Version\":1", value, StringComparison.Ordinal);
        Assert.Equal(new ActionRules(10, 5, 2), ActionRulesJson.Read(value));
        var dispatched = Assert.IsType<TenantSettingChanged>(Assert.Single(events.Dispatched));
        Assert.Equal(ActionRulesJson.SettingKey, dispatched.Key);
        Assert.Equal(1, result.Value!.Version);
        Assert.Equal("Admin", result.Value.ChangedBy);
    }

    [Theory]
    [InlineData(0, 7, 7)]
    [InlineData(91, 7, 7)]
    [InlineData(3, 61, 7)]
    [InlineData(3, -1, 7)]
    [InlineData(3, 7, 61)]
    [InlineData(3, 7, -1)]
    public async Task Save_refuses_values_outside_the_ranges_and_writes_nothing(int quiet, int viewing, int payment)
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow);

        var result = await service.SaveAsync(new ActionRulesRequest(quiet, viewing, payment, 0));

        Assert.False(result.Ok);
        Assert.Equal(0, uow.Saves);
        Assert.Empty(uow.Settings.Rows);
    }

    [Fact]
    public async Task Save_accepts_the_wide_ends_of_every_range()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow);

        var result = await service.SaveAsync(new ActionRulesRequest(90, 0, 60, 0));

        Assert.True(result.Ok, result.Message);
        // A viewing or payment period of 0 means "flag it on the day itself" and must survive a round trip.
        Assert.Equal(new ActionRules(0, 90, 60), ActionRulesJson.Read(uow.Settings.Rows[ActionRulesJson.SettingKey].Value!));
    }

    [Fact]
    public async Task Save_refuses_a_stale_expected_version_with_the_refresh_message()
    {
        var uow = new FakeUnitOfWork();
        uow.Settings.Rows[ActionRulesJson.SettingKey] =
            new Setting { Key = ActionRulesJson.SettingKey, Value = ActionRulesJson.Write(ActionRules.Default, 2, Now, "Someone") };
        var service = Service(uow);

        var result = await service.SaveAsync(new ActionRulesRequest(4, 4, 4, 1));

        Assert.False(result.Ok);
        Assert.Equal(ActionRulesService.ConflictMessage, result.Message);
        Assert.Contains("at the same time", result.Message, StringComparison.Ordinal);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task Save_is_refused_for_an_agent_with_the_tenant_admin_message()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow, role: Roles.Agent);

        var result = await service.SaveAsync(new ActionRulesRequest(5, 5, 5, 0));

        Assert.False(result.Ok);
        Assert.Equal(ActionRulesService.NotTenantAdminMessage, result.Message);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task Save_is_refused_for_a_branch_manager_as_read_only_before_the_role_message()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow, role: Roles.BranchManager);

        var result = await service.SaveAsync(new ActionRulesRequest(5, 5, 5, 0));

        Assert.False(result.Ok);
        Assert.Contains("read-only", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public void CanEdit_is_false_for_every_role_but_a_tenant_admin()
    {
        Assert.True(Service(new FakeUnitOfWork()).CanEdit);
        Assert.False(Service(new FakeUnitOfWork(), role: Roles.Agent).CanEdit);
        Assert.False(Service(new FakeUnitOfWork(), role: Roles.BranchManager).CanEdit);
        Assert.False(Service(new FakeUnitOfWork(), tier: Tier.A).CanEdit);
    }

    [Fact]
    public async Task Save_is_refused_when_the_plan_has_no_actions_module()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow, tier: Tier.A);

        var result = await service.SaveAsync(new ActionRulesRequest(5, 5, 5, 0));

        Assert.False(result.Ok);
        Assert.Equal(ActionRulesService.NotInPlanMessage, result.Message);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task Get_refuses_a_tier_a_workspace()
    {
        var service = Service(new FakeUnitOfWork(), tier: Tier.A);

        var result = await service.GetAsync();

        Assert.False(result.Ok);
        Assert.Equal(ActionRulesService.NotInPlanMessage, result.Message);
    }

    [Fact]
    public async Task Get_reads_a_legacy_row_as_version_zero_with_per_field_fallbacks()
    {
        var uow = new FakeUnitOfWork();
        uow.Settings.Rows[ActionRulesJson.SettingKey] =
            new Setting { Key = ActionRulesJson.SettingKey, Value = "{\"QuietDays\":4}" };
        var service = Service(uow);

        var result = await service.GetAsync();

        Assert.True(result.Ok, result.Message);
        Assert.Equal(0, result.Value!.Version);
        Assert.Null(result.Value.ChangedBy);
        Assert.Equal(new ActionRules(ActionRules.Default.ViewingLeadDays, 4, ActionRules.Default.PaymentLeadDays),
            result.Value.Rules);
    }

    [Fact]
    public void Version_metadata_of_an_unreadable_row_reads_as_never_saved()
    {
        Assert.Equal(ActionRulesVersion.None, ActionRulesJson.ReadVersion(null));
        Assert.Equal(ActionRulesVersion.None, ActionRulesJson.ReadVersion("not json"));
        Assert.Equal(ActionRulesVersion.None, ActionRulesJson.ReadVersion("{\"QuietDays\":3}"));
    }

    [Fact]
    public void Writing_rules_keeps_unknown_fields_out_and_the_documented_names_in()
    {
        var json = ActionRulesJson.Write(new ActionRules(0, 1, 0), 4, Now, "Admin");

        Assert.Contains("\"ViewingLeadDays\":0", json, StringComparison.Ordinal);
        Assert.DoesNotContain("ViewingLeadDaysextra", json, StringComparison.Ordinal);
        var version = ActionRulesJson.ReadVersion(json);
        Assert.Equal(4, version.Version);
        Assert.Equal("Admin", version.ChangedBy);
        Assert.Equal(Now, version.ChangedAtUtc);
    }

    private static ActionRulesService Service(
        FakeUnitOfWork uow,
        Tier tier = Tier.B,
        string role = Roles.TenantAdmin,
        bool readOnly = false,
        EventCollector? events = null)
    {
        var user = new TestUser(role, tier, readOnly);
        return new ActionRulesService(
            new FakeUnitOfWorkFactory(uow),
            user,
            new TenantAccessPolicy(user),
            new TestClock(),
            new TenantFeatures(tier),
            events ?? new EventCollector());
    }

    private sealed class FakeUnitOfWorkFactory(FakeUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class FakeUnitOfWork : ITenantUnitOfWork
    {
        public FakeSettingRepository Settings { get; } = new();
        public int Saves { get; private set; }

        ISettingRepository ITenantUnitOfWork.Settings => Settings;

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
        public ICommissionRepository Commissions => throw new NotSupportedException();
        public ICommissionRuleRepository CommissionRules => throw new NotSupportedException();
        public IReferralBonusRepository ReferralBonuses => throw new NotSupportedException();
        public ICampaignRepository Campaigns => throw new NotSupportedException();
        public IMessageLogRepository MessageLogs => throw new NotSupportedException();
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();
    }

    private sealed class FakeSettingRepository : ISettingRepository
    {
        public Dictionary<string, Setting> Rows { get; } = new(StringComparer.Ordinal);

        public Task<Setting?> GetForDisplayAsync(string key) => Task.FromResult(Rows.GetValueOrDefault(key));
        public Task<Setting?> GetByKeyAsync(string key) => Task.FromResult(Rows.GetValueOrDefault(key));
        public void Add(Setting setting) => Rows[setting.Key] = setting;
    }

    private sealed class TestUser(string role, Tier tier, bool readOnly) : ICurrentUser
    {
        public Guid? UserId => Guid.Parse("11111111-1111-1111-1111-111111111111");
        public string UserName => "Admin";
        public Guid? TenantId => Guid.Parse("22222222-2222-2222-2222-222222222222");
        public Guid? BranchId => null;
        public string Role => role;
        public Tier? Tier => tier;
        public bool IsAuthenticated => true;
        public bool ReadOnly => readOnly;
        public bool IsSystemOperation => false;
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow => Now;
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public List<IDomainEvent> Dispatched { get; } = [];

        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default)
        {
            Dispatched.Add(domainEvent);
            return Task.CompletedTask;
        }
    }
}
