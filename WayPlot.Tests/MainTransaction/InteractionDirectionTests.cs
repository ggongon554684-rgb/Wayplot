using System.Data;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.MainTransaction;

namespace WayPlot.Tests.MainTransaction;

/// <summary>
/// Interaction direction and honest lead scoring: only a message that came from the customer counts as a
/// reply, a row logged before the direction existed still counts, and an outbound contact earns nothing.
/// </summary>
public sealed class InteractionDirectionTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid LeadId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid AgentId = Guid.Parse("aaaaaaaa-0000-0000-0000-0000000000a1");
    private static readonly Guid OtherAgentId = Guid.Parse("aaaaaaaa-0000-0000-0000-0000000000a2");

    // ---- scoring -------------------------------------------------------------------------------

    [Fact]
    public void Outbound_call_text_and_email_earn_no_reply_points()
    {
        var facts = LeadScoreCalculator.Facts(
            [
                Interaction(InteractionChannel.Call, InteractionDirection.UsToCustomer),
                Interaction(InteractionChannel.Sms, InteractionDirection.UsToCustomer),
                Interaction(InteractionChannel.Email, InteractionDirection.UsToCustomer)
            ],
            [], LeadStage.Contacted, 1, Now);

        Assert.Equal(0, facts.ReplyCount);
        Assert.Equal(0, facts.LegacyReplyCount);
        Assert.Equal(10, LeadScoreCalculator.Calculate(facts, LeadScoringRules.Default, Now).Score);
    }

    [Fact]
    public void Inbound_call_text_and_email_earn_reply_points()
    {
        var facts = LeadScoreCalculator.Facts(
            [
                Interaction(InteractionChannel.Call, InteractionDirection.CustomerToUs),
                Interaction(InteractionChannel.Sms, InteractionDirection.CustomerToUs),
                Interaction(InteractionChannel.Email, InteractionDirection.CustomerToUs)
            ],
            [], LeadStage.Contacted, 1, Now);

        Assert.Equal(3, facts.ReplyCount);
        Assert.Equal(0, facts.LegacyReplyCount);
        // 10 capture + 3 x 15 replies
        Assert.Equal(55, LeadScoreCalculator.Calculate(facts, LeadScoringRules.Default, Now).Score);
    }

    [Fact]
    public void A_row_logged_before_direction_existed_still_counts_and_the_breakdown_says_so()
    {
        var facts = LeadScoreCalculator.Facts(
            [Interaction(InteractionChannel.Call, InteractionDirection.Unknown)],
            [], LeadStage.Contacted, 1, Now);

        Assert.Equal(1, facts.ReplyCount);
        Assert.Equal(1, facts.LegacyReplyCount);
        Assert.Equal(25, LeadScoreCalculator.Calculate(facts, LeadScoringRules.Default, Now).Score);

        var breakdown = LeadScoreCalculator.Breakdown(facts, LeadScoringRules.Default, Now);
        Assert.Equal(25, breakdown.Score);
        Assert.Contains(breakdown.Contributions,
            line => line.Rule == "Customer replied (logged before direction existed)" && line.Points == 15);
        Assert.DoesNotContain(breakdown.Contributions, line => line.Rule == "Customer replied");
    }

    [Fact]
    public void An_inbound_reply_is_named_in_plain_words_in_the_breakdown()
    {
        var facts = LeadScoreCalculator.Facts(
            [Interaction(InteractionChannel.Sms, InteractionDirection.CustomerToUs)],
            [], LeadStage.Contacted, 1, Now);

        var breakdown = LeadScoreCalculator.Breakdown(facts, LeadScoringRules.Default, Now);

        Assert.Contains(breakdown.Contributions,
            line => line.Rule == "Customer replied" && line.Points == 15);
        Assert.Equal(25, breakdown.Score);
    }

    [Fact]
    public void The_defaults_and_bands_are_unchanged()
    {
        var rules = LeadScoringRules.Default;
        Assert.Equal(10, rules.Captured);
        Assert.Equal(15, rules.Replied);
        Assert.Equal(10, rules.MultipleParcels);
        Assert.Equal(25, rules.ViewingRequested);
        Assert.Equal(20, rules.ViewingAttended);
        Assert.Equal(10, rules.InactivityPenalty);
        Assert.Equal(14, rules.InactivityDays);
        Assert.Equal(LeadTemperature.Cold, LeadScoreCalculator.Band(24, rules));
        Assert.Equal(LeadTemperature.Warm, LeadScoreCalculator.Band(25, rules));
        Assert.Equal(LeadTemperature.Warm, LeadScoreCalculator.Band(59, rules));
        Assert.Equal(LeadTemperature.Hot, LeadScoreCalculator.Band(60, rules));
    }

    // ---- service validation --------------------------------------------------------------------

    [Theory]
    [InlineData(InteractionLogKinds.Call, InteractionChannel.Call)]
    [InlineData(InteractionLogKinds.Text, InteractionChannel.Sms)]
    [InlineData(InteractionLogKinds.Email, InteractionChannel.Email)]
    public async Task A_new_message_without_a_direction_is_refused(string kind, InteractionChannel channel)
    {
        var service = Service(OwnLead());

        var result = await service.LogAsync(Request(kind, channel, InteractionDirection.Unknown));

        Assert.False(result.Ok);
        Assert.Contains("Customer to us", result.Message, StringComparison.Ordinal);
        Assert.Empty(Repository.Interactions);
    }

    [Theory]
    [InlineData(InteractionLogKinds.Call, InteractionChannel.Call)]
    [InlineData(InteractionLogKinds.Text, InteractionChannel.Sms)]
    [InlineData(InteractionLogKinds.Email, InteractionChannel.Email)]
    public async Task A_new_message_with_NotApplicable_is_refused(string kind, InteractionChannel channel)
    {
        var service = Service(OwnLead());

        var result = await service.LogAsync(Request(kind, channel, InteractionDirection.NotApplicable));

        Assert.False(result.Ok);
        Assert.Empty(Repository.Interactions);
    }

    [Fact]
    public async Task An_inbound_call_is_stored_with_its_direction()
    {
        var service = Service(OwnLead());

        var result = await service.LogAsync(
            Request(InteractionLogKinds.Call, InteractionChannel.Call, InteractionDirection.CustomerToUs));

        Assert.True(result.Ok, result.Message);
        var saved = Assert.Single(Repository.Interactions);
        Assert.Equal(InteractionDirection.CustomerToUs, saved.Direction);
        Assert.Equal(InteractionDirection.CustomerToUs, result.Value!.Direction);
    }

    [Theory]
    [InlineData(InteractionLogKinds.Viewing, InteractionChannel.Viewing)]
    [InlineData(InteractionLogKinds.Note, InteractionChannel.Note)]
    public async Task Viewing_and_note_ignore_any_supplied_direction(string kind, InteractionChannel channel)
    {
        var service = Service(OwnLead());

        var result = await service.LogAsync(
            Request(kind, channel, InteractionDirection.CustomerToUs));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(InteractionDirection.NotApplicable, Assert.Single(Repository.Interactions).Direction);
    }

    [Fact]
    public async Task An_agent_cannot_log_on_another_agents_lead()
    {
        var lead = OwnLead();
        lead.AssignedStaffId = OtherAgentId;
        var service = Service(lead, Roles.Agent, AgentId);

        var result = await service.LogAsync(
            Request(InteractionLogKinds.Call, InteractionChannel.Call, InteractionDirection.CustomerToUs));

        Assert.False(result.Ok);
        Assert.Contains("assigned to them", result.Message, StringComparison.Ordinal);
        Assert.Empty(Repository.Interactions);
    }

    // ---- presets -------------------------------------------------------------------------------

    [Theory]
    [InlineData(InteractionChannel.Call)]
    [InlineData(InteractionChannel.Sms)]
    [InlineData(InteractionChannel.Email)]
    public void The_customer_replied_preset_is_an_inbound_message(InteractionChannel channel)
    {
        var preset = QuickLogPresets.CustomerReplied(channel);

        Assert.Equal(QuickLogPresets.CustomerRepliedKey, preset.Key);
        Assert.Equal(channel, preset.Channel);
        Assert.Equal(InteractionDirection.CustomerToUs, preset.Direction);
        Assert.Null(preset.TargetStage);
    }

    [Theory]
    [InlineData(InteractionChannel.Call)]
    [InlineData(InteractionChannel.Sms)]
    [InlineData(InteractionChannel.Email)]
    public void The_we_contacted_preset_is_an_outbound_message(InteractionChannel channel)
    {
        var preset = QuickLogPresets.WeContacted(channel);

        Assert.Equal(QuickLogPresets.WeContactedKey, preset.Key);
        Assert.Equal(channel, preset.Channel);
        Assert.Equal(InteractionDirection.UsToCustomer, preset.Direction);
    }

    [Fact]
    public void The_viewing_attended_preset_logs_the_record_the_scoring_rule_reads()
    {
        var preset = QuickLogPresets.ViewingAttended();

        Assert.Equal(InteractionChannel.Viewing, preset.Channel);
        Assert.Equal(InteractionDirection.NotApplicable, preset.Direction);
        Assert.True(QuickLogPresets.LogsInteraction(preset));

        var facts = LeadScoreCalculator.Facts(
            [Interaction(InteractionChannel.Viewing, InteractionDirection.NotApplicable)],
            [], LeadStage.Viewing, 1, Now);
        Assert.True(facts.ViewingAttended);
    }

    [Fact]
    public void The_viewing_requested_preset_moves_the_lead_because_that_is_what_scoring_reads()
    {
        var preset = QuickLogPresets.ViewingRequested();

        Assert.Equal(LeadStage.Viewing, preset.TargetStage);
        Assert.Null(preset.Channel);
        Assert.False(QuickLogPresets.LogsInteraction(preset));

        var facts = LeadScoreCalculator.Facts([], [], preset.TargetStage!.Value, 1, Now);
        Assert.True(facts.ViewingRequested);
    }

    [Fact]
    public void A_quick_log_preset_only_accepts_a_message_channel()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => QuickLogPresets.CustomerReplied(InteractionChannel.Viewing));
    }

    // ---- harness -------------------------------------------------------------------------------

    private static readonly FakeInteractionRepository Repository = new();

    private static Lead OwnLead() => new()
    {
        Id = LeadId,
        Stage = LeadStage.Contacted,
        AssignedStaffId = AgentId,
        LastActivityAtUtc = Now,
        Contact = new Contact { FullName = "Maria Reyes" },
        Parcel = new Parcel { Label = "Lot 14" }
    };

    private static Interaction Interaction(InteractionChannel channel, InteractionDirection direction) =>
        new() { Channel = channel, Direction = direction };

    private static LogInteractionRequest Request(
        string kind, InteractionChannel channel, InteractionDirection direction) =>
        new(LeadId, kind, channel, Now, "Logged by the test", null, direction);

    private static InteractionService Service(Lead lead, string role = Roles.Agent, Guid? userId = null)
    {
        Repository.Reset();
        var user = new TestUser(role, userId ?? AgentId);
        var uow = new FakeUnitOfWork(new FakeLeadRepository(lead));
        return new InteractionService(
            new FakeUnitOfWorkFactory(uow),
            new EventCollector(),
            user,
            new TestClock(),
            new TenantAccessPolicy(user));
    }

    private sealed class FakeUnitOfWorkFactory(FakeUnitOfWork uow) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => uow;
    }

    private sealed class FakeUnitOfWork(FakeLeadRepository leads) : ITenantUnitOfWork
    {
        public ILeadRepository Leads => leads;

        public Task<int> SaveAsync() => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public IInteractionRepository Interactions => Repository;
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
        public ISettingRepository Settings => throw new NotSupportedException();
    }

    private sealed class FakeLeadRepository(Lead lead) : ILeadRepository
    {
        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) => Task.FromResult<Lead?>(lead);
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) => Task.FromResult<Lead?>(lead);
        public Task<IReadOnlyList<Lead>> ListAsync(LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) => throw new NotSupportedException();
        public void Add(Lead lead) => throw new NotSupportedException();
    }

    private sealed class FakeInteractionRepository : IInteractionRepository
    {
        public List<Interaction> Interactions { get; } = [];

        public void Reset() => Interactions.Clear();

        public Task<IReadOnlyList<Interaction>> ListAsync(Guid? leadId, InteractionType? type, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Interaction>>(Interactions);

        public Task<IReadOnlyList<Interaction>> ListByLeadAsync(Guid leadId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Interaction>>(Interactions);

        public void Add(Interaction interaction) => Interactions.Add(interaction);
    }

    private sealed class TestUser(string role, Guid? userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string UserName => "Tester";
        public Guid? TenantId => Guid.Parse("22222222-2222-2222-2222-222222222222");
        public Guid? BranchId => null;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.B;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => false;
    }

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow => Now;
        public DateTime ToLocal(DateTime utc) => utc;
    }

    private sealed class EventCollector : IDomainEventDispatcher
    {
        public List<object> Dispatched { get; } = [];

        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            Dispatched.Add(domainEvent);
            return Task.CompletedTask;
        }
    }
}
