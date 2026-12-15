using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;

namespace WayPlot.infrastructure.Data.Seed;

/// <summary>Checks the DB1 dataset without relying on the seeder's own success result.</summary>
public static class Db1SeedInvariants
{
    public static IReadOnlyList<string> Check(Db1TenantSnapshot data)
    {
        var failures = new List<string>();
        var db = data.DatabaseName;

        foreach (var stage in Db1SeedSpec.ActiveLeadStages)
        {
            if (!data.Leads.Any(l => l.Stage == stage))
                failures.Add($"{db}: no lead in active stage {stage}.");
        }

        if (!data.Leads.Any(l => l.Stage == LeadStage.Negotiation))
            failures.Add($"{db}: Negotiation has no lead.");

        var statuses = data.Deals.Select(d => d.Status).ToHashSet();
        foreach (var status in new[]
                 {
                     DealStatus.Current,
                     DealStatus.Overdue,
                     DealStatus.FullyPaid,
                     DealStatus.Cancelled,
                     DealStatus.Defaulted
                 })
        {
            if (!statuses.Contains(status))
                failures.Add($"{db}: no deal in status {status}.");
        }

        if (!data.Deals.Any(d => !d.IsConfirmed && d.IsActive))
            failures.Add($"{db}: no deal waiting for admin confirmation.");

        if (!data.Deals.Any(d => d.Status == DealStatus.Overdue && d.Payments.Count > 0))
            failures.Add($"{db}: the Overdue deal has no recorded payment.");

        if (!data.Deals.Any(d => d.IsConfirmed && d.Commissions.Count > 0 &&
                                 d.Commissions.All(p => p.Status == CommissionStatus.Pending)))
        {
            failures.Add($"{db}: no confirmed deal has all commissions Pending.");
        }

        var commissions = data.Deals.SelectMany(d => d.Commissions).ToList();
        if (!commissions.Any(p => p.Status == CommissionStatus.Approved))
            failures.Add($"{db}: no Approved commission.");
        if (!commissions.Any(p => p.Status == CommissionStatus.Paid))
            failures.Add($"{db}: no Paid commission.");
        if (!commissions.Any(p => p.Status == CommissionStatus.Cancelled))
            failures.Add($"{db}: no Cancelled commission.");

        var pendingOrApproved = commissions.Count(p =>
            p.Status is CommissionStatus.Pending or CommissionStatus.Approved);
        var pending = commissions.Count(p => p.Status == CommissionStatus.Pending);
        if (pendingOrApproved <= pending)
            failures.Add($"{db}: Approved commissions are not counted as pending.");

        if (data.Deals.Where(d => d.IsConfirmed).Any(d => d.Commissions.Count < 2))
            failures.Add($"{db}: a confirmed deal is missing its agent and company commissions.");

        if (data.Deals.Any(d => !d.IsConfirmed && d.Commissions.Count != 0))
            failures.Add($"{db}: an unconfirmed deal already has commissions.");

        if (!data.Staff.Any(p => p.Role == "Agent" && p.PayoutCount == 0))
            failures.Add($"{db}: neither agent is free of payouts.");
        if (data.ReferralBonuses < 1)
            failures.Add($"{db}: the referral bonus was not created.");
        if (data.Interactions < 1)
            failures.Add($"{db}: no interactions were logged.");

        foreach (var deal in data.Deals)
        {
            var net = decimal.Round(deal.Price - deal.Discount, 2);
            if (deal.Price <= 0m || deal.Discount < 0m || deal.Discount >= deal.Price)
                failures.Add($"{db}: deal {deal.Id} has an invalid price or discount.");
            if (deal.ReservationFee < 0m || deal.ReservationFee > net)
                failures.Add($"{db}: deal {deal.Id} reservation fee is outside the net price.");
            if (deal.DownPayment < deal.ReservationFee || deal.DownPayment > net)
                failures.Add($"{db}: deal {deal.Id} down payment is below the reservation fee or above the net price.");
            if (deal.InstallmentCount is < 1 or > 120)
                failures.Add($"{db}: deal {deal.Id} has no valid installment plan.");
            if (deal.DownPayment >= net)
                failures.Add($"{db}: deal {deal.Id} has nothing left for the installment plan.");

            var confirmedPayments = deal.Payments
                .Where(p => p.Status == PaymentStatus.Confirmed)
                .Sum(p => p.Amount);
            if (confirmedPayments > net)
                failures.Add($"{db}: deal {deal.Id} confirmed payments exceed the net price.");
            if (deal.Status == DealStatus.FullyPaid && confirmedPayments != net)
                failures.Add($"{db}: deal {deal.Id} is FullyPaid but payments do not match the balance.");

            var expectedParcelStatus = !deal.IsConfirmed
                ? ParcelStatus.Reserved
                : deal.Status is DealStatus.Cancelled or DealStatus.Defaulted
                    ? ParcelStatus.Available
                    : ParcelStatus.Sold;
            if (deal.ParcelStatus != expectedParcelStatus)
                failures.Add($"{db}: deal {deal.Id} parcel is {deal.ParcelStatus}, expected {expectedParcelStatus}.");

            if (!deal.IsConfirmed && !deal.IsActive)
                failures.Add($"{db}: the pending deal is not active.");
        }

        var expectedCounts = new Dictionary<string, int>
        {
            ["Owners"] = 3,
            ["Parcels"] = 12,
            ["Contacts"] = 30,
            ["Leads"] = 30,
            ["Deals"] = 6,
            ["ReferralBonuses"] = 1,
            ["Interactions"] = 12
        };

        foreach (var (table, expected) in expectedCounts)
        {
            if (!data.RowCounts.TryGetValue(table, out var actual) || actual != expected)
                failures.Add($"{db}: {table} row count is {actual}, expected {expected}.");
        }

        return failures;
    }
}
