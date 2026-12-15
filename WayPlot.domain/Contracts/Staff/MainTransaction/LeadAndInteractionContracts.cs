using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.domain.Contracts.Staff.MainTransaction;
// ---- Leads ----
public sealed record AttachLeadRequest(Guid ContactId, Guid ParcelId, Guid? AssignedStaffId = null);

public sealed record MoveStageRequest(
    Guid LeadId,
    LeadStage ToStage,
    string? Note = null,
    string? LostReason = null,
    decimal? OfferAmount = null);

public sealed record LeadDto(
    Guid Id,
    Guid ContactId,
    string ContactName,
    string? ContactPhone,
    string? ContactEmail,
    LeadSource Source,
    bool ConsentSms,
    bool ConsentEmail,
    Guid ParcelId,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    bool CloseRequested,
    decimal? OfferAmount,
    string? LostReason,
    DateTime LastActivityAtUtc);

public sealed record LeadListItem(
    Guid Id,
    string ContactName,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    decimal? OfferAmount,
    DateTime LastActivityAtUtc);

public sealed record LeadFileDto(
    Guid Id,
    string ContactName,
    string? ContactPhone,
    string? ContactEmail,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    decimal? OfferAmount,
    IReadOnlyList<PipelineStageInfo> Stages,
    IReadOnlyList<LeadStageHistoryRow> History,
    IReadOnlyList<LeadInteractionRow> Interactions,
    // Tier B only: null in a workspace without business intelligence, so the file shows no score.
    LeadScoreBreakdown? Score = null);

public sealed record LeadStageHistoryRow(
    LeadStage? FromStage,
    LeadStage ToStage,
    DateTime ChangedAtUtc,
    string? Note,
    string? FromStageName,
    string ToStageName);

public sealed record LeadInteractionRow(
    InteractionType Type,
    InteractionChannel Channel,
    DateTime OccurredAtUtc,
    string Note,
    InteractionDirection Direction = InteractionDirection.Unknown,
    int? Rating = null,
    ComplaintStatus? ComplaintStatus = null,
    DateTime? ResolvedAtUtc = null);

public sealed record LogInteractionRequest(
    Guid LeadId,
    string Kind,
    InteractionChannel Channel,
    DateTime OccurredAtUtc,
    string Note,
    int? Rating,
    InteractionDirection Direction = InteractionDirection.Unknown);

public sealed record InteractionListItem(
    Guid Id,
    Guid LeadId,
    DateTime OccurredAtUtc,
    string ContactName,
    string ParcelLabel,
    InteractionType Type,
    InteractionChannel Channel,
    string Note,
    int? Rating,
    ComplaintStatus? ComplaintStatus,
    InteractionDirection Direction = InteractionDirection.Unknown);

public static class InteractionLogKinds
{
    public const string Call = "Call";
    public const string Text = "Text";
    public const string Viewing = "Viewing";
    public const string Note = "Note";
    public const string Email = "Email";
    public const string Complaint = "Complaint";
    public const string Feedback = "Feedback";

    public static IReadOnlyList<string> All { get; } =
        [Call, Text, Viewing, Email, Note];
}
