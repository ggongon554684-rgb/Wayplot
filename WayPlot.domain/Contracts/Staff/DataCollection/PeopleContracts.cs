using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Staff.DataCollection;
public sealed record PersonListItem(
    Guid Id,
    PersonKind Kind,
    string FullName,
    string? Phone,
    string? Email,
    int ParcelCount,
    Guid? ContactId,
    Guid? OwnerId);

public sealed record PeopleFilter(
    IReadOnlySet<PersonKind> Kinds,
    string? SearchText = null,
    Guid? AssignedStaffId = null,
    int Limit = 200);

public sealed record PeopleListItemDto(
    PersonKind Kind,
    Guid Id,
    string Name,
    string? Phone,
    string? Email,
    string? AssignedAgentName,
    int OpenLeadCount,
    int DealCount,
    decimal? BalanceTotal,
    int ParcelCount,
    Guid? OwnerId = null,
    bool HasOverdueDeal = false,
    Guid? ContactId = null);

public sealed record OwnerPeopleRecord(
    Guid Id,
    string Name,
    string Phone,
    string? Email,
    int ParcelCount);

public sealed record ReassignContactRequest(Guid ContactId, Guid AssignedStaffId);
