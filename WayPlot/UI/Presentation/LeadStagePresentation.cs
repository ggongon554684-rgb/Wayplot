using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;

namespace WayPlot.UI.Presentation;

/// <summary>The S6 state of a lead's Move stage action plus the stage choices the dialog may offer.</summary>
public sealed record LeadMoveActionState(
    bool Visible,
    bool Enabled,
    string? Reason,
    IReadOnlyList<PipelineStageInfo> Choices);

/// <summary>
/// FIX2 L4: one rule for the Move stage entry points. Choices come from IPipelineStageProvider
/// (through the lead file's Stages or the presenter), never from LeadStage.ToString(). Closed is
/// excluded because it stays reachable only through Request Closed and admin confirmation.
/// </summary>
public static class LeadStagePresentation
{
    public const string NoMoveReason = "Stage options are unavailable for this lead.";

    public static IReadOnlyList<PipelineStageInfo> MoveStageChoices(
        IReadOnlyList<PipelineStageInfo> stages,
        IReadOnlyList<LeadMoveOptionDto>? moves)
    {
        if (moves is null) return Array.Empty<PipelineStageInfo>();

        var targets = moves
            .Where(move => !move.OpensClosedRequest)
            .Select(move => move.TargetStage)
            .ToHashSet();

        return stages
            .Where(stage => Enum.TryParse<LeadStage>(stage.Key, out var target) && targets.Contains(target))
            .OrderBy(stage => stage.SortOrder)
            .ToList();
    }

    /// <summary>
    /// Role denial hides the action. A read-only workspace or a workflow denial keeps it visible
    /// and muted with the reason already supplied by the allowed-moves service.
    /// </summary>
    public static LeadMoveActionState MoveStageAction(
        bool roleAllowed,
        bool readOnly,
        IReadOnlyList<PipelineStageInfo> stages,
        IReadOnlyList<LeadMoveOptionDto>? moves)
    {
        var choices = MoveStageChoices(stages, moves);
        var relevant = moves?.Where(move => !move.OpensClosedRequest).ToList() ?? [];
        var allowed = relevant.Count > 0 && relevant.Any(move => move.Allowed);
        var reason = allowed || relevant.Count == 0
            ? NoMoveReason
            : relevant.FirstOrDefault(move => !move.Allowed)?.Reason ?? NoMoveReason;

        var view = DealActionPresentation.Apply(
            roleAllowed, allowed, reason, readOnly, true, ButtonKind.Secondary);
        return new LeadMoveActionState(view.Visible, view.Enabled, view.Reason, choices);
    }
}
