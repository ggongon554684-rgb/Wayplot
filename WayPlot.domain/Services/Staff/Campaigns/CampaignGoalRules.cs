using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Contracts.Staff.Campaigns;

namespace WayPlot.domain.Services.Staff.Campaigns;

/// <summary>
/// What a campaign promises to move, and how it is measured. Pure: no clock, database or screen.
/// Every metric is one the dashboard already computes for a parcel, so a goal can never ask for a
/// number BI does not report and the result can always be explained with the same words.
/// </summary>
public static class CampaignGoalRules
{
    /// <summary>The metrics a goal may name, in the order the editor offers them.</summary>
    public static readonly IReadOnlyList<CampaignGoalMetric> Metrics =
    [
        CampaignGoalMetric.LeadsOnParcel,
        CampaignGoalMetric.OpenLeadsOnParcel,
        CampaignGoalMetric.ClosedDealsOnParcel,
        CampaignGoalMetric.CollectedOnParcel,
        CampaignGoalMetric.PipelineValueOnParcel
    ];

    /// <summary>The sentence the editor and the report use for a metric.</summary>
    public static string Text(CampaignGoalMetric metric) => metric switch
    {
        CampaignGoalMetric.LeadsOnParcel => "Leads on this parcel",
        CampaignGoalMetric.OpenLeadsOnParcel => "Open leads on this parcel",
        CampaignGoalMetric.ClosedDealsOnParcel => "Deals closed on this parcel",
        CampaignGoalMetric.CollectedOnParcel => "Collected on this parcel",
        CampaignGoalMetric.PipelineValueOnParcel => "Pipeline value on this parcel",
        _ => "A dashboard figure"
    };

    /// <summary>True when the metric is counted in money, so a target is shown with the peso sign.</summary>
    public static bool IsMoney(CampaignGoalMetric metric) =>
        metric is CampaignGoalMetric.CollectedOnParcel or CampaignGoalMetric.PipelineValueOnParcel;

    /// <summary>Why a goal cannot be stored, or null when it can.</summary>
    public static string? InvalidReason(CampaignGoal? goal)
    {
        if (goal is null)
            return null;
        if (!Metrics.Contains(goal.Metric))
            return "Choose one of the figures the dashboard reports.";
        if (goal.Target <= 0)
            return "The target must be more than zero.";
        if (goal.WindowDays is < 1 or > 365)
            return "The window must be between 1 and 365 days.";
        return null;
    }

    /// <summary>One line for the approval card and the campaign list.</summary>
    public static string Text(CampaignGoal? goal) =>
        goal is null
            ? "No goal set."
            : $"{Text(goal.Metric)}: target {Value(goal.Metric, goal.Target)} within {goal.WindowDays} "
              + $"day{(goal.WindowDays == 1 ? string.Empty : "s")} of sending.";

    /// <summary>A figure with its unit, as the dashboard would print it.</summary>
    public static string Value(CampaignGoalMetric metric, decimal value) =>
        IsMoney(metric)
            ? value.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-PH"))
            : value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// The metric for one parcel inside [fromUtc, toUtc]. The rules are the dashboard's own: a lead
    /// counts on its creation date, a closed deal on its confirmation date, a collection on the date
    /// the Tenant Admin confirmed the payment.
    /// </summary>
    public static decimal Measure(
        CampaignGoalMetric metric,
        Guid parcelId,
        IEnumerable<Lead> leads,
        IEnumerable<Deal> deals,
        DateTime fromUtc,
        DateTime toUtc)
    {
        ArgumentNullException.ThrowIfNull(leads);
        ArgumentNullException.ThrowIfNull(deals);

        var parcelLeads = leads.Where(lead => lead.ParcelId == parcelId).ToList();
        var parcelDeals = deals.Where(deal => deal.ParcelId == parcelId).ToList();
        bool InWindow(DateTime moment) => moment >= fromUtc && moment <= toUtc;

        return metric switch
        {
            CampaignGoalMetric.LeadsOnParcel =>
                parcelLeads.Count(lead => InWindow(lead.CreatedAtUtc)),
            CampaignGoalMetric.OpenLeadsOnParcel =>
                parcelLeads.Count(lead => InWindow(lead.CreatedAtUtc)
                    && lead.Stage is not (LeadStage.Closed or LeadStage.Lost)),
            CampaignGoalMetric.ClosedDealsOnParcel =>
                parcelDeals.Count(deal => deal.ConfirmedAtUtc is { } confirmed && InWindow(confirmed)),
            CampaignGoalMetric.CollectedOnParcel =>
                parcelDeals
                    .SelectMany(deal => deal.Payments)
                    .Where(payment => payment.Status == PaymentStatus.Confirmed
                        && InWindow(payment.PaidAtUtc))
                    .Sum(payment => payment.Amount),
            CampaignGoalMetric.PipelineValueOnParcel =>
                parcelDeals
                    .Where(deal => deal.IsActive && deal.Status == DealStatus.Current)
                    .Sum(deal => deal.Price),
            _ => 0m
        };
    }

    /// <summary>
    /// The audit sentence stored on the campaign: what the dashboard said, about what, and when. A
    /// person reading it later can tell the number apart from a figure they remember.
    /// </summary>
    public static string Snapshot(
        CampaignGoalMetric metric,
        string parcelLabel,
        decimal value,
        DateTime fromUtc,
        DateTime toUtc,
        DateTime atUtc) =>
        $"{Text(metric)} for {parcelLabel}: {Value(metric, value)} "
        + $"({fromUtc:yyyy-MM-dd} to {toUtc:yyyy-MM-dd}, read {atUtc:yyyy-MM-dd HH:mm} UTC).";
}
