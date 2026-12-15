using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Contracts.Staff.DealsPayments;

public sealed record DealCandidateItem(
    Guid LeadId,
    string ContactName,
    string ParcelLabel,
    string ClosingStageName,
    decimal? OfferAmount,
    decimal ParcelPrice,
    decimal ReservationFee);

public sealed record CreateDealRequest(
    Guid LeadId,
    decimal? Price,
    decimal Discount = 0,
    decimal? ReservationFee = null,
    decimal DownPayment = 0,
    bool IsInstallment = false,
    int InstallmentCount = 0,
    int DueDay = 1,
    decimal LatePenaltyPercentPerMonth = 0m);

public sealed record DealListItem(
    Guid Id,
    Guid LeadId,
    string ContactName,
    string ParcelLabel,
    LeadStage LeadStage,
    bool CloseRequested,
    decimal Price,
    decimal Discount,
    decimal DownPayment,
    decimal ReservationFee,
    decimal ReservationFeeDue,
    decimal RemainingBalance,
    DealStatus Status,
    bool IsConfirmed,
    bool IsActive,
    DateTime CreatedAtUtc,
    ParcelStatus ParcelStatus,
    bool HasPaymentActivity,
    bool HasAwaitingPayment,
    Guid? BranchId = null);

public sealed record DealTerminationSummary(
    decimal ConfirmedPaymentsTotal,
    int UnpaidPayoutCount,
    int PaidPayoutCount,
    decimal LandownerPayoutsPaid = 0m);

public sealed record RecordPaymentRequest(
    Guid DealId,
    decimal Amount,
    DateTime PaidAtUtc,
    PaymentMethod Method,
    string ReceiptNo);

public sealed record PaymentListItem(
    Guid Id,
    Guid DealId,
    DateTime PaidAtUtc,
    decimal Amount,
    PaymentMethod Method,
    string ReceiptNo,
    PaymentStatus Status,
    string? ReviewNote);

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

public sealed record ReviewPaymentListItem(
    PaymentListItem Payment,
    string ContactName,
    string ParcelLabel);

public sealed record AdminReviewQueue(
    IReadOnlyList<DealListItem> ClosedRequests,
    IReadOnlyList<ReviewPaymentListItem> PaymentsAwaitingConfirmation);
