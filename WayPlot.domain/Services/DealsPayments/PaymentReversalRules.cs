using System.Globalization;

namespace WayPlot.domain.Services.DealsPayments;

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
