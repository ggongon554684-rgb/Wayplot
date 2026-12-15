namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Converts a deal's monthly late-penalty percent into a peso amount for the overdue balance.
/// The percent is per month, so the amount is prorated by the days overdue over a 30-day month.
/// It is an estimate for the screen and the statement; nothing is posted to the ledger.
/// </summary>
public static class LatePenaltyRules
{
    public static decimal Amount(decimal overdueAmount, decimal percentPerMonth, int daysOverdue)
    {
        if (overdueAmount <= 0m || percentPerMonth <= 0m || daysOverdue <= 0)
            return 0m;
        var raw = overdueAmount * percentPerMonth / 100m * daysOverdue / 30m;
        return decimal.Round(raw, 2, MidpointRounding.AwayFromZero);
    }
}
