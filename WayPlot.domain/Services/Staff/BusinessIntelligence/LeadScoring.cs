using System.Text.Json;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// The documented lead-scoring table (WayPlot_CRM_Documentation_v3, "Lead Scoring") as numbers a
/// tenant can change: capture +10, a reply +15, more than one parcel +10, a viewing request +25,
/// an attended viewing +20, and -10 for every quiet period. Bands: Cold 0-24, Warm 25-59, Hot 60+.
/// </summary>
public sealed record LeadScoringRules(
    int Captured = 10,
    int Replied = 15,
    int MultipleParcels = 10,
    int ViewingRequested = 25,
    int ViewingAttended = 20,
    int InactivityPenalty = 10,
    int InactivityDays = 14,
    int WarmAt = 25,
    int HotAt = 60)
{
    public static readonly LeadScoringRules Default = new();
}

/// <summary>What the calculator needs from one lead, built from records that already exist.</summary>
public sealed record LeadScoreFacts(
    int ReplyCount,
    int ParcelCount,
    bool ViewingRequested,
    bool ViewingAttended,
    DateTime LastActivityAtUtc)
{
    /// <summary>
    /// How many of <see cref="ReplyCount"/> were logged before interactions had a direction. They still
    /// count, so no lead changes band, but the breakdown says why they count.
    /// </summary>
    public int LegacyReplyCount { get; init; }
}

/// <summary>A score and the band it falls in.</summary>
public sealed record LeadScore(int Score, LeadTemperature Temperature);

/// <summary>One line of the explanation: the rule, the points it added, and when it happened when known.</summary>
public sealed record LeadScoreContribution(string Rule, int Points, DateTime? AtUtc = null);

/// <summary>
/// The score with the lines that add up to it, for the "why is this Hot?" panel. Built on demand for one
/// lead, never for a whole board: the pipeline cards only need the band.
/// </summary>
public sealed record LeadScoreBreakdown(
    int Score,
    LeadTemperature Temperature,
    IReadOnlyList<LeadScoreContribution> Contributions);

/// <summary>
/// Tier B lead scoring. Pure: no clock, database or screen is touched, so every band and every rule
/// override can be tested directly. The score is never stored and never goes below zero.
/// No per-card explanation is built: the pipeline shows only the band, so a sentence for every lead
/// added on every board load would be written and then discarded.
/// </summary>
public static class LeadScoreCalculator
{
    public static LeadScore Calculate(LeadScoreFacts facts, LeadScoringRules rules, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rules);

        var now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        var lastActivity = DateTime.SpecifyKind(facts.LastActivityAtUtc, DateTimeKind.Utc);

        var score = rules.Captured + rules.Replied * facts.ReplyCount;
        if (facts.ParcelCount > 1)
            score += rules.MultipleParcels;
        if (facts.ViewingRequested)
            score += rules.ViewingRequested;
        if (facts.ViewingAttended)
            score += rules.ViewingAttended;

        var quietDays = Math.Max(0, (now - lastActivity).Days);
        if (rules.InactivityDays > 0)
            score -= rules.InactivityPenalty * (quietDays / rules.InactivityDays);

        score = Math.Max(0, score);
        return new LeadScore(score, Band(score, rules));
    }

    /// <summary>
    /// The same arithmetic as <see cref="Calculate"/>, with one line per rule that scored. A penalty line
    /// only appears once a whole inactive period has passed, so the lines always add up to the total.
    /// </summary>
    public static LeadScoreBreakdown Breakdown(LeadScoreFacts facts, LeadScoringRules rules, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rules);

        var now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        var lastActivity = DateTime.SpecifyKind(facts.LastActivityAtUtc, DateTimeKind.Utc);
        var contributions = new List<LeadScoreContribution>
        {
            new("Lead captured", rules.Captured)
        };

        var customerReplies = facts.ReplyCount - facts.LegacyReplyCount;
        if (customerReplies > 0)
        {
            contributions.Add(new(
                customerReplies == 1 ? "Customer replied" : $"Customer replied ({customerReplies})",
                rules.Replied * customerReplies));
        }
        if (facts.LegacyReplyCount > 0)
        {
            contributions.Add(new(
                facts.LegacyReplyCount == 1
                    ? "Customer replied (logged before direction existed)"
                    : $"Customer replies ({facts.LegacyReplyCount}) (logged before direction existed)",
                rules.Replied * facts.LegacyReplyCount));
        }
        if (facts.ParcelCount > 1)
            contributions.Add(new($"Asked about {facts.ParcelCount} parcels", rules.MultipleParcels));
        if (facts.ViewingRequested)
            contributions.Add(new("Requested a viewing", rules.ViewingRequested));
        if (facts.ViewingAttended)
            contributions.Add(new("Attended a viewing", rules.ViewingAttended));

        var quietDays = Math.Max(0, (now - lastActivity).Days);
        var periods = rules.InactivityDays > 0 ? quietDays / rules.InactivityDays : 0;
        if (periods > 0)
        {
            contributions.Add(new(
                periods == 1
                    ? $"No activity for {rules.InactivityDays} days"
                    : $"No activity for {periods} periods of {rules.InactivityDays} days",
                -rules.InactivityPenalty * periods));
        }

        // The total never goes below zero, so a heavy penalty shows its lines but the score stops at Cold.
        var score = Math.Max(0, contributions.Sum(item => item.Points));
        return new LeadScoreBreakdown(score, Band(score, rules), contributions);
    }

    /// <summary>
    /// Reads the facts from the records Tier A already writes. A reply is a logged call, SMS or email
    /// that came from the customer; an outbound one earns nothing, and a row from before the direction
    /// existed still counts so no existing lead changes band. A viewing was requested when the lead
    /// reached the Viewing stage; it was attended when a Viewing interaction exists or the lead moved
    /// out of Viewing anywhere but Lost. Parcels are counted by the caller from the contact's own leads.
    /// </summary>
    public static LeadScoreFacts Facts(
        IReadOnlyList<Interaction> interactions,
        IReadOnlyList<StageHistory> history,
        LeadStage stage,
        int parcelCount,
        DateTime lastActivityAtUtc)
    {
        ArgumentNullException.ThrowIfNull(interactions);
        ArgumentNullException.ThrowIfNull(history);

        var replies = 0;
        var legacyReplies = 0;
        foreach (var interaction in interactions)
        {
            if (interaction.Channel is not (InteractionChannel.Call
                or InteractionChannel.Sms or InteractionChannel.Email))
                continue;

            if (interaction.Direction == InteractionDirection.CustomerToUs)
                replies++;
            else if (interaction.Direction == InteractionDirection.Unknown)
            {
                replies++;
                legacyReplies++;
            }
        }
        var viewingRequested = stage == LeadStage.Viewing
            || history.Any(item => item.ToStage == LeadStage.Viewing);
        var viewingAttended = interactions.Any(item => item.Channel == InteractionChannel.Viewing)
            || history.Any(item => item.FromStage == LeadStage.Viewing
                && item.ToStage is not (LeadStage.Viewing or LeadStage.Lost));

        return new LeadScoreFacts(replies, Math.Max(1, parcelCount), viewingRequested, viewingAttended,
            lastActivityAtUtc) { LegacyReplyCount = legacyReplies };
    }

    /// <summary>Cold below WarmAt, Warm below HotAt, Hot at or above HotAt. Both edges are inclusive.</summary>
    public static LeadTemperature Band(int score, LeadScoringRules rules) =>
        score >= rules.HotAt ? LeadTemperature.Hot
        : score >= rules.WarmAt ? LeadTemperature.Warm
        : LeadTemperature.Cold;
}

