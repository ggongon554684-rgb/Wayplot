namespace WayPlot.domain.Contracts.Staff.MainTransaction;

/// <summary>Request bodies shared by the Phase 2a API controllers and desktop API clients.</summary>
public sealed record AddLeadForContactRequest(
    Guid ContactId,
    Guid ParcelId,
    string? Note = null,
    Guid? AssignToStaffId = null);

public sealed record SwitchLotRequest(
    Guid NewParcelId,
    string? Reason = null);

public sealed record SetAppointmentRequest(
    DateTime? LocalDateTime);

public sealed record ReassignLeadNoteRequest(
    Guid ToStaffId,
    string? Note = null);

public sealed record ReassignContactApiRequest(
    Guid ContactId,
    Guid ToStaffId,
    bool IncludeOpenLeads);

public sealed record AssignServiceCaseRequest(
    Guid StaffId);

public sealed record ResolveServiceCaseRequest(
    string? Note);

public sealed record ArchiveServiceCaseRequest(
    string Reason);

public sealed record ConvertInquiryToLeadRequest(
    Guid ParcelId,
    string? Note = null);
