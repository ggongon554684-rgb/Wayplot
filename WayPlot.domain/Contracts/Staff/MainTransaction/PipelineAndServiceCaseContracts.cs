using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Contracts.Staff.MainTransaction;
public sealed record ContactLeadCardDto(
    Guid LeadId,
    Guid ParcelId,
    string ParcelLabel,
    LeadStage Stage,
    string StageName,
    string AgentName,
    DateTime LastActivityAtUtc,
    // Tier B only: null when the workspace has no business intelligence, so no pill is drawn.
    LeadTemperature? Temperature = null);

public sealed record RecordServiceCaseRequest(
    ServiceCaseKind Kind,
    Guid? ContactId,
    Guid? OwnerId,
    Guid? LeadId,
    Guid? ParcelId,
    Guid? DealId,
    InteractionChannel Channel,
    DateTime OccurredAtUtc,
    string Summary,
    string? Details,
    int? Rating,
    Guid? SubjectStaffId);

public sealed record ServiceCaseListItem(
    Guid Id,
    ServiceCaseKind Kind,
    ServiceCaseStatus Status,
    Guid? ContactId,
    string? ContactName,
    Guid? OwnerId,
    string? OwnerName,
    Guid? LeadId,
    Guid? ParcelId,
    string? ParcelLabel,
    Guid? DealId,
    InteractionChannel Channel,
    DateTime OccurredAtUtc,
    int AgeInDays,
    string Summary,
    string? Details,
    int? Rating,
    Guid RecordedByStaffId,
    Guid? AssignedToStaffId,
    Guid? SubjectStaffId,
    string? ResolutionNote,
    DateTime? ResolvedAtUtc,
    Guid? ResolvedByStaffId,
    int Version,
    bool CanArchive = false,
    DateTime? ArchivedAtUtc = null,
    string? ArchiveReason = null,
    string? ArchivedByStaffName = null);

public sealed record PipelineLeadCard(
    Guid Id,
    string ContactName,
    string ParcelLabel,
    LeadStage Stage,
    decimal? OfferAmount,
    DateTime LastActivityAtUtc,
    Guid? AssignedStaffId);

public sealed record PipelineStageColumn(
    LeadStage Stage,
    int Count,
    IReadOnlyList<PipelineLeadCard> Leads);

public sealed record PipelineBoard(IReadOnlyList<PipelineStageColumn> Stages);

public sealed record PipelineStageInfo(string Key, string Name, int SortOrder, bool IsSystem);

public interface IPipelineStageProvider
{
    Task EnsureLoadedAsync();
    IReadOnlyList<PipelineStageInfo> GetStages();
    IReadOnlyList<PipelineStageSetting> GetConfiguration();
    string GetDisplayName(LeadStage stage);
    LeadStage ClosingStage { get; }
    Task<IReadOnlyList<PipelineStageAdminInfo>> GetAllForAdminAsync();
    void Invalidate();
    void ClearCache();
}

public sealed class DefaultPipelineStageProvider : IPipelineStageProvider
{
    private readonly IReadOnlyList<PipelineStageSetting> _configuration = PipelineStageDefinition.Defaults;

    public Task EnsureLoadedAsync() => Task.CompletedTask;

    public IReadOnlyList<PipelineStageInfo> GetStages()
        => PipelineStageDefinition.GetStages(_configuration);

    public IReadOnlyList<PipelineStageSetting> GetConfiguration() => _configuration;

    public string GetDisplayName(LeadStage stage) =>
        PipelineStageDefinition.GetDisplayName(stage, _configuration);

    public LeadStage ClosingStage => PipelineStageDefinition.ClosingStage(_configuration);

    public Task<IReadOnlyList<PipelineStageAdminInfo>> GetAllForAdminAsync() =>
        Task.FromResult(PipelineStageDefinition.GetAllForAdmin(_configuration, new Dictionary<LeadStage, int>()));

    public void Invalidate() { }
    public void ClearCache() { }
}

public sealed record PipelineFilter(
    Guid? ParcelId = null,
    Guid? AssignedStaffId = null,
    string? SearchText = null,
    bool IncludeAllClosedAndLost = false,
    // Tier B only: null means every band. A workspace without business intelligence has no bands to pick.
    LeadTemperature? Temperature = null,
    // Within each column, Hot before Warm before Cold. Stable for cards with the same band.
    bool HotFirst = false,
    // Tier C Tenant Admin only: null means all branches.
    Guid? BranchId = null);

public sealed record PipelineColumnDto(
    string StageKey,
    string StageName,
    int TotalCount,
    IReadOnlyList<LeadCardDto> Cards);

public sealed record PipelineBoardDto(IReadOnlyList<PipelineColumnDto> Columns);

public sealed record LeadCardDto(
    Guid LeadId,
    Guid ContactId,
    string ContactName,
    Guid ParcelId,
    string ParcelLabel,
    string? AgentName,
    LeadStage Stage,
    string StageName,
    int DaysInStage,
    DateTime LastActivityAt,
    bool HasPendingClosedRequest,
    DealStatus? DealStatus,
    DateTime? AppointmentAtUtc = null,
    bool CanText = false,
    bool CanEmail = false,
    // Tier B only: null when the workspace has no business intelligence, so the card shows no pill.
    LeadTemperature? Temperature = null,
    // Tier C only: null when Branching is off.
    Guid? BranchId = null,
    string? BranchName = null);

public sealed record LeadMoveOption(
    LeadStage ToStage,
    bool IsAllowed,
    string? BlockedReason,
    bool RequiresNote,
    bool RequiresLostReason);

public sealed record LeadMoveOptionDto(
    LeadStage TargetStage,
    bool Allowed,
    string? Reason,
    bool RequiresNote,
    bool OpensClosedRequest);

public enum TimelineItemKind
{
    StageChanged,
    Interaction,
    DealRequestCreated,
    DealRequestReturned,
    DealConfirmed,
    DealTerminated
}

public sealed record LeadTimelineItem(
    DateTime OccurredAtLocal,
    TimelineItemKind Kind,
    string Title,
    string? Detail,
    string? ByStaffName,
    DealType? DealType = null);

public enum DealTimelineKind { StageChange, Reassignment, Interaction, DealEvent }

public sealed record TimelineItemDto(
    DateTime When,
    DealTimelineKind Kind,
    string Title,
    string? Detail,
    string? ByStaffName,
    int? Rating = null,
    ComplaintStatus? ComplaintStatus = null);

public sealed record ReassignLeadRequest(Guid LeadId, Guid AssignedStaffId);
