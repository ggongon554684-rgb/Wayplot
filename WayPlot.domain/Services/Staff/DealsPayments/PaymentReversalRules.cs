using System.Globalization;

namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Rules for returning a payment that an admin already confirmed. A confirmed payment can be
/// reversed (for example a bounced check or a chargeback), but never silently: the reason is
/// required, and landowner money already paid out must stay covered by confirmed payments.
/// </summary>
public static class PaymentReversalRules
{
    public const int MaximumReasonLength = 500;

    public static string? ValidateReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            return "Enter the reason for reversing this confirmed payment.";
        if (trimmed.Length > MaximumReasonLength)
            return $"The reason cannot be longer than {MaximumReasonLength} characters.";
        return null;
    }

    /// <summary>
    /// A commission or referral bonus already marked Paid cannot be un-paid by the app, so a
    /// reversal that would follow it is refused until the paid payout is handled by a person.
    /// </summary>
    public static string? ValidateNoPaidPayouts(int paidCommissions, int paidReferralBonuses)
    {
        if (paidCommissions <= 0 && paidReferralBonuses <= 0)
            return null;
        var what = (paidCommissions > 0, paidReferralBonuses > 0) switch
        {
            (true, true) => "a commission and a referral bonus for this deal are",
            (true, false) => "a commission for this deal is",
            _ => "a referral bonus for this deal is"
        };
        return "The payment cannot be reversed: " + what +
               " already marked Paid. Handle the paid payout first.";
    }

    public static string? ValidatePayoutCoverage(decimal confirmedAfterReversal, decimal totalLandownerPayouts)
    {
        if (totalLandownerPayouts <= confirmedAfterReversal)
            return null;
        return "The payment cannot be reversed: landowner payouts already recorded (" +
               Peso(totalLandownerPayouts) + ") would exceed the confirmed payments left (" +
               Peso(confirmedAfterReversal) + ").";
    }

    private static string Peso(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.GetCultureInfo("en-PH"));
}
