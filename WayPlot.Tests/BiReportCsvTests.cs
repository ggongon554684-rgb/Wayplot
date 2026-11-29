using WayPlot.domain.Contracts;
using WayPlot.domain.Services.Intelligence;
using Xunit;

namespace WayPlot.Tests;

/// <summary>
/// The CSV report over the dashboard figures: the header, the caption, one row per KPI card and one
/// row per chart category and series, with peso values marked and commas, quotes and newlines escaped.
/// </summary>
public sealed class BiReportCsvTests
{
    [Fact]
    public void The_file_starts_with_the_header_then_the_caption()
    {
        var lines = Lines();

        Assert.Equal("Section,Title,Series,Item,Value", lines[0]);
        Assert.Equal(["Report", "Last 90 days · All agents", string.Empty, string.Empty, string.Empty],
            lines[1].Split(','));
    }

    [Fact]
    public void Every_kpi_card_is_one_row_and_a_peso_value_keeps_its_commas_quoted()
    {
        var lines = Lines();

        Assert.Contains("KPI,Pipeline value,,Closed deals inside the period,\"₱8,688,000.00\"", lines);
        Assert.Contains("KPI,Conversion,,Leads that closed,10%", lines);
    }

    [Fact]
    public void Every_chart_value_is_one_row_with_money_marked()
    {
        var lines = Lines();

        Assert.Contains("Chart,Deals by status,Deals,Current,3", lines);
        Assert.Contains("Chart,Deals by status,Deals,Overdue,1", lines);
        Assert.Contains("Chart,Collected,Paid,\"Block 1, Lot 2\",\"₱1,250.00\"", lines);
    }

    [Fact]
    public void A_quote_or_a_comma_in_a_title_is_escaped()
    {
        var csv = BiReportCsv.Build(Snapshot("He said \"yes\", twice"));

        Assert.Contains("\"He said \"\"yes\"\", twice\"", csv);
    }

    [Fact]
    public void A_series_shorter_than_the_categories_writes_only_the_values_it_has()
    {
        var csv = BiReportCsv.Build(new BiSnapshot(
            new BiFilter(BiPeriod.AllTime, null), "All time · All agents", [],
            [new BiKpi("leads", "Leads", "3", "Captured", "Leads captured.")],
            [new BiChart("by-source", "Leads by source", "Snapshot", BiChartKind.Column,
                ["Walk in", "Referral", "Event"],
                [new BiSeries("Leads", [2m, 1m])], false)],
            [], []));

        Assert.Contains("Chart,Leads by source,Leads,Referral,1", csv);
        Assert.DoesNotContain("Event", csv);
    }

    [Fact]
    public void An_empty_snapshot_still_writes_the_header_and_the_caption()
    {
        var csv = BiReportCsv.Build(new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null), "Last 30 days · All agents", [], [], [], [], []));

        var lines = csv.Split(Environment.NewLine);

        Assert.Equal(2, lines.Length);
        Assert.Equal("Section,Title,Series,Item,Value", lines[0]);
        Assert.Equal(["Report", "Last 30 days · All agents", string.Empty, string.Empty, string.Empty],
            lines[1].Split(','));
    }

    private static string[] Lines() => BiReportCsv.Build(Snapshot("Deals by status"))
        .Split(Environment.NewLine);

    [Fact]
    public void Demand_rows_keep_the_ranking_the_screen_shows()
    {
        var snapshot = new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null), "Last 30 days · All agents", [], [], [], [],
            [
                new BiHeatPoint("Blk 4 Lot 9", 7, 14.6, 121.0),
                new BiHeatPoint("Blk 1 Lot 2, \"corner\"", 3, null, null),
                new BiHeatPoint("Blk 2 Lot 5", 1, 14.7, 121.1)
            ]);

        var rows = BiReportCsv.Build(snapshot).Split(Environment.NewLine);

        // Header and caption, then the three parcels in the snapshot's order.
        Assert.Equal(5, rows.Length);
        Assert.Equal("Demand,Where buyers are inquiring,Inquiries,Blk 4 Lot 9,7", rows[2]);
        Assert.Equal(
            "Demand,Where buyers are inquiring,Inquiries,\"Blk 1 Lot 2, \"\"corner\"\"\",3", rows[3]);
        Assert.Equal("Demand,Where buyers are inquiring,Inquiries,Blk 2 Lot 5,1", rows[4]);
    }

    [Fact]
    public void A_snapshot_with_no_inquiries_writes_no_demand_rows()
    {
        var snapshot = new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null), "Last 30 days · All agents", [], [], [], [], []);

        Assert.DoesNotContain("Demand", BiReportCsv.Build(snapshot));
    }

    private static BiSnapshot Snapshot(string chartTitle) => new(
        new BiFilter(BiPeriod.Last90Days, null),
        "Last 90 days · All agents",
        [],
        [
            new BiKpi("pipeline", "Pipeline value", "₱8,688,000.00", "Closed deals inside the period",
                "Deals confirmed in the period."),
            new BiKpi("conversion", "Conversion", "10%", "Leads that closed",
                "Closed deals divided by leads.")
        ],
        [
            new BiChart("by-status", chartTitle, "Current snapshot", BiChartKind.Column,
                ["Current", "Overdue"], [new BiSeries("Deals", [3m, 1m])], false),
            new BiChart("collected", "Collected", "Payments received", BiChartKind.Column,
                ["Block 1, Lot 2"], [new BiSeries("Paid", [1250m])], true)
        ],
        [],
        []);
}
