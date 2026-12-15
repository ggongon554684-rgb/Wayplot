using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Staff.DealsPayments;

/// <summary>Request bodies shared by the Phase 2b API controllers and desktop API clients.</summary>
public sealed record ConfirmClosedDealRequest(
    ParcelStatus ClosingStatus);

public sealed record TerminateDealApiRequest(
    string Reason,
    DealMoneyOutcome? MoneyOutcome,
    decimal? RefundedAmount);

public sealed record ReturnPaymentApiRequest(
    string? ReviewNote);

public sealed record ReturnDealRequestApiRequest(
    string? ReviewNote = null);
