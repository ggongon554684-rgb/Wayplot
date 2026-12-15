using WayPlot.domain.Common;

namespace WayPlot.domain.Services.Staff.MainTransaction;

/// <summary>
/// One quick-log action. The presets live in the domain so a screen never builds an interaction by
/// hand and the scoring rules stay in one place. <see cref="TargetStage"/> is set only when the action
/// has to move the lead, because that is the record scoring reads for a requested viewing.
/// </summary>
public sealed record QuickLogPreset(
    string Key,
    string Label,
    InteractionChannel? Channel,
    InteractionDirection Direction,
    LeadStage? TargetStage = null);

/// <summary>The four one-click actions offered wherever an interaction can be logged.</summary>
public static class QuickLogPresets
{
    public const string CustomerRepliedKey = "customer-replied";
    public const string WeContactedKey = "we-contacted";
    public const string ViewingAttendedKey = "viewing-attended";
    public const string ViewingRequestedKey = "viewing-requested";

    /// <summary>A customer reply earns points. Only Call, Text and Email can carry a direction.</summary>
    public static QuickLogPreset CustomerReplied(InteractionChannel channel) => new(
        CustomerRepliedKey,
        "Customer replied",
        RequireMessageChannel(channel),
        InteractionDirection.CustomerToUs);

    public static QuickLogPreset WeContacted(InteractionChannel channel) => new(
        WeContactedKey,
        "We contacted the customer",
        RequireMessageChannel(channel),
        InteractionDirection.UsToCustomer);

    /// <summary>
    /// Scoring reads an attended viewing from a logged Viewing interaction, which is exactly what this
    /// writes. It carries no direction, so the service stores NotApplicable.
    /// </summary>
    public static QuickLogPreset ViewingAttended() => new(
        ViewingAttendedKey,
        "Viewing attended",
        InteractionChannel.Viewing,
        InteractionDirection.NotApplicable);

    /// <summary>
    /// Scoring reads a requested viewing from the lead reaching the Viewing stage, so this action moves
    /// the lead there through the normal stage rules instead of inventing a second record.
    /// </summary>
    public static QuickLogPreset ViewingRequested() => new(
        ViewingRequestedKey,
        "Viewing requested",
        null,
        InteractionDirection.NotApplicable,
        LeadStage.Viewing);

    /// <summary>True when the action logs an interaction; false when it only moves the lead.</summary>
    public static bool LogsInteraction(QuickLogPreset preset) => preset.Channel is not null;

    private static InteractionChannel RequireMessageChannel(InteractionChannel channel) =>
        channel is InteractionChannel.Call or InteractionChannel.Sms or InteractionChannel.Email
            ? channel
            : throw new ArgumentOutOfRangeException(
                nameof(channel), channel, "A quick log needs Call, Text or Email.");
}

/// <summary>The plain words a direction is shown in. <c>null</c> means there is nothing to show.</summary>
public static class InteractionDirectionText
{
    public const string CustomerToUs = "Customer to us";
    public const string UsToCustomer = "Us to customer";
    public const string NotRecorded = "Not recorded";

    public static string? Describe(InteractionDirection direction) => direction switch
    {
        InteractionDirection.CustomerToUs => CustomerToUs,
        InteractionDirection.UsToCustomer => UsToCustomer,
        InteractionDirection.Unknown => NotRecorded,
        _ => null
    };
}
