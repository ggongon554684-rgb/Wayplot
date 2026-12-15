using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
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
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// The Tenant Admin scoring editor. The defaults have to stay the documented table, because the editor
/// shows them as version 0 and a Tenant Admin may never touch the setting at all.
/// </summary>
public sealed class LeadScoringRulesTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Defaults_match_the_documented_scoring_table()
    {
        var rules = LeadScoringRules.Default;

        Assert.Equal(10, rules.Captured);
        Assert.Equal(15, rules.Replied);
        Assert.Equal(10, rules.MultipleParcels);
        Assert.Equal(25, rules.ViewingRequested);
        Assert.Equal(20, rules.ViewingAttended);
        Assert.Equal(10, rules.InactivityPenalty);
        Assert.Equal(14, rules.InactivityDays);
        Assert.Equal(25, rules.WarmAt);
        Assert.Equal(60, rules.HotAt);
    }

    [Fact]
    public async Task Save_writes_the_next_version_under_the_documented_field_names()
    {
        var uow = new FakeUnitOfWork();
        var events = new EventCollector();
        var service = Service(uow, events: events);

        var result = await service.SaveAsync(Request() with { WarmAt = 30, HotAt = 70 });

        Assert.True(result.Ok, result.Message);
        Assert.Equal(1, uow.Saves);
        var value = Assert.Single(uow.Settings.Rows).Value.Value!;
        Assert.Contains("\"Captured\":10", value, StringComparison.Ordinal);
        Assert.Contains("\"Replied\":15", value, StringComparison.Ordinal);
        Assert.Contains("\"WarmAt\":30", value, StringComparison.Ordinal);
        Assert.Contains("\"HotAt\":70", value, StringComparison.Ordinal);
        Assert.Contains("\"Version\":1", value, StringComparison.Ordinal);
        Assert.Equal(30, LeadScoringRulesJson.Read(value).WarmAt);
        Assert.Equal(LeadScoringRulesJson.SettingKey,
            Assert.IsType<TenantSettingChanged>(Assert.Single(events.Dispatched)).Key);
    }

    [Theory]
    [InlineData(101, 15, 14, 25, 60)]
    [InlineData(-1, 15, 14, 25, 60)]
    [InlineData(10, 15, 0, 25, 60)]
    [InlineData(10, 15, 366, 25, 60)]
    [InlineData(10, 15, 14, 0, 60)]
    [InlineData(10, 15, 14, 60, 60)]
    [InlineData(10, 15, 14, 70, 60)]
    public async Task Save_refuses_values_outside_the_ranges_and_writes_nothing(
        int captured, int replied, int inactivityDays, int warmAt, int hotAt)
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow);

        var result = await service.SaveAsync(Request() with
        {
            Captured = captured,
            Replied = replied,
            InactivityDays = inactivityDays,
            WarmAt = warmAt,
            HotAt = hotAt
        });

        Assert.False(result.Ok);
        Assert.Equal(0, uow.Saves);
        Assert.Empty(uow.Settings.Rows);
    }

    [Fact]
    public async Task Save_refuses_a_stale_expected_version_with_the_refresh_message()
    {
        var uow = new FakeUnitOfWork();
        uow.Settings.Rows[LeadScoringRulesJson.SettingKey] = new Setting
        {
            Key = LeadScoringRulesJson.SettingKey,
            Value = LeadScoringRulesJson.Write(LeadScoringRules.Default, 3, Now, "Someone")
        };
        var service = Service(uow);

        var result = await service.SaveAsync(Request() with { ExpectedVersion = 2 });

        Assert.False(result.Ok);
        Assert.Equal(LeadScoringRulesService.ConflictMessage, result.Message);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task Save_is_refused_for_an_agent_with_the_tenant_admin_message()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow, role: Roles.Agent);

        var result = await service.SaveAsync(Request());

        Assert.False(result.Ok);
        Assert.Equal(LeadScoringRulesService.NotTenantAdminMessage, result.Message);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task Save_is_refused_for_a_branch_manager_as_read_only_before_the_role_message()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow, role: Roles.BranchManager);

        var result = await service.SaveAsync(Request());

        Assert.False(result.Ok);
        Assert.Contains("read-only", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public void CanEdit_is_false_for_every_role_but_a_tenant_admin_on_a_tier_b_plan()
    {
        Assert.True(Service(new FakeUnitOfWork()).CanEdit);
        Assert.False(Service(new FakeUnitOfWork(), role: Roles.Agent).CanEdit);
        Assert.False(Service(new FakeUnitOfWork(), role: Roles.BranchManager).CanEdit);
        Assert.False(Service(new FakeUnitOfWork(), tier: Tier.A).CanEdit);
    }

    [Fact]
    public async Task Save_and_get_are_refused_on_a_plan_without_business_intelligence()
    {
        var uow = new FakeUnitOfWork();
        var service = Service(uow, tier: Tier.A);

        Assert.Equal(LeadScoringRulesService.NotInPlanMessage, (await service.SaveAsync(Request())).Message);
        Assert.Equal(LeadScoringRulesService.NotInPlanMessage, (await service.GetAsync()).Message);
        Assert.Equal(0, uow.Saves);
    }

    [Fact]
    public async Task Get_reads_a_legacy_row_as_version_zero_with_per_field_fallbacks()
    {
        var uow = new FakeUnitOfWork();
        uow.Settings.Rows[LeadScoringRulesJson.SettingKey] = new Setting
        {
            Key = LeadScoringRulesJson.SettingKey,
            Value = "{\"replied\":40}"
        };
        var service = Service(uow);

        var result = await service.GetAsync();

        Assert.True(result.Ok, result.Message);
        Assert.Equal(0, result.Value!.Version);
        Assert.Equal(40, result.Value.Rules.Replied);
        Assert.Equal(LeadScoringRules.Default.Captured, result.Value.Rules.Captured);
        Assert.Equal(LeadScoringRules.Default.HotAt, result.Value.Rules.HotAt);
    }

    [Fact]
    public void A_saved_table_changes_the_bands_at_the_new_thresholds()
    {
        var rules = LeadScoringRules.Default with { WarmAt = 40, HotAt = 80 };
        var facts = new LeadScoreFacts(1, 1, false, false, Now);

        // 10 captured + 15 replied = 25, which is Cold at the new Warm edge of 40.
        var score = LeadScoreCalculator.Calculate(facts, rules, Now);

        Assert.Equal(25, score.Score);
        Assert.Equal(LeadTemperature.Cold, score.Temperature);
    }

    [Fact]
    public void Only_logged_conversations_count_as_replies()
    {
        var interactions = new[]
        {
            Interaction(InteractionChannel.Call),
            Interaction(InteractionChannel.Sms),
            Interaction(InteractionChannel.Note),
            Interaction(InteractionChannel.WalkIn)
        };

        var facts = LeadScoreCalculator.Facts(interactions, [], LeadStage.New, 1, Now);

        // Call and Sms are conversations; a Note is staff bookkeeping and a WalkIn is not a reply.
        Assert.Equal(2, facts.ReplyCount);
    }

    [Fact]
    public void Breakdown_lines_add_up_to_the_score()
    {
        var facts = new LeadScoreFacts(2, 3, true, true, Now.AddDays(-30));

        var breakdown = LeadScoreCalculator.Breakdown(facts, LeadScoringRules.Default, Now);

        Assert.Equal(breakdown.Score, breakdown.Contributions.Sum(item => item.Points));
        Assert.Contains(breakdown.Contributions, item => item.Rule.StartsWith("Customer replied", StringComparison.Ordinal));
        Assert.Contains(breakdown.Contributions, item => item.Points < 0);
        Assert.Equal(LeadScoreCalculator.Calculate(facts, LeadScoringRules.Default, Now).Score, breakdown.Score);
    }

    [Fact]
    public void A_heavily_penalised_breakdown_stops_at_zero_and_keeps_its_negative_lines()
    {
        var facts = new LeadScoreFacts(0, 1, false, false, Now.AddDays(-365));

        var breakdown = LeadScoreCalculator.Breakdown(facts, LeadScoringRules.Default, Now);

        Assert.Equal(0, breakdown.Score);
        Assert.Equal(LeadTemperature.Cold, breakdown.Temperature);
        Assert.True(breakdown.Contributions.Sum(item => item.Points) < 0);
    }

    private static Interaction Interaction(InteractionChannel channel) => new()
    {
        Channel = channel,
        Type = InteractionType.Inquiry,
        OccurredAtUtc = Now
    };

    private static LeadScoringRulesRequest Request() => new(
        LeadScoringRules.Default.Captured,
        LeadScoringRules.Default.Replied,
        LeadScoringRules.Default.MultipleParcels,
        LeadScoringRules.Default.ViewingRequested,
        LeadScoringRules.Default.ViewingAttended,
        LeadScoringRules.Default.InactivityPenalty,
        LeadScoringRules.Default.InactivityDays,
        LeadScoringRules.Default.WarmAt,
        LeadScoringRules.Default.HotAt,
        0);

    private static LeadScoringRulesService Service(
        FakeUnitOfWork uow,
        Tier tier = Tier.B,
        string role = Roles.TenantAdmin,
        bool readOnly = false,
        EventCollector? events = null)
    {
        var user = new TestUser(role, tier, readOnly);
        return new LeadScoringRulesService(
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
