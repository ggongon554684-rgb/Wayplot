using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>The complete record set the calculator aggregates. Loaded without a display cap.</summary>
public sealed record BiRecords(
    IReadOnlyList<Deal> Deals,
    IReadOnlyList<Lead> Leads,
    IReadOnlyList<Commission> Commissions,
    IReadOnlyList<ReferralBonus> ReferralBonuses,
    IReadOnlyList<global::WayPlot.domain.Entities.Staff> Staff)
{
    public IReadOnlyList<BiServiceCase> ServiceCases { get; init; } = [];
    /// <summary>Deleted campaigns, with the reason each was deleted with.</summary>
    public IReadOnlyList<Campaign> DeletedCampaigns { get; init; } = [];
    /// <summary>Campaigns that carry a goal, so the dashboard can show what each one achieved.</summary>
    public IReadOnlyList<Campaign> Campaigns { get; init; } = [];
    /// <summary>Branches in the caller's scope (all branches for Tenant Admin in Tier C).</summary>
    public IReadOnlyList<Branch> Branches { get; init; } = [];
}

public sealed record BiServiceCase(ServiceCase Case, IReadOnlySet<Guid> AssignedStaffIds);

/// <summary>One campaign's goal measured on the dashboard, so the result is never stored twice.</summary>
public sealed record BiCampaignResult(
    string Name,
    CampaignGoalMetric Metric,
    decimal Baseline,
    decimal Actual,
    decimal Target,
    bool Met,
    bool IsMoney);

/// <summary>One pipeline stage as the tenant configured it. Names and order come from IPipelineStageProvider.</summary>
public sealed record BiStage(LeadStage Stage, string Name, int Order);

/// <summary>Everything the calculator needs: records plus the configured pipeline order.</summary>
public sealed record BiSource(
    IReadOnlyList<Deal> Deals,
    IReadOnlyList<Lead> Leads,
    IReadOnlyList<Commission> Commissions,
    IReadOnlyList<ReferralBonus> ReferralBonuses,
    IReadOnlyList<global::WayPlot.domain.Entities.Staff> Staff,
    IReadOnlyList<BiStage> Stages)
{
    public IReadOnlyList<BiServiceCase> ServiceCases { get; init; } = [];
    public IReadOnlyList<Campaign> DeletedCampaigns { get; init; } = [];
    /// <summary>Campaigns that carry a goal, so the dashboard can show what each one achieved.</summary>
    public IReadOnlyList<Campaign> Campaigns { get; init; } = [];
    public IReadOnlyList<Branch> Branches { get; init; } = [];
    public bool ShowBranchRollup { get; init; }
    public bool PersonalScope { get; init; }
    public bool RedactCaseDetails { get; init; }
}

/// <summary>
/// Turns tenant records into the dashboard model. Pure and deterministic: no clock, database or
/// screen is touched, so every KPI and chart can be tested directly.
/// </summary>
public static class BiCalculator
{
    private static readonly CultureInfo Peso = CultureInfo.GetCultureInfo("en-PH");
    /// <summary>Ignored as a range start: an unaudited default date would stretch the axis to year 1.</summary>
    private static readonly DateTime EarliestReliableDate = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DealStatus[] DealStatusOrder =
    [
        DealStatus.Current, DealStatus.Overdue, DealStatus.FullyPaid, DealStatus.Cancelled, DealStatus.Defaulted
    ];
    private static readonly LeadSource[] LeadSourceOrder = Enum.GetValues<LeadSource>();
    private static readonly CampaignDeletionReason[] DeletionReasons = Enum.GetValues<CampaignDeletionReason>();
    private static readonly PaymentMethod[] MethodOrder =
    [
        PaymentMethod.Cash, PaymentMethod.BankTransfer, PaymentMethod.GCash
    ];

    public static BiSnapshot Build(BiSource source, BiFilter filter, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);

        var now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        // A custom window uses its own dates; every other period is measured back from now.
        var start = filter.Period == BiPeriod.Custom ? filter.FromUtc : Start(filter.Period, now);
        var end = filter.Period == BiPeriod.Custom ? filter.ToUtc ?? now : now;
        var agentId = filter.AgentStaffId;
        var branchId = filter.BranchId;

