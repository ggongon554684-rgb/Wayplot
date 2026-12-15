using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using Xunit;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// Tier B lead scoring against the documented table: capture +10, reply +15, more than one parcel
/// +10, viewing request +25, attended viewing +20, -10 per quiet period. Bands 0-24 Cold,
/// 25-59 Warm, 60+ Hot.
/// </summary>
public sealed class LeadScoringTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_freshly_captured_lead_scores_ten_and_is_cold()
    {
        var score = Calculate(replies: 0, parcels: 1, lastActivityDaysAgo: 0);

        Assert.Equal(10, score.Score);
        Assert.Equal(LeadTemperature.Cold, score.Temperature);
    }

    [Fact]
    public void Replies_parcels_and_a_viewing_request_follow_the_documented_points()
    {
        var score = Calculate(replies: 2, parcels: 2, lastActivityDaysAgo: 0,
            viewingRequested: true, viewingAttended: true);

        // 10 capture + 30 two replies + 10 two parcels + 25 request + 20 attended
        Assert.Equal(95, score.Score);
        Assert.Equal(LeadTemperature.Hot, score.Temperature);
    }

    [Fact]
    public void Every_full_quiet_period_costs_points_and_the_score_never_goes_negative()
    {
        var onePeriod = Calculate(replies: 0, parcels: 1, lastActivityDaysAgo: 14);
        Assert.Equal(0, onePeriod.Score);   // 10 capture - 10 for one quiet period, clamped at zero

        var twoPeriods = Calculate(replies: 1, parcels: 1, lastActivityDaysAgo: 30);
        Assert.Equal(5, twoPeriods.Score);   // 10 capture + 15 reply - 20 for two quiet periods

        var abandoned = Calculate(replies: 0, parcels: 1, lastActivityDaysAgo: 400);
        Assert.Equal(0, abandoned.Score);
        Assert.Equal(LeadTemperature.Cold, abandoned.Temperature);
    }

    [Theory]
    [InlineData(24, LeadTemperature.Cold)]
    [InlineData(25, LeadTemperature.Warm)]
    [InlineData(59, LeadTemperature.Warm)]
    [InlineData(60, LeadTemperature.Hot)]
    public void Band_edges_are_inclusive(int score, LeadTemperature expected)
    {
        Assert.Equal(expected, LeadScoreCalculator.Band(score, LeadScoringRules.Default));
    }

    [Fact]
    public void A_tenant_override_changes_the_points_and_the_bands()
    {
        var rules = LeadScoringRules.Default with { Captured = 30, HotAt = 30, WarmAt = 20 };

        var score = LeadScoreCalculator.Calculate(
            new LeadScoreFacts(0, 1, false, false, Now), rules, Now);

        Assert.Equal(30, score.Score);
        Assert.Equal(LeadTemperature.Hot, score.Temperature);
    }

    [Fact]
    public void Facts_map_replies_viewings_and_parcels_from_existing_records()
    {
        var interactions = new List<Interaction>
        {
            new() { Channel = InteractionChannel.Call },
            new() { Channel = InteractionChannel.Sms },
            new() { Channel = InteractionChannel.Note },
            new() { Channel = InteractionChannel.Viewing }
        };
        var history = new List<StageHistory>
        {
            new() { FromStage = LeadStage.Contacted, ToStage = LeadStage.Viewing },
            new() { FromStage = LeadStage.Viewing, ToStage = LeadStage.Negotiation }
        };

        var facts = LeadScoreCalculator.Facts(interactions, history, LeadStage.Negotiation, 2, Now);

        Assert.Equal(2, facts.ReplyCount);   // call and SMS; a note is not a reply and a viewing is separate
        Assert.Equal(2, facts.ParcelCount);
        Assert.True(facts.ViewingRequested);
        Assert.True(facts.ViewingAttended);
    }

    [Fact]
    public void A_viewing_that_only_ended_in_lost_was_requested_but_not_attended()
    {
        var history = new List<StageHistory>
        {
            new() { FromStage = LeadStage.Contacted, ToStage = LeadStage.Viewing },
            new() { FromStage = LeadStage.Viewing, ToStage = LeadStage.Lost }
        };

        var facts = LeadScoreCalculator.Facts([], history, LeadStage.Lost, 1, Now);

        Assert.True(facts.ViewingRequested);
        Assert.False(facts.ViewingAttended);
    }

    [Fact]
    public void Settings_read_falls_back_per_field_to_the_documented_values()
    {
        Assert.Equal(LeadScoringRules.Default, LeadScoringRulesJson.Read(null));
        Assert.Equal(LeadScoringRules.Default, LeadScoringRulesJson.Read("not json"));

        var rules = LeadScoringRulesJson.Read("{\"replied\":20,\"hotAt\":80}");

        Assert.Equal(20, rules.Replied);
        Assert.Equal(80, rules.HotAt);
        Assert.Equal(LeadScoringRules.Default.Captured, rules.Captured);
        Assert.Equal(LeadScoringRules.Default.WarmAt, rules.WarmAt);
    }

    [Fact]
    public void Settings_thresholds_that_invert_fall_back_to_the_documented_bands()
    {
        var rules = LeadScoringRulesJson.Read("{\"warmAt\":70,\"hotAt\":60}");

        Assert.Equal(LeadScoringRules.Default.WarmAt, rules.WarmAt);
        Assert.Equal(LeadScoringRules.Default.HotAt, rules.HotAt);
    }

    private static LeadScore Calculate(
        int replies,
        int parcels,
        int lastActivityDaysAgo,
        bool viewingRequested = false,
        bool viewingAttended = false) =>
        LeadScoreCalculator.Calculate(
            new LeadScoreFacts(replies, parcels, viewingRequested, viewingAttended,
                Now.AddDays(-lastActivityDaysAgo)),
            LeadScoringRules.Default,
            Now);
}
