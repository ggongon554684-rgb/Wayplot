using WayPlot.UI.Layout;

namespace WayPlot.UI.Presentation;

/// <summary>Headless final-state rule for the pipeline summary list.</summary>
public static class PipelineSummaryState
{
    /// <summary>Error wins, then no leads is Empty, otherwise the grid has Content.</summary>
    public static ViewState ForBoard(bool success, int leadCount) =>
        !success ? ViewState.Error : leadCount == 0 ? ViewState.Empty : ViewState.Content;

    public static string EmptyMessage(bool selectedStage) =>
        selectedStage ? "No leads in this stage" : "No leads yet";
}

/// <summary>Headless chip-selection rule. Clicking the selected chip clears it.</summary>
public static class PipelineChipSelection
{
    public static string? Select(string? current, string clicked) =>
        string.Equals(current, clicked, StringComparison.Ordinal) ? null : clicked;

    /// <summary>
    /// Keeps the provider's count text intact and marks selection with a glyph and font change,
    /// so the selected stage is never identified by colour alone.
    /// </summary>
    public static string DisplayText(string stageName, int count, bool selected) =>
        selected ? $"{stageName}: {count}  ✓" : $"{stageName}: {count}";
}
