namespace WayPlot.domain.Contracts.Staff.Admin;
public sealed record ReassignAllRequest(Guid FromStaffId, Guid ToStaffId);

public sealed record ReassignmentSummary(
    int ContactsReassigned,
    int LeadsReassigned,
    int ParcelsReassigned);

public sealed record StaffListItem(
    Guid Id,
    string Username,
    string DisplayName,
    string Role,
    Guid? BranchId,
    bool IsActive,
    int OpenLeadCount,
    int ParcelCount,
    int AvailableParcelCount = 0,
    int Version = 1)
{
    public override string ToString() => DisplayName;
}

public sealed record BranchListItem(Guid Id, string Name)
{
    public override string ToString() => Name;
}
