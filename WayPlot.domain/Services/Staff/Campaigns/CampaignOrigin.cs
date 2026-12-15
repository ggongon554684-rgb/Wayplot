namespace WayPlot.domain.Services.Staff.Campaigns;

/// <summary>
/// The dashboard row a campaign was started from, in words. The campaign stores only the two keys the
/// BI screen wrote (<c>OriginKpiKey</c> and <c>OriginRowKey</c>). This turns the row key back into the
/// row's own cells and leaves the card's title to the dashboard, so the two screens can word a card
/// differently without the campaign detail going stale. Pure: no clock, database or screen.
/// </summary>
public static class CampaignOrigin
{
    /// <summary>The sentence the detail pane shows, or null when the campaign was not started from BI.</summary>
    public static string? Describe(string? kpiKey, string? rowKey)
    {
        if (string.IsNullOrWhiteSpace(kpiKey))
            return null;

        var note = Note(rowKey);
        return string.IsNullOrWhiteSpace(note) ? "A dashboard row" : note;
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
}
