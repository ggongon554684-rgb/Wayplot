using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// Turns a selected Business Intelligence row into a segment-focused campaign seed. Individual
/// contact, client, or agent names stay out of the campaign title and reason so a promo campaign
/// targets the cohort behind the metric rather than a single person's row.
/// </summary>
public static class BiCampaignSeedBuilder
{
    private const int MaxNameLength = 120;
    private const int MaxReasonLength = 500;
    private const int MaxRowKeyLength = 200;

    private static readonly HashSet<string> ExcludedColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "Lead", "Client", "Who", "Recipient", "Agent", "Logged by",
        "Confirmed", "Captured", "Last activity", "Date", "Receipt",
        "When", "Where", "Why", "Deleted", "Campaign"
    };

    public static BiCampaignSeed FromRow(BiDrilldown drilldown, int rowIndex)
    {
        ArgumentNullException.ThrowIfNull(drilldown);
        if (rowIndex < 0 || rowIndex >= drilldown.Rows.Count)
            throw new ArgumentOutOfRangeException(nameof(rowIndex));

        var cells = drilldown.Rows[rowIndex].Cells;
        var sourceText = ValueAt(drilldown, cells, "Source");
        var stageText = ValueAt(drilldown, cells, "Stage");
        var parcelText = NormalizeParcel(ValueAt(drilldown, cells, "Parcel"));
        var statusText = ValueAt(drilldown, cells, "Status");
        var kindText = ValueAt(drilldown, cells, "Kind");
        var branchText = ValueAt(drilldown, cells, "Branch");

        var suggestedSource = ParseLeadSource(sourceText);

        string segmentLabel;
        string campaignName;
        string reason;

        switch (drilldown.Key)
        {
            case "lead-source" when sourceText is not null:
                segmentLabel = sourceText;
                campaignName = $"{sourceText} leads campaign";
                reason = $"Based on Business Intelligence — {drilldown.Title} ({sourceText}). Follow up and re-engage leads from this source.";
                break;

            case "open-leads" or "conversion" or "funnel":
                segmentLabel = JoinNonEmpty([stageText, parcelText]) ?? drilldown.Title;
                campaignName = parcelText is not null && stageText is not null
                    ? $"{stageText} leads — {parcelText}"
                    : stageText is not null
                        ? $"{stageText} leads campaign"
                        : parcelText is not null
                            ? $"{drilldown.Title} — {parcelText}"
                            : $"{drilldown.Title} campaign";
                reason = $"Based on Business Intelligence — {drilldown.Title} ({segmentLabel}). Re-engage active leads in this segment.";
                break;

            case "deals-status" when statusText is not null:
                segmentLabel = JoinNonEmpty([statusText, parcelText]) ?? statusText;
                campaignName = $"{statusText} deals follow-up";
                reason = $"Based on Business Intelligence — {drilldown.Title} ({segmentLabel}). Reach out to leads or clients in this segment.";
                break;

            case "service-cases" when kindText is not null:
                segmentLabel = JoinNonEmpty([kindText, statusText]) ?? kindText;
                campaignName = $"{kindText} follow-up campaign";
                reason = $"Based on Business Intelligence — {drilldown.Title} ({segmentLabel}). Follow up on customer care outcomes.";
                break;

            case "branches-rollup" when branchText is not null:
                segmentLabel = branchText;
                campaignName = $"{branchText} branch campaign";
                reason = $"Based on Business Intelligence — {drilldown.Title} ({branchText}). Boost outreach for this branch.";
                break;

            default:
                segmentLabel = ExtractSegmentSummary(drilldown, cells) ?? drilldown.Title;
                campaignName = string.Equals(segmentLabel, drilldown.Title, StringComparison.OrdinalIgnoreCase)
                    ? $"{drilldown.Title} campaign"
                    : $"{drilldown.Title} — {segmentLabel}";
                reason = $"Based on Business Intelligence — {drilldown.Title} ({segmentLabel}).";
                break;
        }

        campaignName = Truncate(campaignName, MaxNameLength);
        reason = Truncate(reason, MaxReasonLength);

        var rowKeyPrefix = $"{drilldown.Key}:{rowIndex}:";
        var maxSegmentLength = Math.Max(0, MaxRowKeyLength - rowKeyPrefix.Length);
        var rowKey = rowKeyPrefix + Truncate(segmentLabel, maxSegmentLength);

        return new BiCampaignSeed(
            drilldown.Key,
            rowKey,
            drilldown.Title,
            reason,
            campaignName,
            suggestedSource,
            parcelText);
    }

    private static string? ValueAt(BiDrilldown drilldown, IReadOnlyList<string> cells, string columnName)
    {
        var count = Math.Min(drilldown.Columns.Count, cells.Count);
        for (var index = 0; index < count; index++)
        {
            if (string.Equals(drilldown.Columns[index].Name, columnName, StringComparison.OrdinalIgnoreCase))
            {
                var value = cells[index]?.Trim();
                return string.IsNullOrWhiteSpace(value) || value == "—" ? null : value;
            }
        }
        return null;
    }

    private static string? NormalizeParcel(string? value) =>
        value is null || string.Equals(value, "None", StringComparison.OrdinalIgnoreCase)
            ? null
            : value;

    private static string? ExtractSegmentSummary(BiDrilldown drilldown, IReadOnlyList<string> cells)
    {
        var parts = new List<string>();
        var count = Math.Min(drilldown.Columns.Count, cells.Count);
        for (var index = 0; index < count; index++)
        {
            var column = drilldown.Columns[index];
            if (column.IsNumeric || ExcludedColumns.Contains(column.Name))
                continue;

            var value = cells[index]?.Trim();
            if (string.IsNullOrWhiteSpace(value) || value == "—")
                continue;

            parts.Add(value);
        }

        return JoinNonEmpty(parts);
    }

    private static string? JoinNonEmpty(IEnumerable<string?> values)
    {
        var parts = values
            .Select(value => value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    private static LeadSource? ParseLeadSource(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var normalized = CompactToken(text);
        foreach (var source in Enum.GetValues<LeadSource>())
        {
            if (string.Equals(CompactToken(source.ToString()), normalized, StringComparison.OrdinalIgnoreCase))
                return source;
        }
        return null;
    }

    private static string CompactToken(string value) =>
        new(value.Where(char.IsLetterOrDigit).ToArray());

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
