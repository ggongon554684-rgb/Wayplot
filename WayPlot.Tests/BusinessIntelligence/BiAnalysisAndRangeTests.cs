using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// Phase 3 business intelligence: the reader's own date window, the plain-English explanation of a
/// table row, and the five W columns on the customer satisfaction table. The calculator and the
/// rules are pure, so no database and no screen is involved.
/// </summary>
public sealed class BiAnalysisAndRangeTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AgentA = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Custom_window_limits_the_figures_and_names_both_dates()
    {
        var snapshot = BiCalculator.Build(Source(), Range(Now.AddDays(-7), Now.AddDays(-1)), Now);

        Assert.Equal(BiPeriod.Custom, snapshot.Filter.Period);
        Assert.StartsWith("Nov 17, 2026 – Nov 23, 2026 · all agents", snapshot.Caption);
        // Only the payment inside the window counts: the older one is outside it.
        Assert.Equal("₱100,000.00", Kpi(snapshot, "collections").Value);
    }

    [Fact]
    public void Custom_window_buckets_by_month()
    {
        var snapshot = BiCalculator.Build(Source(), Range(Now.AddMonths(-2), Now.AddDays(-1)), Now);

        var trend = snapshot.Charts.Single(chart => chart.Key == "trend");
        Assert.Equal(["Sep 26", "Oct 26", "Nov 26"], trend.Categories);
        Assert.Equal(3, trend.Series[0].Values.Count);
    }

    [Fact]
    public void A_custom_window_must_have_both_dates_and_they_must_be_in_order()
    {
        Assert.Null(BiRangeRules.InvalidReason(BiFilter.Default));
        Assert.Equal(BiRangeRules.MissingEndMessage, BiRangeRules.InvalidReason(
            new BiFilter(BiPeriod.Custom, null, Now.AddDays(-7), null)));
        Assert.Equal(BiRangeRules.BackwardsMessage, BiRangeRules.InvalidReason(
            new BiFilter(BiPeriod.Custom, null, Now.AddDays(-1), Now.AddDays(-7))));
        Assert.Null(BiRangeRules.InvalidReason(Range(Now.AddDays(-7), Now.AddDays(-1))));
    }

    [Fact]
    public void Row_analysis_states_what_it_is_how_it_was_worked_out_and_what_to_do()
    {
        var snapshot = BiCalculator.Build(Source(), BiFilter.Default, Now);
        var table = Assert.IsType<BiDrilldown>(snapshot.Find("collections"));
        var row = table.Rows[0];

        var text = BiRowAnalysis.Build(table, row);

        Assert.Contains(BiRowAnalysis.WhatLabel, text);
        Assert.Contains(BiRowAnalysis.HowLabel, text);
        Assert.Contains(BiRowAnalysis.ActionLabel, text);
        // Every value it prints is a cell of that row, never a new figure.
        foreach (var cell in row.Cells.Where(cell => !string.IsNullOrWhiteSpace(cell)))
            Assert.Contains(cell, text);
        Assert.Contains(table.Description, text);
    }

    [Fact]
    public void Row_analysis_for_an_unknown_table_still_answers_all_three_questions()
    {
        var table = new BiDrilldown("unknown-key", "Something new", "Built by a later phase.",
            [new BiColumn("Name", false)], [new BiDrillRow(["Row one"])]);

        var text = BiRowAnalysis.Build(table, table.Rows[0]);

        Assert.Contains("Row one", text);
        Assert.Contains("Built by a later phase.", text);
        Assert.Contains("Open the record's own screen", text);
    }

    [Fact]
    public void Customer_satisfaction_table_carries_logged_by_and_the_five_w()
    {
        var snapshot = BiCalculator.Build(Source(withCase: true), BiFilter.Default, Now);
        var table = Assert.IsType<BiDrilldown>(snapshot.Find("service-cases"));

        Assert.Equal(
            ["Logged by", "Who", "What", "Kind", "When", "Where", "Why", "Status"],
            table.Columns.Select(column => column.Name));

        var row = Assert.Single(table.Rows);
        Assert.Equal("Ana Cruz", row.Cells[0]);
        Assert.Equal("Maria Santos", row.Cells[1]);
        Assert.Equal("Complaint summary", row.Cells[2]);
        Assert.Equal("Complaint", row.Cells[3]);
        Assert.Equal("Nov 23, 2026", row.Cells[4]);
        Assert.Contains("Blk 1 Lot 1", row.Cells[5]);
        Assert.Equal("The offer was not explained.", row.Cells[6]);
        Assert.Equal("Open", row.Cells[7]);
    }

    [Fact]
    public void A_branch_manager_reads_the_reason_as_hidden()
    {
        var source = Source(withCase: true) with { RedactCaseDetails = true };

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);
        var table = Assert.IsType<BiDrilldown>(snapshot.Find("service-cases"));

        Assert.Equal("Hidden for your role.", Assert.Single(table.Rows).Cells[6]);
    }

    // ---------------------------------------------------------------- fixture

    private static BiFilter Range(DateTime from, DateTime to) =>
        new(BiPeriod.Custom, null, from, to);

    private static BiSource Source(bool withCase = false)
    {
        var staff = new List<Staff>
        {
            new() { Id = AgentA, FullName = "Ana Cruz", Role = Roles.Agent, IsActive = true }
        };
        var contact = new Contact { FullName = "Maria Santos", Source = LeadSource.Referral };
        var parcel = new Parcel { Label = "Blk 1 Lot 1" };
        var lead = new Lead
        {
            Contact = contact,
            Parcel = parcel,
            AssignedStaffId = AgentA,
            Stage = LeadStage.Contacted,
            CreatedAtUtc = Now.AddDays(-10),
            LastActivityAtUtc = Now.AddDays(-1)
        };
        var deal = new Deal
        {
            Lead = lead,
            Contact = contact,
            Parcel = parcel,
            AgentStaffId = AgentA,
            Price = 1_000_000m,
            Status = DealStatus.Current,
            IsActive = true,
            CreatedAtUtc = Now.AddDays(-9),
            ConfirmedAtUtc = Now.AddDays(-9)
        };
        deal.Payments.Add(new Payment
        {
            Deal = deal, Amount = 100_000m, Status = PaymentStatus.Confirmed,
            PaidAtUtc = Now.AddDays(-2), ReceiptNo = "DEMO-100", Method = PaymentMethod.Cash
        });
        // Outside the seven day window used by the first test.
        deal.Payments.Add(new Payment
        {
            Deal = deal, Amount = 300_000m, Status = PaymentStatus.Confirmed,
            PaidAtUtc = Now.AddDays(-40), ReceiptNo = "DEMO-OLD", Method = PaymentMethod.GCash
        });

        var source = new BiSource(
            [deal], [lead], [], [], staff,
            [
                new(LeadStage.New, "New", 0),
                new(LeadStage.Contacted, "Contacted", 1),
                new(LeadStage.Viewing, "Viewing", 2),
                new(LeadStage.Negotiation, "Negotiation", 3),
                new(LeadStage.Closed, "Closed", 4),
                new(LeadStage.Lost, "Lost", 5)
            ]);
        if (!withCase) return source;

        var serviceCase = new ServiceCase
        {
            Kind = ServiceCaseKind.Complaint,
            Status = ServiceCaseStatus.Open,
            Contact = contact,
            ContactId = contact.Id,
            Parcel = parcel,
            ParcelId = parcel.Id,
            Channel = InteractionChannel.Call,
            OccurredAtUtc = Now.AddDays(-1),
            Summary = "Complaint summary",
            Details = "The offer was not explained.",
            RecordedByStaffId = AgentA
        };
        return source with
        {
            ServiceCases = [new BiServiceCase(serviceCase, new HashSet<Guid> { AgentA })]
        };
    }

    private static BiKpi Kpi(BiSnapshot snapshot, string key) =>
        snapshot.Kpis.Single(kpi => kpi.Key == key);
}