        var deals = source.Deals
            .Where(deal => branchId is null || deal.BranchId == branchId)
            .Where(deal => agentId is null || deal.AgentStaffId == agentId)
            .ToList();
        var leads = source.Leads
            .Where(lead => branchId is null || lead.BranchId == branchId)
            .Where(lead => agentId is null || lead.AssignedStaffId == agentId)
            .ToList();
        var staff = source.Staff
            .Where(member => member.IsActive)
            .Where(member => branchId is null || member.BranchId == branchId)
            .OrderBy(member => member.FullName)
            .ToList();
        var staffNames = source.Staff.ToDictionary(member => member.Id, member => member.FullName);
        var staffRoles = source.Staff.ToDictionary(member => member.Id, member => member.Role);
        var commissions = source.Commissions
            .Where(commission => branchId is null || commission.Deal is null || commission.Deal.BranchId == branchId)
            .Where(commission => agentId is null || commission.Deal is null || commission.Deal.AgentStaffId == agentId)
            .ToList();
        var bonuses = source.ReferralBonuses
            .Where(bonus => branchId is null || bonus.Deal is null || bonus.Deal.BranchId == branchId)
            .Where(bonus => agentId is null || bonus.Deal is null || bonus.Deal.AgentStaffId == agentId)
            .ToList();
        // Deleted campaigns keep the reason a person gave, so the dashboard can report why a campaign
        // stopped instead of silently losing the row.
        var deletedCampaigns = source.DeletedCampaigns
            .Where(campaign => campaign.DeletionReason is not null)
            .Where(campaign => branchId is null || campaign.BranchId == branchId)
            .Where(campaign => agentId is null || campaign.CreatedByStaffId == agentId)
            .OrderByDescending(campaign => campaign.DeletedAtUtc)
            .ThenBy(campaign => campaign.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        // Campaign results: each campaign with a goal, measured on its parcel in the days after it was
        // sent. The same rule CampaignService.GetResultAsync uses, so the two never disagree.
        var campaignResults = source.Campaigns
            .Where(campaign => campaign.GoalMetric is { } && campaign.GoalTarget is { }
                && campaign.GoalWindowDays is { } && campaign.ParcelId is { }
                && campaign.MarkedSentAtUtc is { })
            .Where(campaign => branchId is null || campaign.BranchId == branchId)
            .Where(campaign => agentId is null || campaign.CreatedByStaffId == agentId)
            .OrderByDescending(campaign => campaign.MarkedSentAtUtc)
            .Select(campaign =>
            {
                var metric = campaign.GoalMetric!.Value;
                var sentAt = campaign.MarkedSentAtUtc!.Value;
                var parcelId = campaign.ParcelId!.Value;
                var actual = CampaignGoalRules.Measure(
                    metric, parcelId, source.Leads, source.Deals, sentAt,
                    sentAt.AddDays(campaign.GoalWindowDays!.Value));
                var baseline = campaign.BaselineMeasure
                    ?? CampaignGoalRules.Measure(
                        metric, parcelId, source.Leads, source.Deals, sentAt.AddDays(-90), sentAt);
                return new BiCampaignResult(
                    campaign.Name, metric, baseline, actual, campaign.GoalTarget!.Value,
                    actual >= campaign.GoalTarget!.Value, CampaignGoalRules.IsMoney(metric));
            })
            .ToList();

        var serviceCases = source.ServiceCases
            .Where(item => branchId is null || item.Case.BranchId == branchId)
            .Where(item => agentId is null || item.AssignedStaffIds.Contains(agentId.Value))
            .Select(item => item.Case)
            .Where(serviceCase => InPeriod(serviceCase.OccurredAtUtc))
            .OrderByDescending(serviceCase => serviceCase.OccurredAtUtc)
            .ToList();

        bool InPeriod(DateTime value) =>
            (start is null || value >= start.Value) && value < end && value <= now;
        bool InBucket(DateTime value, DateTime bucketStart, DateTime bucketEnd) =>
            value >= bucketStart && value < bucketEnd;

        var payments = deals
            .SelectMany(deal => deal.Payments.Select(payment => (Deal: deal, Payment: payment)))
            .Where(item => item.Payment.Status == PaymentStatus.Confirmed)
            .ToList();
        var periodPayments = payments.Where(item => InPeriod(item.Payment.PaidAtUtc)).ToList();

        var activeDeals = deals.Where(deal => deal.IsActive
            && deal.Status is DealStatus.Current or DealStatus.Overdue).ToList();
        var closedDeals = deals
            .Where(deal => deal.ConfirmedAtUtc is { } confirmed && InPeriod(confirmed)
                && deal.Status != DealStatus.Cancelled)
            .OrderByDescending(deal => deal.ConfirmedAtUtc)
            .ToList();
        var periodLeads = leads.Where(lead => InPeriod(lead.CreatedAtUtc)).ToList();

        // "Pending payout" is the definition the Commissions screen and the Review queue already use:
        // Pending and Approved rows are both unpaid, so both count until the row is marked Paid.
        var pendingCommissions = commissions
            .Where(commission => commission.Status is CommissionStatus.Pending or CommissionStatus.Approved)
            .ToList();
        var pendingBonuses = bonuses
            .Where(bonus => bonus.Status is CommissionStatus.Pending or CommissionStatus.Approved)
            .ToList();
        var pendingTotal = pendingCommissions.Sum(commission => commission.Amount)
            + pendingBonuses.Sum(bonus => bonus.Amount);

        var openLeads = leads.Where(lead => IsOpen(lead.Stage)).ToList();
        var conversion = periodLeads.Count == 0
            ? "—"
            : $"{Math.Min(100m, closedDeals.Count * 100m / periodLeads.Count):0.#}%";

        // Stage order and names are the tenant's own pipeline, never a loop over LeadStage.
        var stageNames = source.Stages.ToDictionary(stage => stage.Stage, stage => stage.Name);
        var funnelStages = source.Stages
            .Where(stage => stage.Stage != LeadStage.Lost)
            .OrderBy(stage => stage.Order)
            .ToList();
        string StageName(LeadStage stage) => stageNames.GetValueOrDefault(stage, "Unknown stage");

        // All time must start at the oldest record, otherwise the trend silently drops history.
        var earliest = new DateTime?[]
            {
                deals.Count == 0 ? null : deals.Min(deal => deal.CreatedAtUtc),
                leads.Count == 0 ? null : leads.Min(lead => lead.CreatedAtUtc),
                payments.Count == 0 ? null : payments.Min(item => item.Payment.PaidAtUtc),
                commissions.Count == 0 ? null : commissions.Min(commission => commission.CreatedAtUtc),
                commissions.Count == 0 ? null : commissions.Min(commission => commission.PaidAtUtc),
                bonuses.Count == 0 ? null : bonuses.Min(bonus => bonus.CreatedAtUtc),
                bonuses.Count == 0 ? null : bonuses.Min(bonus => bonus.PaidAtUtc),
                serviceCases.Count == 0 ? null : serviceCases.Min(serviceCase => serviceCase.OccurredAtUtc)
            }
            .Where(value => value is { } date && date > EarliestReliableDate)
            .Select(value => value!.Value)
            .DefaultIfEmpty(now)
            .Min();
        var buckets = Buckets(filter, now, earliest);

        var kpis = new List<BiKpi>
        {
            new("pipeline", "Pipeline value", Money(activeDeals.Sum(deal => deal.Price)),
                $"{activeDeals.Count} active deals",
                "Total price of deals that are still holding a parcel. Open deals only, so it never counts cancelled or terminated records."),
            new("collections", "Collected", Money(periodPayments.Sum(item => item.Payment.Amount)),
                $"{periodPayments.Count} confirmed payments",
                "Payments the Tenant Admin confirmed inside the selected period. Awaiting-review and returned payments are excluded."),
            new("closed", "Closed value", Money(closedDeals.Sum(deal => deal.Price)),
                $"{closedDeals.Count} deals closed",
                "Price of deals confirmed inside the selected period. Cancelled deals are excluded even when they were once confirmed; a deal that later defaulted still counts, because it was confirmed and paid commission."),
            new("pending-commissions", "Pending commissions", Money(pendingTotal),
                $"{pendingCommissions.Count + pendingBonuses.Count} payouts pending",
                "Commission and referral-bonus rows that are Pending or Approved and not yet paid: the same unpaid figure the Commissions screen shows. This is a snapshot, not a period total."),
            new("conversion", "Lead conversion", conversion,
                $"{closedDeals.Count} of {periodLeads.Count} leads",
                "Closed deals divided by leads captured in the selected period. Use it with the funnel to see where leads stop moving."),
            new("open-leads", "Open leads", openLeads.Count.ToString("N0", Peso),
                $"of {leads.Count} leads",
                "Leads that are not Closed or Lost. Every open lead is still being worked by its assigned agent.")
        };

        var sourceCounts = SourceCounts(leads);
        var agentTotals = AgentTotals(closedDeals, staffNames);
        var methodSeries = MethodSeries(buckets, periodPayments, InBucket);
        var agentIndex = agentTotals
            .Select((item, index) => (item.Id, Index: index))
            .ToDictionary(item => item.Id, item => item.Index);

        var charts = new List<BiChart>
        {
            new("trend", "Collections and commissions",
                $"{PeriodText(filter)} · confirmed collections vs commissions paid",
                BiChartKind.Line,
                buckets.Select(bucket => bucket.Label).ToList(),
                [
                    new BiSeries("Collections", buckets
                        .Select(bucket => periodPayments
                            .Where(item => InBucket(item.Payment.PaidAtUtc, bucket.Start, bucket.End))
                            .Sum(item => item.Payment.Amount))
                        .ToList()),
                    new BiSeries("Commissions paid", buckets
                        .Select(bucket => commissions
                            .Where(commission => commission.Status == CommissionStatus.Paid
                                && commission.PaidAtUtc is { } paid
                                && InBucket(paid, bucket.Start, bucket.End))
                            .Sum(commission => commission.Amount))
                        .ToList())
                ],
                IsMoney: true),

            new("deals-status", "Deals by status",
                "Every deal in the workspace, grouped by its current status",
                BiChartKind.Column,
                DealStatusOrder.Select(Pretty).ToList(),
                [
                    new BiSeries("Deals", DealStatusOrder
                        .Select(status => (decimal)deals.Count(deal => deal.Status == status))
                        .ToList())
                ],
                IsMoney: false),

            new("lead-source", "Where leads come from",
                "Lead records grouped by their contact's source",
                BiChartKind.Donut,
                sourceCounts.Select(item => Pretty(item.Source)).ToList(),
                [
                    new BiSeries("Leads", sourceCounts.Select(item => (decimal)item.Count).ToList())
                ],
                IsMoney: false),

            new("funnel", "Pipeline funnel",
                "Leads currently sitting in each configured pipeline stage",
                BiChartKind.Funnel,
                funnelStages.Select(stage => stage.Name).ToList(),
                [
                    new BiSeries("Leads", funnelStages
                        .Select(stage => (decimal)leads.Count(lead => lead.Stage == stage.Stage))
                        .ToList())
                ],
                IsMoney: false),

            new("agents", "Top agents by closed value",
                $"{PeriodText(filter)} · closed value per agent",
                BiChartKind.HorizontalBar,
                agentTotals.Select(item => item.Name).ToList(),
                [
                    new BiSeries("Closed value", agentTotals.Select(item => item.Value).ToList())
                ],
                IsMoney: true),

            new("methods", "Collections by payment method",
                $"{PeriodText(filter)} · confirmed collections split by method",
                BiChartKind.StackedColumn,
                buckets.Select(bucket => bucket.Label).ToList(),
                methodSeries,
                IsMoney: true),

            new("service-cases",
                source.PersonalScope ? "Your feedback & cases" : "Customer satisfaction",
                CaseSummary(serviceCases, filter.Period),
                BiChartKind.StackedColumn,
                CaseKinds.Select(Pretty).ToList(),
                [
                    new BiSeries("Open", CaseKinds
                        .Select(kind => (decimal)serviceCases.Count(serviceCase =>
                            serviceCase.Kind == kind && serviceCase.Status == ServiceCaseStatus.Open))
                        .ToList()),
                    new BiSeries("In review", CaseKinds
                        .Select(kind => (decimal)serviceCases.Count(serviceCase =>
                            serviceCase.Kind == kind && serviceCase.Status == ServiceCaseStatus.InReview))
                        .ToList()),
                    new BiSeries("Resolved", CaseKinds
                        .Select(kind => (decimal)serviceCases.Count(serviceCase =>
                            serviceCase.Kind == kind && serviceCase.Status == ServiceCaseStatus.Resolved))
                        .ToList())
                ],
                IsMoney: false),

            new("campaign-results", "Campaign results",
                campaignResults.Count == 0
                    ? "No campaign has a goal yet"
                    : $"{campaignResults.Count} campaign{(campaignResults.Count == 1 ? string.Empty : "s")} "
                      + "measured against the goal set when each was created",
                BiChartKind.Column,
                campaignResults.Select(result => result.Name).ToList(),
                [
                    new BiSeries("Actual", campaignResults.Select(result => result.Actual).ToList()),
                    new BiSeries("Target", campaignResults.Select(result => result.Target).ToList())
                ],
                IsMoney: campaignResults.Any(result => result.IsMoney)),

            new("campaigns-deleted", "Deleted campaigns by reason",
                deletedCampaigns.Count == 0
                    ? "No campaign has been deleted"
                    : $"{deletedCampaigns.Count} deleted campaign{(deletedCampaigns.Count == 1 ? string.Empty : "s")} · the reason given when each was removed",
                BiChartKind.Donut,
                DeletionReasons.Select(CampaignService.DeletionReasonText).ToList(),
                [
                    new BiSeries("Campaigns", DeletionReasons
                        .Select(reason => (decimal)deletedCampaigns.Count(campaign =>
                            campaign.DeletionReason == reason))
                        .ToList())
                ],
                IsMoney: false)
        };

        // One person's performance has nobody to rank, so a single-bar "Top agents" chart is dropped
        // whenever the dashboard is narrowed to one agent (the Agent's own My performance view).
        if (agentId is not null)
            charts.RemoveAll(chart => chart.Key == "agents");

        var drilldowns = new List<BiDrilldown>
        {
            new("campaign-results",
                "Campaign results",
                "Each campaign with a goal, measured on the same parcel in the days after it was sent. "
                + "The baseline is what the dashboard said when the goal was set. Computed now, never stored.",
                Columns("Campaign", "Goal", "Baseline", "Actual", "Target", "Met"),
                campaignResults
                    .Select(result => new BiDrillRow([
                        result.Name,
                        CampaignGoalRules.Text(result.Metric),
                        CampaignGoalRules.Value(result.Metric, result.Baseline),
                        CampaignGoalRules.Value(result.Metric, result.Actual),
                        CampaignGoalRules.Value(result.Metric, result.Target),
                        result.Met ? "Yes" : "No"
                    ]))
                    .ToList(),
                "Campaigns measured", campaignResults.Count.ToString("N0", Peso)),

            new("pipeline",
                "Pipeline deals",
                "Open deals that still hold a parcel. A deal leaves this list when it is cancelled, terminated or fully paid.",
                Columns("Client", "Parcel", "Agent", "Status", "Value"),
                activeDeals
                    .OrderByDescending(deal => deal.Price)
                    .Select(deal => new BiDrillRow([
                        ClientName(deal), ParcelLabel(deal), AgentName(deal, staffNames),
                        Pretty(deal.Status), Money(deal.Price)
                    ], RecordKind: BiRecordKind.Deal, RecordId: deal.Id))
                    .ToList(),
                "Total pipeline", Money(activeDeals.Sum(deal => deal.Price))),

            new("collections",
                "Confirmed collections",
                "Payments confirmed inside the selected period. Each row is one receipt, so the table reconciles with the Collected card.",
                Columns("Date", "Receipt", "Client", "Method", "Amount"),
                periodPayments
                    .OrderByDescending(item => item.Payment.PaidAtUtc)
                    .Select(item => new BiDrillRow([
                        Date(item.Payment.PaidAtUtc), item.Payment.ReceiptNo,
                        ClientName(item.Deal), Pretty(item.Payment.Method), Money(item.Payment.Amount)
                    ], RecordKind: BiRecordKind.Deal, RecordId: item.Deal.Id))
                    .ToList(),
                "Total collected", Money(periodPayments.Sum(item => item.Payment.Amount))),

            new("closed",
                "Closed deals",
                "Deals confirmed inside the selected period, with the price that was signed. Cancelled deals are excluded; a deal that later defaulted stays on this list.",
                Columns("Confirmed", "Client", "Parcel", "Agent", "Value"),
                closedDeals
                    .Select(deal => new BiDrillRow([
                        Date(deal.ConfirmedAtUtc!.Value), ClientName(deal), ParcelLabel(deal),
                        AgentName(deal, staffNames), Money(deal.Price)
                    ], RecordKind: BiRecordKind.Deal, RecordId: deal.Id))
                    .ToList(),
                "Total closed", Money(closedDeals.Sum(deal => deal.Price))),

            new("pending-commissions",
                "Pending payouts",
                "Commission and referral-bonus rows that are Pending or Approved and not yet paid. Approve or pay them from the Review screen.",
                Columns("Recipient", "Role", "Client", "Status", "Amount"),
                pendingCommissions
                    .Select(commission =>
                    {
                        var role = CommissionRole(commission, staffRoles);
                        return new BiDrillRow([
                            RecipientName(commission.RecipientStaffId, role, staffNames),
                            role, ClientName(commission.Deal),
                            Pretty(commission.Status), Money(commission.Amount)
                        ]);
                    })
                    .Concat(pendingBonuses.Select(bonus => new BiDrillRow([
                        string.IsNullOrWhiteSpace(bonus.ReferrerName) ? "Referral" : bonus.ReferrerName,
                        "Referral bonus", ClientName(bonus.Deal), Pretty(bonus.Status), Money(bonus.Amount)
                    ])))
                    .ToList(),
                "Total pending", Money(pendingTotal)),

            new("conversion",
                "Leads captured in the period",
                "The denominator of the conversion card. Every lead captured in the selected period appears here with its current stage.",
                Columns("Lead", "Parcel", "Agent", "Stage", "Captured"),
                periodLeads
                    .OrderByDescending(lead => lead.CreatedAtUtc)
                    .Select(lead => new BiDrillRow([
                        ContactName(lead), ParcelLabel(lead), AgentName(lead, staffNames),
                        StageName(lead.Stage), Date(lead.CreatedAtUtc)
                    ], RecordKind: BiRecordKind.Lead, RecordId: lead.Id))
                    .ToList()),

            new("open-leads",
                "Open leads",
                "Leads still being worked: everything except Closed and Lost. Last activity is the newest recorded touch on the lead.",
                Columns("Lead", "Parcel", "Agent", "Stage", "Last activity"),
                openLeads
                    .OrderByDescending(lead => lead.LastActivityAtUtc)
                    .Select(lead => new BiDrillRow([
                        ContactName(lead), ParcelLabel(lead), AgentName(lead, staffNames),
                        StageName(lead.Stage), Date(lead.LastActivityAtUtc)
                    ], RecordKind: BiRecordKind.Lead, RecordId: lead.Id))
                    .ToList()),

            new("trend",
                "Collections and commissions by period",
                "One row per confirmed payment and per paid commission in the selected period, placed in the bucket its date falls into.",
                Columns("Period", "Type", "Reference", "Amount"),
                TrendRows(buckets, periodPayments, commissions, staffRoles, InBucket)),

            new("deals-status",
                "Deals by status",
                "Every deal in the workspace with its current status. Click a bar to narrow the table to that status.",
                Columns("Client", "Parcel", "Agent", "Status", "Value"),
                deals.Select(deal => new BiDrillRow([
                        ClientName(deal), ParcelLabel(deal), AgentName(deal, staffNames),
                        Pretty(deal.Status), Money(deal.Price)
                    ], Array.IndexOf(DealStatusOrder, deal.Status), BiRecordKind.Deal, deal.Id))
                    .ToList()),

            new("lead-source",
                "Leads by source",
                "Lead records grouped by the source captured on their contact. Use it to see which channel produces the most interest.",
                Columns("Lead", "Source", "Stage", "Agent"),
                leads.Select(lead =>
                    {
                        var source = lead.Contact?.Source ?? LeadSource.Other;
                        return new BiDrillRow([
                            ContactName(lead), Pretty(source), StageName(lead.Stage), AgentName(lead, staffNames)
                        ], Array.IndexOf(LeadSourceOrder, source), BiRecordKind.Lead, lead.Id);
                    })
                    .ToList()),

            new("funnel",
                "Leads in each stage",
                "Current stage of every lead. A lead appears once, in the stage it is in today, so the funnel is a snapshot of work in progress.",
                Columns("Lead", "Parcel", "Agent", "Stage"),
                leads.Select(lead => new BiDrillRow([
                        ContactName(lead), ParcelLabel(lead), AgentName(lead, staffNames), StageName(lead.Stage)
                    ], funnelStages.FindIndex(stage => stage.Stage == lead.Stage), BiRecordKind.Lead, lead.Id))
                    .ToList()),

            new("agents",
                "Closed value by agent",
                "Deals confirmed inside the selected period, grouped by the agent who owns them.",
                Columns("Confirmed", "Client", "Parcel", "Agent", "Value"),
                closedDeals
                    .Select(deal => new BiDrillRow([
                            Date(deal.ConfirmedAtUtc!.Value), ClientName(deal), ParcelLabel(deal),
                            AgentName(deal, staffNames), Money(deal.Price)
                        ], agentIndex.GetValueOrDefault(deal.AgentStaffId, -1), BiRecordKind.Deal, deal.Id))
                    .ToList()),

            new("methods",
                "Collections by method",
                "Confirmed payments in the selected period, with the method used. Click a segment to narrow the table to that period.",
                Columns("Date", "Receipt", "Client", "Method", "Amount"),
                periodPayments
                    .OrderByDescending(item => item.Payment.PaidAtUtc)
                    .Select(item => new BiDrillRow([
                            Date(item.Payment.PaidAtUtc), item.Payment.ReceiptNo, ClientName(item.Deal),
                            Pretty(item.Payment.Method), Money(item.Payment.Amount)
                        ], BucketIndex(buckets, item.Payment.PaidAtUtc), BiRecordKind.Deal, item.Deal.Id))
                    .ToList()),

            new("campaigns-deleted",
                "Deleted campaigns",
                "Campaigns removed from the workspace with the reason a person gave. The rows are kept, so the board still shows why a campaign stopped.",
                Columns("Deleted", "Campaign", "Channel", "Reason", "Note"),
                deletedCampaigns
                    .Select(campaign => new BiDrillRow([
                        campaign.DeletedAtUtc is { } deleted ? Date(deleted) : "—",
                        campaign.Name,
                        Pretty(campaign.Channel),
                        CampaignService.DeletionReasonText(campaign.DeletionReason ?? CampaignDeletionReason.Other),
                        string.IsNullOrWhiteSpace(campaign.DeletionNote) ? "—" : campaign.DeletionNote
                    ]))
                    .ToList(),
                "Deleted campaigns", deletedCampaigns.Count.ToString("N0", Peso)),

            new("service-cases",
                source.PersonalScope ? "Your feedback & cases" : "Customer satisfaction",
                "Cases recorded in the selected period. Who reported it, what it is, when and where it "
                + "happened, why it happened, and who logged it. Select a row to read the case summary "
                + "and resolution.",
                Columns("Logged by", "Who", "What", "Kind", "When", "Where", "Why", "Status"),
                serviceCases
                    .Select(serviceCase => new BiDrillRow(
                        [
                            LoggedBy(serviceCase.RecordedByStaffId, staffNames),
                            serviceCase.Contact?.FullName ?? serviceCase.Owner?.Name ?? "Unknown party",
                            serviceCase.Summary,
                            Pretty(serviceCase.Kind),
                            Date(serviceCase.OccurredAtUtc),
                            CaseWhere(serviceCase),
                            CaseWhy(serviceCase, source.RedactCaseDetails),
                            Pretty(serviceCase.Status)
                        ],
                        Array.IndexOf(CaseKinds, serviceCase.Kind),
                        DetailText: CaseDetails(serviceCase, source.RedactCaseDetails)))
                    .ToList())
        };

        var branchCaption = string.Empty;
        if (source.ShowBranchRollup && source.Branches.Count > 0)
        {
            if (branchId is null)
            {
                var branchRows = source.Branches
                    .Select(branch =>
                    {
                        var branchCollected = periodPayments
                            .Where(item => item.Deal.BranchId == branch.Id)
                            .Sum(item => item.Payment.Amount);
                        var branchPipeline = activeDeals
                            .Where(deal => deal.BranchId == branch.Id)
                            .Sum(deal => deal.Price);
                        var branchClosed = closedDeals.Count(deal => deal.BranchId == branch.Id);
                        var branchOpenLeads = openLeads.Count(lead => lead.BranchId == branch.Id);
                        var branchAgents = source.Staff.Count(member =>
                            member.IsActive && member.Role == Roles.Agent && member.BranchId == branch.Id);
                        var branchPending = pendingCommissions
                            .Where(commission => commission.Deal?.BranchId == branch.Id)
                            .Sum(commission => commission.Amount)
                            + pendingBonuses
                            .Where(bonus => bonus.Deal?.BranchId == branch.Id)
                            .Sum(bonus => bonus.Amount);
                        return (Branch: branch, Agents: branchAgents, OpenLeads: branchOpenLeads,
                            Closed: branchClosed, Collected: branchCollected, Pipeline: branchPipeline,
                            Pending: branchPending);
                    })
                    .OrderByDescending(item => item.Collected)
                    .ThenByDescending(item => item.Pipeline)
                    .ThenBy(item => item.Branch.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                charts.Add(new BiChart(
                    "branches-rollup",
                    "Branches roll-up",
                    "Collected revenue per branch in the selected period. Click a bar to inspect that branch.",
                    BiChartKind.HorizontalBar,
                    branchRows.Select(row => row.Branch.Name).ToList(),
                    [new BiSeries("Collected", branchRows.Select(row => row.Collected).ToList())],
                    IsMoney: true));

                drilldowns.Add(new BiDrilldown(
                    "branches-rollup",
                    "Branches roll-up",
                    "Company-wide roll-up broken down by branch: active agents, open leads, closed deals, confirmed collections, active pipeline value, and pending payouts.",
                    Columns("Branch", "Agents", "Open leads", "Closed deals", "Collected", "Pipeline value", "Pending payouts"),
                    branchRows
                        .Select((row, index) => new BiDrillRow(
                            [
                                row.Branch.Name,
                                row.Agents.ToString("N0", Peso),
                                row.OpenLeads.ToString("N0", Peso),
                                row.Closed.ToString("N0", Peso),
                                Money(row.Collected),
                                Money(row.Pipeline),
                                Money(row.Pending)
                            ],
                            CategoryIndex: index))
                        .ToList(),
                    "Total collected", Money(branchRows.Sum(row => row.Collected))));

                branchCaption = " · all branches (roll-up)";
            }
            else
            {
                var selectedBranchName = source.Branches
                    .FirstOrDefault(branch => branch.Id == branchId.Value)?.Name ?? "selected branch";
                branchCaption = $" · branch: {selectedBranchName}";
            }
        }

        var agentCaption = agentId is null
            ? "all agents"
            : staffNames.GetValueOrDefault(agentId.Value, "selected agent");

        // Where buyers are inquiring: every lead created in the period, counted per region. The
        // region is read from the parcel's own wording, and a region's pin is the average of its
        // plotted parcels, so the map shows the district rather than each individual lot. A parcel
        // drawn as a boundary is placed at the centre of that boundary. A region whose parcels
        // have neither a marker nor a boundary still ranks, it just cannot be placed on the map.
        var heat = periodLeads
            .Where(lead => lead.Parcel is not null)
            .GroupBy(lead => ParcelRegion.For(lead.Parcel!.Label, lead.Parcel.Description))
            .Select(group =>
            {
                var plotted = group
                    .Select(lead => lead.Parcel!)
                    .GroupBy(parcel => parcel.Id)
                    .Select(parcels => parcels.First())
                    .Select(ParcelPin)
                    .OfType<ParcelCoordinate>()
                    .ToList();

                return new BiHeatPoint(
                    group.Key,
                    group.Count(),
                    plotted.Count == 0 ? null : plotted.Average(point => point.Latitude),
                    plotted.Count == 0 ? null : plotted.Average(point => point.Longitude));
            })
            .OrderByDescending(item => item.Inquiries)
            .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new BiSnapshot(
            filter,
            $"{PeriodText(filter)} · {agentCaption}{branchCaption}",
            staff.Where(member => member.Role is Roles.Agent or Roles.BranchManager)
                .Select(member => new BiAgent(member.Id, member.FullName))
                .ToList(),
            kpis, charts, drilldowns, heat)
        {
            Branches = source.ShowBranchRollup
                ? source.Branches
                    .OrderBy(branch => branch.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(branch => new BiBranch(branch.Id, branch.Name))
                    .ToList()
                : []
        };

        IReadOnlyList<BiColumn> Columns(params string[] names) =>
            names.Select(name => new BiColumn(name,
                name is "Value" or "Amount" or "Collected" or "Pipeline value" or "Pending payouts"
                    or "Agents" or "Open leads" or "Closed deals")).ToList();
    }

    /// <summary>
    /// Where a parcel sits on the map: its marker when it has one, otherwise the centre of the
    /// boundary it was drawn with. Parcels plotted in the app store only a polygon, so without
    /// this the demand map would never place them.
    /// </summary>
    private static ParcelCoordinate? ParcelPin(Parcel parcel)
    {
        if (parcel.Latitude is { } latitude && parcel.Longitude is { } longitude)
            return new ParcelCoordinate(longitude, latitude);
        return ParcelGeometry.PolygonCentroid(parcel.GeoJson);
    }

    private static readonly ServiceCaseKind[] CaseKinds =
        [ServiceCaseKind.Inquiry, ServiceCaseKind.Complaint, ServiceCaseKind.Feedback];

    /// <summary>The staff member who recorded the case, by name; a former account keeps a neutral label.</summary>
    private static string LoggedBy(Guid staffId, IReadOnlyDictionary<Guid, string> staffNames) =>
        staffNames.TryGetValue(staffId, out var name) ? name : "Former staff member";

    /// <summary>Where the case happened: the channel, plus the parcel when the case names one.</summary>
    private static string CaseWhere(ServiceCase serviceCase) => serviceCase.Parcel is null
        ? Pretty(serviceCase.Channel)
        : $"{Pretty(serviceCase.Channel)} · {serviceCase.Parcel.Label}";

    /// <summary>
    /// Why it happened, from the case's own details. A Branch Manager already reads redacted case
    /// text everywhere else, so the reason is hidden here in the same way.
    /// </summary>
    private static string CaseWhy(ServiceCase serviceCase, bool redact)
    {
        if (redact) return "Hidden for your role.";
        return string.IsNullOrWhiteSpace(serviceCase.Details) ? serviceCase.Summary : serviceCase.Details!;
    }

    private static string CaseSummary(IReadOnlyList<ServiceCase> serviceCases, BiPeriod period)
    {
        var actionable = serviceCases
            .Where(serviceCase => serviceCase.Kind is ServiceCaseKind.Inquiry or ServiceCaseKind.Complaint)
            .ToList();
        var feedback = serviceCases
            .Where(serviceCase => serviceCase.Kind == ServiceCaseKind.Feedback && serviceCase.Rating is not null)
            .ToList();
        var resolution = actionable.Count == 0
            ? "No inquiries or complaints"
            : $"{actionable.Count(serviceCase => serviceCase.Status == ServiceCaseStatus.Resolved) * 100m / actionable.Count:0.#}% of inquiries and complaints resolved";
        var rating = feedback.Count == 0
            ? "no feedback ratings"
            : $"average feedback rating {feedback.Average(serviceCase => serviceCase.Rating!.Value):0.#}/5";
        return $"{PeriodText(period)} · {resolution} · {rating}";
    }

    private static string CaseDetails(ServiceCase serviceCase, bool redact)
    {
        var details = new List<string>
        {
            $"Contact or landowner: {serviceCase.Contact?.FullName ?? serviceCase.Owner?.Name ?? "Unknown party"}",
            $"Summary: {serviceCase.Summary}"
        };
        if (serviceCase.Rating is { } rating)
            details.Add($"Feedback rating: {rating}/5");
        if (redact)
            return string.Join(Environment.NewLine, details);
        if (!string.IsNullOrWhiteSpace(serviceCase.Details))
            details.Add($"Details: {serviceCase.Details}");
        if (!string.IsNullOrWhiteSpace(serviceCase.ResolutionNote))
            details.Add($"Resolution summary: {serviceCase.ResolutionNote}");
        return string.Join(Environment.NewLine, details);
    }

    // ---------------------------------------------------------------- helpers

    private static DateTime? Start(BiPeriod period, DateTime now) => period switch
    {
        BiPeriod.Last30Days => now.AddDays(-30),
        BiPeriod.Last90Days => now.AddDays(-90),
        BiPeriod.Last12Months => new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11),
        _ => null
    };

    /// <summary>
    /// Six buckets for the short windows and twelve months for the long window. All time covers the
    /// whole selected range from the oldest record: monthly up to two years, quarterly up to eight,
    /// then yearly, so the trend never hides history and never draws an unreadable axis.
    /// </summary>
    private static IReadOnlyList<(string Label, DateTime Start, DateTime End)> Buckets(
        BiFilter filter, DateTime now, DateTime earliest)
    {
        var period = filter.Period;

        // A custom window is bucketed by calendar month, because its length is the reader's choice.
        // Longer windows fall back to the same quarter and year steps the built-in periods use, so
        // the trend axis stays readable.
        if (period == BiPeriod.Custom && filter.FromUtc is { } from)
        {
            var last = filter.ToUtc ?? now;
            var firstMonth = new DateTime(from.Year, from.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var lastMonth = new DateTime(last.Year, last.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthCount = Math.Max(1, MonthsBetween(firstMonth, lastMonth) + 1);
            if (monthCount <= 24)
                return Monthly(firstMonth, monthCount);
            if (monthCount <= 96)
                return Quarterly(firstMonth, monthCount);
            var firstYear = new DateTime(firstMonth.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return Yearly(firstYear, MonthsBetween(firstYear, lastMonth) + 1);
        }

        if (period is BiPeriod.Last30Days or BiPeriod.Last90Days)
        {
            var days = period == BiPeriod.Last30Days ? 5 : 15;
            const int count = 6;
            var origin = now.AddDays(-days * count);
            return Enumerable.Range(0, count)
                .Select(index =>
                {
                    var start = origin.AddDays(index * days);
                    var end = index == count - 1 ? now : start.AddDays(days);
                    return (start.ToString("MMM d", CultureInfo.InvariantCulture), start, end);
                })
                .ToList();
        }

        var currentMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var first = period == BiPeriod.Last12Months
            ? currentMonth.AddMonths(-11)
            : earliest > currentMonth
                ? currentMonth
                : new DateTime(earliest.Year, earliest.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var months = MonthsBetween(first, currentMonth) + 1;

        if (period == BiPeriod.Last12Months || months <= 24)
            return Monthly(first, months);

        if (months <= 96)
        {
            first = new DateTime(first.Year, (first.Month - 1) / 3 * 3 + 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return Quarterly(first, MonthsBetween(first, currentMonth) + 1);
        }

        first = new DateTime(first.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return Yearly(first, MonthsBetween(first, currentMonth) + 1);
    }

    private static int MonthsBetween(DateTime from, DateTime to) =>
        (to.Year - from.Year) * 12 + to.Month - from.Month;

    private static IReadOnlyList<(string Label, DateTime Start, DateTime End)> Monthly(DateTime first, int count) =>
        Enumerable.Range(0, count)
            .Select(index =>
            {
                var start = first.AddMonths(index);
                return (start.ToString("MMM yy", CultureInfo.InvariantCulture), start, start.AddMonths(1));
            })
            .ToList();

    private static IReadOnlyList<(string Label, DateTime Start, DateTime End)> Quarterly(DateTime first, int months)
    {
        var count = (int)Math.Ceiling(months / 3.0);
        return Enumerable.Range(0, count)
            .Select(index =>
            {
                var start = first.AddMonths(index * 3);
                return ($"Q{(start.Month - 1) / 3 + 1} {start.Year}", start, start.AddMonths(3));
            })
            .ToList();
    }

    private static IReadOnlyList<(string Label, DateTime Start, DateTime End)> Yearly(DateTime first, int months)
    {
        var lastYear = first.AddMonths(months - 1).Year;
        return Enumerable.Range(first.Year, lastYear - first.Year + 1)
            .Select(year =>
            {
                var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                return (year.ToString(CultureInfo.InvariantCulture), start, start.AddYears(1));
            })
            .ToList();
    }

    private static string PeriodText(BiPeriod period) => period switch
    {
        BiPeriod.Last30Days => "Last 30 days",
        BiPeriod.Last90Days => "Last 90 days",
        BiPeriod.Last12Months => "Last 12 months",
        BiPeriod.Custom => "Custom range",
        _ => "All time"
    };

    /// <summary>The caption for a filter, naming the actual dates when the window is custom.</summary>
    private static string PeriodText(BiFilter filter) => filter.Period == BiPeriod.Custom
        ? RangeText(filter.FromUtc, filter.ToUtc)
        : PeriodText(filter.Period);

    /// <summary>Both ends of a custom window. A half-filled window is never drawn as a range.</summary>
    private static string RangeText(DateTime? from, DateTime? to) =>
        from is null || to is null
            ? "Custom range"
            : $"{from.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} – "
              + $"{to.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}";

    private static bool IsOpen(LeadStage stage) => stage != LeadStage.Closed && stage != LeadStage.Lost;

    /// <summary>One series per method that actually received money, so the legend never lists empty methods.</summary>
    private static IReadOnlyList<BiSeries> MethodSeries(
        IReadOnlyList<(string Label, DateTime Start, DateTime End)> buckets,
        IReadOnlyList<(Deal Deal, Payment Payment)> payments,
        Func<DateTime, DateTime, DateTime, bool> inBucket)
    {
        var series = MethodOrder
            .Select(method => new BiSeries(Pretty(method), buckets
                .Select(bucket => payments
                    .Where(item => item.Payment.Method == method
                        && inBucket(item.Payment.PaidAtUtc, bucket.Start, bucket.End))
                    .Sum(item => item.Payment.Amount))
                .ToList()))
            .Where(item => item.Values.Any(value => value > 0))
            .ToList();
        return series.Count > 0
            ? series
            : [new BiSeries("Confirmed collections", buckets.Select(_ => 0m).ToList())];
    }

    private static IReadOnlyList<(LeadSource Source, int Count)> SourceCounts(IReadOnlyList<Lead> leads) =>
        LeadSourceOrder
            .Select(source => (Source: source, Count: leads.Count(lead => (lead.Contact?.Source ?? LeadSource.Other) == source)))
            .Where(item => item.Count > 0)
            .OrderByDescending(item => item.Count)
            .ToList();

    private static IReadOnlyList<(Guid Id, string Name, decimal Value)> AgentTotals(
        IReadOnlyList<Deal> closedDeals, IReadOnlyDictionary<Guid, string> staffNames) =>
        closedDeals
            .GroupBy(deal => deal.AgentStaffId)
            .Select(group => (
                Id: group.Key,
                Name: staffNames.GetValueOrDefault(group.Key, "Unassigned"),
                Value: group.Sum(deal => deal.Price)))
            .OrderByDescending(item => item.Value)
            .Take(6)
            .ToList();

    private static int BucketIndex(
        IReadOnlyList<(string Label, DateTime Start, DateTime End)> buckets, DateTime value)
    {
        for (var index = 0; index < buckets.Count; index++)
            if (value >= buckets[index].Start && value < buckets[index].End)
                return index;
        return -1;
    }

    private static IReadOnlyList<BiDrillRow> TrendRows(
        IReadOnlyList<(string Label, DateTime Start, DateTime End)> buckets,
        IReadOnlyList<(Deal Deal, Payment Payment)> payments,
        IReadOnlyList<Commission> commissions,
        IReadOnlyDictionary<Guid, string> staffRoles,
        Func<DateTime, DateTime, DateTime, bool> inBucket)
    {
        var rows = new List<BiDrillRow>();
        foreach (var item in payments)
        {
            var paid = item.Payment.PaidAtUtc;
            var bucket = BucketIndex(buckets, paid);
            if (bucket < 0) continue;
            rows.Add(new BiDrillRow([
                buckets[bucket].Label, "Collection", item.Payment.ReceiptNo, Money(item.Payment.Amount)
            ], bucket, BiRecordKind.Deal, item.Deal.Id));
        }

        foreach (var commission in commissions)
        {
            if (commission.Status != CommissionStatus.Paid || commission.PaidAtUtc is not { } paid) continue;
            var bucket = BucketIndex(buckets, paid);
            if (bucket < 0) continue;
            rows.Add(new BiDrillRow([
                buckets[bucket].Label, "Commission paid", CommissionRole(commission, staffRoles), Money(commission.Amount)
            ], bucket));
        }

        return rows;
    }

    private static string CommissionRole(Commission commission, IReadOnlyDictionary<Guid, string> staffRoles) =>
        commission.RecipientKind == CommissionRecipientKind.Company
            ? "Company"
            : commission.RecipientStaff?.Role
                ?? (commission.RecipientStaffId is { } id && staffRoles.TryGetValue(id, out var role)
                    ? role
                    : Roles.Agent);

    private static string ClientName(Deal? deal) =>
        deal?.Lead?.Contact?.FullName ?? deal?.Contact?.FullName ?? "—";

    private static string ContactName(Lead lead) => lead.Contact?.FullName ?? "—";

    private static string ParcelLabel(Deal? deal) =>
        deal?.Lead?.Parcel?.Label ?? deal?.Parcel?.Label ?? "—";

    private static string ParcelLabel(Lead lead) => lead.Parcel?.Label ?? "—";

    private static string AgentName(Deal deal, IReadOnlyDictionary<Guid, string> staffNames) =>
        staffNames.GetValueOrDefault(deal.AgentStaffId, "Unassigned");

    private static string AgentName(Lead lead, IReadOnlyDictionary<Guid, string> staffNames) =>
        lead.AssignedStaffId is { } id ? staffNames.GetValueOrDefault(id, "Unassigned") : "Unassigned";

    private static string RecipientName(
        Guid? staffId, string role, IReadOnlyDictionary<Guid, string> staffNames) =>
        staffId is { } id
            ? staffNames.GetValueOrDefault(id, role)
            : string.IsNullOrWhiteSpace(role) ? "Company" : role;

    private static string Date(DateTime value) =>
        value.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture);

    private static string Money(decimal amount) => "₱" + amount.ToString("N2", Peso);

    public static string Pretty<T>(T value) where T : struct, Enum
    {
        var text = value.ToString();
        return text switch
        {
            "FullyPaid" => "Fully paid",
            "PaidNeedsReview" => "Paid — review",
            "BankTransfer" => "Bank transfer",
            "GCash" => "GCash",
            _ => Split(text)
        };
    }

    private static string Split(string text)
    {
        var builder = new System.Text.StringBuilder(text.Length + 4);
        for (var index = 0; index < text.Length; index++)
        {
            if (index > 0 && char.IsUpper(text[index]) && !char.IsUpper(text[index - 1]))
                builder.Append(' ');
            builder.Append(index == 0 ? char.ToUpperInvariant(text[index]) : char.ToLowerInvariant(text[index]));
        }
        return builder.ToString();
    }
}
