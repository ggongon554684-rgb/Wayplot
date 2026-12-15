using WayPlot.domain.Contracts.Staff.BusinessIntelligence;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// The rule for the reader's own date window. A window is either a whole pair of dates or nothing:
/// the dashboard never guesses an open end, and a backwards window would compute nothing while
/// looking like a filter that found no records. The screen shows the message; the service refuses
/// the request with it.
/// </summary>
public static class BiRangeRules
{
    public const string MissingEndMessage =
        "Choose both a start date and an end date for the custom period.";

    public const string BackwardsMessage =
        "The start date must be on or before the end date.";

    /// <summary>Why the window cannot be used, or null when the filter is usable.</summary>
    public static string? InvalidReason(BiFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.Period != BiPeriod.Custom) return null;
        if (filter.FromUtc is null || filter.ToUtc is null) return MissingEndMessage;
        if (filter.FromUtc.Value.Date > filter.ToUtc.Value.Date) return BackwardsMessage;
        return null;
    }
}