/// <summary>
/// The tenant setting that overrides the point values. A missing, unreadable or partial setting
/// falls back per field to LeadScoringRules.Default, so a hand-written row can change one number.
/// </summary>
public static class LeadScoringRulesJson
{
    public const string SettingKey = "lead-scoring-rules.v1";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static LeadScoringRules Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return LeadScoringRules.Default;

        Payload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<Payload>(json, Options);
        }
        catch (JsonException)
        {
            return LeadScoringRules.Default;
        }
        if (payload is null) return LeadScoringRules.Default;

        var defaults = LeadScoringRules.Default;
        var warmAt = payload.WarmAt ?? defaults.WarmAt;
        var hotAt = payload.HotAt ?? defaults.HotAt;
        if (hotAt <= warmAt)
        {
            warmAt = defaults.WarmAt;
            hotAt = defaults.HotAt;
        }

        return new LeadScoringRules(
            Math.Max(0, payload.Captured ?? defaults.Captured),
            Math.Max(0, payload.Replied ?? defaults.Replied),
            Math.Max(0, payload.MultipleParcels ?? defaults.MultipleParcels),
            Math.Max(0, payload.ViewingRequested ?? defaults.ViewingRequested),
            Math.Max(0, payload.ViewingAttended ?? defaults.ViewingAttended),
            Math.Max(0, payload.InactivityPenalty ?? defaults.InactivityPenalty),
            payload.InactivityDays > 0 ? payload.InactivityDays.Value : defaults.InactivityDays,
            warmAt,
            hotAt);
    }

    /// <summary>
    /// The version metadata an edit writes. A row from before the editor, or one typed by hand, has none
    /// and reads as version 0, which is what the editor shows as "defaults, never saved".
    /// </summary>
    public static LeadScoringRulesVersion ReadVersion(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return LeadScoringRulesVersion.None;

        VersionPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<VersionPayload>(json, Options);
        }
        catch (JsonException)
        {
            return LeadScoringRulesVersion.None;
        }
        if (payload?.Version is not > 0) return LeadScoringRulesVersion.None;

        return new LeadScoringRulesVersion(payload.Version.Value, payload.ChangedAtUtc, payload.ChangedBy);
    }

    /// <summary>
    /// Writes the documented table plus the version metadata. The reader ignores unknown fields and clamps
    /// each point, so an older build still loads this row and a hand-typed row still loads here.
    /// </summary>
    public static string Write(
        LeadScoringRules rules, int version, DateTime changedAtUtc, string? changedBy) =>
        JsonSerializer.Serialize(new SavedPayload(
            rules.Captured, rules.Replied, rules.MultipleParcels, rules.ViewingRequested,
            rules.ViewingAttended, rules.InactivityPenalty, rules.InactivityDays,
            rules.WarmAt, rules.HotAt, version, changedAtUtc, changedBy));

    private sealed record Payload(
        int? Captured,
        int? Replied,
        int? MultipleParcels,
        int? ViewingRequested,
        int? ViewingAttended,
        int? InactivityPenalty,
        int? InactivityDays,
        int? WarmAt,
        int? HotAt);

    private sealed record VersionPayload(int? Version, DateTime? ChangedAtUtc, string? ChangedBy);

    private sealed record SavedPayload(
        int Captured,
        int Replied,
        int MultipleParcels,
        int ViewingRequested,
        int ViewingAttended,
        int InactivityPenalty,
        int InactivityDays,
        int WarmAt,
        int HotAt,
        int Version,
        DateTime ChangedAtUtc,
        string? ChangedBy);
}

/// <summary>The version an edit wrote. <see cref="None"/> means the row has never been saved by the editor.</summary>
public sealed record LeadScoringRulesVersion(int Version, DateTime? ChangedAtUtc, string? ChangedBy)
{
    public static readonly LeadScoringRulesVersion None = new(0, null, null);
}
