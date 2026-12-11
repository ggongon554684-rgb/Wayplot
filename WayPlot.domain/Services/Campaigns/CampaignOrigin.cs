namespace WayPlot.domain.Services.Campaigns;

/// <summary>
/// The dashboard card and row a campaign was started from, in words. The campaign stores only the two
/// keys the BI screen wrote (<c>OriginKpiKey</c> and <c>OriginRowKey</c>), so this turns them back into
/// the label a Tenant Admin recognises before approving the campaign. Pure: no clock, database or screen.
/// </summary>
public static class CampaignOrigin
{
    /// <summary>
    /// The sentence the detail pane shows, or null when the campaign was started on the Campaigns screen
    /// instead of from a dashboard row.
    /// </summary>
    public static string? Describe(string? kpiKey, string? rowKey)
    {
        if (string.IsNullOrWhiteSpace(kpiKey))
            return null;

        var title = Title(kpiKey);
        var note = Note(rowKey);
        return string.IsNullOrWhiteSpace(note) ? title : $"{title} — {note}";
    }

    /// <summary>
    /// The row's own cells, taken from the row key the BI dialogs build as
    /// <c>card:index:cell, cell, cell</c>. A key with no cells gives an empty text.
    /// </summary>
    public static string Note(string? rowKey)
    {
        if (string.IsNullOrWhiteSpace(rowKey))
            return string.Empty;

        var text = rowKey;
        for (var skipped = 0; skipped < 2; skipped++)
        {
            var colon = text.IndexOf(':');
            if (colon < 0)
                return string.Empty;
            text = text[(colon + 1)..];
        }

        return text.Trim();
    }

    /// <summary>The card's label as the dashboard shows it. An unknown key is still readable.</summary>
    public static string Title(string? kpiKey)
    {
        var key = (kpiKey ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "pipeline" => "Pipeline value",
            "collections" => "Collected",
            "closed" => "Closed value",
            "pending-commissions" => "Pending commissions",
            "conversion" => "Lead conversion",
            "open-leads" => "Open leads",
            "trend" => "Collections and commissions",
            "deals-status" => "Deals by status",
            "lead-source" => "Where leads come from",
            "funnel" => "Pipeline funnel",
            "agents" => "Top agents by closed value",
            "methods" => "Collections by payment method",
            "service-cases" => "Customer satisfaction",
            "campaigns-deleted" => "Deleted campaigns by reason",
            _ => Humanize(key)
        };
    }

    /// <summary>A key this build does not know is shown as words rather than hidden.</summary>
    private static string Humanize(string key)
    {
        if (key.Length == 0)
            return "A dashboard row";

        var words = key.Replace('-', ' ').Replace('_', ' ').Trim();
        return words.Length == 0 ? "A dashboard row" : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
