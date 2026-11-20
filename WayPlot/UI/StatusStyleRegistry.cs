namespace WayPlot.UI;

/// <summary>
/// Maps a (category, value) pair to a colour. Categories and values are matched without regard
/// to case. Unknown pairs fall back to Theme.TextMuted; the caller still shows the original text.
/// Only Tier A categories are registered here. No domain type is referenced.
/// </summary>
public static class StatusStyleRegistry
{
    private static readonly object Sync = new();
    private static readonly Dictionary<string, Dictionary<string, Color>> Styles =
        new(StringComparer.OrdinalIgnoreCase);

    static StatusStyleRegistry()
    {
        Register("PipelineStage", "New", Theme.TextMuted);
        Register("PipelineStage", "Contacted", Theme.Info);
        Register("PipelineStage", "Viewing", Theme.Viewing);
        Register("PipelineStage", "Negotiation", Theme.Warning);
        Register("PipelineStage", "Closed", Theme.Success);
        Register("PipelineStage", "Lost", Theme.Danger);

        // Exact ParcelStatus names from WayPlot.domain.Common.Enums.cs.
        Register("ParcelStatus", "Available", Theme.Positive);
        Register("ParcelStatus", "Reserved", Theme.Caution);
        Register("ParcelStatus", "Sold", Theme.InfoColor);
        Register("ParcelStatus", "Leased", Theme.Viewing);

        // Exact PaymentStatus names: AwaitingAdmin, Confirmed, Returned.
        Register("PaymentStatus", "AwaitingAdmin", Theme.Caution);
        Register("PaymentStatus", "Confirmed", Theme.Positive);
        Register("PaymentStatus", "Returned", Theme.Negative);

        // Exact DealStatus names: Current, Overdue, FullyPaid, Cancelled, Defaulted.
        Register("DealStatus", "Current", Theme.Positive);
        Register("DealStatus", "Overdue", Theme.Negative);
        Register("DealStatus", "FullyPaid", Theme.Positive);
        Register("DealStatus", "Cancelled", Theme.TextMuted);
        Register("DealStatus", "Defaulted", Theme.Negative);

        // Exact CommissionStatus names, including the two that were missing in Phase 1b.
        Register("CommissionStatus", "Pending", Theme.Caution);
        Register("CommissionStatus", "Approved", Theme.Positive);
        Register("CommissionStatus", "Paid", Theme.Positive);
        Register("CommissionStatus", "Cancelled", Theme.TextMuted);
        Register("CommissionStatus", "PaidNeedsReview", Theme.Caution);

        Register("ContactTag", "Client", Theme.Accent);
    }

    /// <summary>Adds or replaces one mapping at runtime.</summary>
    public static void Register(string category, string value, Color color)
    {
        if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(value)) return;

        lock (Sync)
        {
            if (!Styles.TryGetValue(category, out var values))
            {
                values = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
                Styles.Add(category, values);
            }
            values[value] = color;
        }
    }

    /// <summary>Returns Theme.TextMuted when either the category or the value is unknown.</summary>
    public static Color Resolve(string category, string value)
    {
        if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(value)) return Theme.TextMuted;

        lock (Sync)
        {
            return Styles.TryGetValue(category, out var values)
                   && values.TryGetValue(value, out var colour)
                ? colour
                : Theme.TextMuted;
        }
    }
}
