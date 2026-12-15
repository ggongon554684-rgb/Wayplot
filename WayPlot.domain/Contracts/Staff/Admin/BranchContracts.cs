using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Staff.Admin;

public sealed record BranchSummaryItem(
    Guid Id,
    string Name,
    string? ManagerName,
    int ActiveAgentCount,
    int ParcelCount,
    int OpenLeadCount,
    decimal? CompanyPercent,
    decimal? BranchPercent,
    decimal? AgentPercent,
    int BranchVersion,
    int? SplitVersion);

public sealed record BranchAgentItem(
    Guid Id,
    string FullName,
    string Username,
    string Role,
    bool IsActive,
    int OpenLeadCount,
    int ParcelCount);

public sealed record BranchParcelItem(
    Guid Id,
    string Label,
    ParcelStatus Status,
    string? AssignedAgentName,
    decimal Price);

public sealed record BranchDetailDto(
    BranchSummaryItem Summary,
    IReadOnlyList<BranchAgentItem> Agents,
    IReadOnlyList<BranchParcelItem> Parcels);

public sealed record CreateBranchRequest(string Name);

public sealed record RenameBranchRequest(string Name, int ExpectedVersion);

public sealed record DeactivateBranchRequest(int ExpectedVersion);

public sealed record SaveBranchSplitRequest(
    decimal CompanyPercent,
    decimal BranchPercent,
    decimal AgentPercent,
    int? ExpectedVersion);

public sealed record TransferParcelBranchRequest(
    Guid ParcelId,
    Guid TargetBranchId,
    Guid? TargetAgentStaffId = null);
