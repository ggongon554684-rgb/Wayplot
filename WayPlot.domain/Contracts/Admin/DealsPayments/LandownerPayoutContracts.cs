namespace WayPlot.domain.Contracts.Admin.DealsPayments;

public sealed record RecordLandownerPayoutRequest(
    Guid DealId,
    decimal Amount,
    DateTime PaidDate,
    string? Reference);

public sealed record LandownerPayoutListItem(
    Guid Id,
    string OwnerName,
    decimal Amount,
    DateTime PaidAtLocal,
    string Reference,
    string? RecordedByName);

public sealed record LandownerPayoutsSummary(
    Guid DealId,
    string OwnerName,
    IReadOnlyList<LandownerPayoutListItem> Payouts,
    decimal ConfirmedPaidReceived,
    decimal TotalPaidOut,
    decimal RemainingPayable,
    bool CanRecord,
    string? RecordDisabledReason);
