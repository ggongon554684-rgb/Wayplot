namespace WayPlot.domain.Contracts.Staff.Admin;

/// <summary>Request bodies shared by the Phase 2c API controllers and desktop API clients.</summary>
public sealed record StaffVersionRequest(
    int ExpectedVersion);

public sealed record ChangeStaffBranchRequest(
    Guid BranchId,
    int ExpectedVersion);
