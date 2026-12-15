using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.UI.Controls;

namespace WayPlot.UI.Presentation;

/// <summary>One provider-ordered stage card and the leads currently loaded in that stage.</summary>
public sealed record PipelineStageGroup(
    string StageKey,
    string StageName,
    IReadOnlyList<LeadCardDto> Leads);

/// <summary>
/// Headless M4 rules for the pipeline summary. Stage order and names always come from the board
/// supplied by the configured provider; this class only groups, counts and caps what was loaded.
/// </summary>
public static class PipelineSummaryPresentation
{
    public const int VisibleLeadLimit = 6;
    public const string OtherStageKey = "Other";
    public const string OtherStageName = "Other";

    public static IReadOnlyList<PipelineStageGroup> GroupByStage(PipelineBoardDto? board)
    {
        if (board?.Columns is null) return Array.Empty<PipelineStageGroup>();

        var groups = board.Columns
            .Where(column => column is not null)
            .Select(column => new PipelineStageGroup(
                column.StageKey ?? string.Empty,
                column.StageName ?? string.Empty,
                column.Cards ?? Array.Empty<LeadCardDto>()))
            .ToList();

        var knownKeys = new HashSet<string>(
            groups.Select(group => group.StageKey), StringComparer.Ordinal);
        var unmatched = board.Columns
            .Where(column => column.Cards is not null)
            .SelectMany(column => column.Cards!)
            .Where(card => card is not null &&
                           !knownKeys.Contains(PipelineStageDefinition.Key(card.Stage)))
            .ToList();
        if (unmatched.Count > 0)
            groups.Add(new PipelineStageGroup(
                OtherStageKey, OtherStageName, unmatched.AsReadOnly()));

        return groups.AsReadOnly();
    }

    /// <summary>Layout-only removal of the Closed and Lost cards. No data is changed.</summary>
    public static IReadOnlyList<PipelineStageGroup> ForDisplay(
        IReadOnlyList<PipelineStageGroup> groups, bool includeClosedAndLost)
    {
        if (includeClosedAndLost) return groups;
        return groups.Where(group => !IsClosedOrLostStage(group.StageKey)).ToList().AsReadOnly();
    }

    public static IReadOnlyList<LeadCardDto> VisibleLeads(
        PipelineStageGroup group, bool expanded) =>
        expanded
            ? group.Leads
            : group.Leads.Take(VisibleLeadLimit).ToList().AsReadOnly();

    public static int HiddenLeadCount(PipelineStageGroup group, bool expanded) =>
        expanded ? 0 : Math.Max(0, group.Leads.Count - VisibleLeadLimit);

    public static bool IsClosedOrLostStage(string stageKey) =>
        string.Equals(stageKey, PipelineStageDefinition.Key(LeadStage.Closed), StringComparison.Ordinal) ||
        string.Equals(stageKey, PipelineStageDefinition.Key(LeadStage.Lost), StringComparison.Ordinal);

    public static SummaryCounts Counts(IReadOnlyList<PipelineStageGroup> groups)
    {
        var closedKey = PipelineStageDefinition.Key(LeadStage.Closed);
        var lostKey = PipelineStageDefinition.Key(LeadStage.Lost);
        var total = 0;
        var open = 0;
        var closed = 0;
        var lost = 0;
        foreach (var group in groups)
        {
            var count = group.Leads.Count;
            total += count;
            if (IsClosedOrLostStage(group.StageKey))
            {
                if (string.Equals(group.StageKey, closedKey, StringComparison.Ordinal)) closed += count;
                if (string.Equals(group.StageKey, lostKey, StringComparison.Ordinal)) lost += count;
            }
            else
            {
                open += count;
            }
        }

        return new SummaryCounts(total, open, closed, lost);
    }

    /// <summary>
    /// True when the fixed summary tiles fit on one measured row; below that width they stack two
    /// per row. The Closed and Lost tiles are absent while their cards are hidden.
    /// </summary>
    public static bool UseSingleTileRow(int availableWidth, int tileWidth, int gap, int tileCount = 4) =>
        tileCount > 0 && tileWidth > 0 && gap >= 0 &&
        availableWidth >= tileCount * tileWidth + (tileCount - 1) * gap;
}

/// <summary>Counts derived only from the leads already loaded for the screen.</summary>
public sealed record SummaryCounts(int Total, int Open, int Closed, int Lost);
