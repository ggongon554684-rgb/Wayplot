using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts.Staff.DealsPayments;
public sealed record DealScheduleItem(
    int Sequence,
    string Description,
    DateTime DueAtLocal,
    decimal Amount,
    decimal PaidAmount,
    decimal RemainingAmount,
    bool IsOverdue);

public sealed record DealSummary(
    Guid Id,
    Guid LeadId,
    Guid ContactId,
    string ContactName,
    Guid ParcelId,
    string ParcelLabel,
    DealType? DealType,
    DealStatus Status,
    decimal Price,
    decimal Discount,
    decimal NetPrice,
    decimal ReservationFee,
    decimal DownPayment,
    bool IsInstallment,
    int InstallmentCount,
    decimal InstallmentAmount,
    decimal ConfirmedPaidTotal,
    decimal RemainingBalance,
    DateTime? NextDueAtLocal,
    decimal NextDueAmount,
    IReadOnlyList<DealScheduleItem> Schedule);

public sealed record DealSummaryDto(
    Guid DealId,
    Guid ContactId,
    Guid ParcelId,
    string ParcelLabel,
    DealType? DealType,
    DealStatus Status,
    decimal NetPrice,
    decimal ConfirmedPaid,
    decimal PendingPaymentsTotal,
    decimal Balance,
    decimal PercentPaid,
    DateTime? NextDueDate,
    decimal? NextDueAmount,
    decimal OverdueAmount,
    int DaysOverdue,
    int InstallmentsPaid,
    int InstallmentsTotal,
    decimal LatePenaltyPercentPerMonth,
    bool IsPendingConfirmation,
    string? AgentName,
    string? TerminationReason,
    DealMoneyOutcome? TerminationMoneyOutcome,
    decimal? RefundedAmount,
    DateTime? TerminatedAtUtc)
{
    /// <summary>Estimated late penalty on the overdue amount, prorated from the monthly percent.</summary>
    public decimal LatePenaltyAmount =>
        global::WayPlot.domain.Services.Staff.DealsPayments.LatePenaltyRules.Amount(OverdueAmount, LatePenaltyPercentPerMonth, DaysOverdue);
}

public sealed record DealPaymentDto(
    Guid Id,
    Guid DealId,
    DateTime PaidAtUtc,
    decimal Amount,
    PaymentMethod Method,
    string ReceiptNo,
    PaymentStatus Status,
    string? RecordedBy,
    string? ReviewNote);
