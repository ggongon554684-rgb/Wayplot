using WayPlot.domain.Common;
using WayPlot.domain.Entities;

namespace WayPlot.domain.Services.Staff.DealsPayments;

public static class LandownerPayoutRules
{
    public const decimal MaximumAmount = 9999999999999999.99m;

    public static string? ValidateAmount(decimal amount)
    {
        if (amount <= 0 || amount > MaximumAmount)
            return "The payout amount must be greater than zero and within the supported amount range.";
        if (decimal.Round(amount, 2) != amount)
            return "The payout amount can have at most two decimal places.";
        return null;
    }

    public static string NormalizeReference(string? reference) => reference?.Trim() ?? string.Empty;

    public static string? ValidateReference(string reference)
    {
        if (reference.Length == 0)
            return "Enter a payout reference.";
        if (reference.Length > 100)
            return "The payout reference cannot be longer than 100 characters.";
        return null;
    }

    public static string? EligibilityFailure(DealStatus status, DateTime? confirmedAtUtc)
    {
        if (confirmedAtUtc is null)
            return "The deal must be confirmed before a landowner payout can be recorded.";
        return status is DealStatus.Current or DealStatus.Overdue or DealStatus.FullyPaid
            ? null
            : "Landowner payouts are allowed only for confirmed Current, Overdue, or FullyPaid deals.";
    }

    public static decimal ConfirmedPaymentsReceived(IEnumerable<Payment> payments) =>
        payments.Where(payment => payment.Status == PaymentStatus.Confirmed).Sum(payment => payment.Amount);

    public static decimal TotalPaidOut(IEnumerable<LandownerPayout> payouts) =>
        payouts.Sum(payout => payout.Amount);

    public static decimal RemainingPayable(decimal confirmedPaidReceived, decimal totalPaidOut) =>
        confirmedPaidReceived - totalPaidOut;

    public static string? ValidateAgainstRemaining(decimal amount, decimal remainingPayable) =>
        amount > remainingPayable
            ? "The payout exceeds the amount available from confirmed payments."
            : null;

    public static bool IsDuplicate(
        IEnumerable<LandownerPayout> payouts,
        string normalizedReference,
        decimal amount) =>
        payouts.Any(payout =>
            payout.Amount == amount
            && string.Equals(payout.Reference.Trim(), normalizedReference, StringComparison.OrdinalIgnoreCase));

    public static DateTime ToUtc(DateTime localDate) =>
        DateTime.SpecifyKind(localDate.Date, DateTimeKind.Local).ToUniversalTime();

    public static string? ValidateDate(DateTime paidAtUtc, DateTime utcNow) =>
        paidAtUtc > utcNow ? "The payout date cannot be in the future." : null;

    public static DateTime ToLocalTime(DateTime utcDateTime) =>
        DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc).ToLocalTime();
}
