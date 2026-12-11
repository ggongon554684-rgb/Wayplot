using WayPlot.domain.Common;

namespace WayPlot.UI;

/// <summary>A pill's tinted fill and its matching text colour. Pills have no outline.</summary>
public readonly record struct PillStyle(Color Back, Color Text);

/// <summary>
/// Maps a (category, value) pair to a pill tint/text pair. Categories and values are matched
/// without regard to case. Unknown pairs fall back to the neutral pill pair; the caller still
/// shows the original text. Only Tier A categories are registered here. No domain type is referenced.
/// </summary>
public static class StatusStyleRegistry
{
    private static readonly object Sync = new();
    private static readonly Dictionary<string, Dictionary<string, PillStyle>> Styles =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly PillStyle Green = new(Theme.PillGreenBack, Theme.PillGreenText);
    private static readonly PillStyle Amber = new(Theme.PillAmberBack, Theme.PillAmberText);
    private static readonly PillStyle Red = new(Theme.PillRedBack, Theme.PillRedText);
    private static readonly PillStyle Blue = new(Theme.PillBlueBack, Theme.PillBlueText);
    private static readonly PillStyle Purple = new(Theme.PillPurpleBack, Theme.PillPurpleText);
    private static readonly PillStyle Neutral = new(Theme.PillNeutralBack, Theme.PillNeutralText);
    private static readonly PillStyle Navy = new(Theme.PillNavyBack, Theme.PillNavyText);

    static StatusStyleRegistry()
    {
        Register("PipelineStage", "New", Neutral);
        Register("PipelineStage", "Contacted", Blue);
        Register("PipelineStage", "Viewing", Purple);
        Register("PipelineStage", "Negotiation", Amber);
        Register("PipelineStage", "Closed", Green);
        Register("PipelineStage", "Lost", Red);

        // Exact ParcelStatus names from WayPlot.domain.Common.Enums.cs.
        Register("ParcelStatus", "Available", Green);
        Register("ParcelStatus", "Reserved", Amber);
        Register("ParcelStatus", "Sold", Blue);
        Register("ParcelStatus", "Leased", Purple);

        // Exact PaymentStatus names: AwaitingAdmin, Confirmed, Returned.
        Register("PaymentStatus", "AwaitingAdmin", Amber);
        Register("PaymentStatus", "Confirmed", Green);
        Register("PaymentStatus", "Returned", Red);

        // Exact DealStatus names: Current, Overdue, FullyPaid, Cancelled, Defaulted.
        Register("DealStatus", "Current", Green);
        // Presentation-only state for a confirmed-pending deal; not a DealStatus enum member.
        Register("DealStatus", "PendingConfirmation", Amber);
        Register("DealStatus", "Overdue", Red);
        Register("DealStatus", "FullyPaid", Green);
        Register("DealStatus", "Cancelled", Neutral);
        Register("DealStatus", "Defaulted", Red);

        // Exact CommissionStatus names, including the two that were missing in Phase 1b.
        Register("CommissionStatus", "Pending", Amber);
        Register("CommissionStatus", "Approved", Green);
        Register("CommissionStatus", "Paid", Green);
        Register("CommissionStatus", "Cancelled", Neutral);
        Register("CommissionStatus", "PaidNeedsReview", Amber);

        Register("ContactTag", "Client", Navy);

        // Tier B lead temperature: the band word is always shown, so the tint is never the only meaning.
        Register("LeadTemperature", "Cold", Neutral);
        Register("LeadTemperature", "Warm", Amber);
        Register("LeadTemperature", "Hot", Green);

        // Campaign status words exactly as the campaign service writes them.
        Register("CampaignStatus", "Draft", Neutral);
        Register("CampaignStatus", "Waiting for approval", Amber);
        Register("CampaignStatus", "Approved", Blue);
        Register("CampaignStatus", "Sent", Green);
        Register("CampaignStatus", "Cancelled", Neutral);
        Register("CampaignStatus", "Expired", Red);
    }

    /// <summary>Adds or replaces one mapping with an explicit tint/text pair.</summary>
    public static void Register(string category, string value, Color back, Color text) =>
        Register(category, value, new PillStyle(back, text));

    /// <summary>Compatibility overload: neutral fill with the supplied colour as text.</summary>
    public static void Register(string category, string value, Color color) =>
        Register(category, value, Theme.PillNeutralBack, color);

    /// <summary>Returns the neutral pill pair when either the category or the value is unknown.</summary>
    public static PillStyle Resolve(string category, string value)
    {
        if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(value)) return Neutral;

        lock (Sync)
        {
            return Styles.TryGetValue(category, out var values)
                   && values.TryGetValue(value, out var style)
                ? style
                : Neutral;
        }
    }

    /// <summary>Text colour only, for callers that still render a single-colour status.</summary>
    public static Color ResolveTextColor(string category, string value) => Resolve(category, value).Text;

    private static void Register(string category, string value, PillStyle style)
    {
        if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(value)) return;

        lock (Sync)
        {
            if (!Styles.TryGetValue(category, out var values))
            {
                values = new Dictionary<string, PillStyle>(StringComparer.OrdinalIgnoreCase);
                Styles.Add(category, values);
            }
            values[value] = style;
        }
    }
}
