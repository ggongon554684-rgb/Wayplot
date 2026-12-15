using Xunit;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// The CSV report over the dashboard figures: a title and caption, then one readable table per part
/// of the dashboard (key figures, each chart, the demand ranking), with peso values marked and
/// commas, quotes and newlines escaped.
/// </summary>
public sealed class BiReportCsvTests
{
    [Fact]
    public void The_file_starts_with_the_report_title_then_the_caption()
    {
        var lines = Lines();

        Assert.Equal(BiReportCsv.ReportTitle, lines[0]);
        Assert.Equal("Report,Last 90 days · All agents", lines[1]);
        Assert.Equal(string.Empty, lines[2]);
    }

    [Fact]
    public void Key_figures_are_one_readable_table_and_a_peso_value_keeps_its_commas_quoted()
    {
        var lines = Lines();

        Assert.Contains(BiReportCsv.KeyFiguresTitle, lines);
        Assert.Contains(BiReportCsv.KpiHeader, lines);
        Assert.Contains("Pipeline value,\"₱8,688,000.00\",Closed deals inside the period", lines);
        Assert.Contains("Conversion,10%,Leads that closed", lines);
    }

    [Fact]
    public void Every_chart_is_its_own_table_with_the_series_as_columns()
    {
        var lines = Lines();

        Assert.Contains("Deals by status", lines);
        Assert.Contains("Category,Deals", lines);
        Assert.Contains("Current,3", lines);
        Assert.Contains("Overdue,1", lines);
        Assert.Contains("Collected", lines);
        Assert.Contains("Category,Paid", lines);
        Assert.Contains("\"Block 1, Lot 2\",\"₱1,250.00\"", lines);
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

        Assert.Contains("Referral,1", csv);
        Assert.DoesNotContain("Event", csv);
    }

    [Fact]
    public void An_empty_snapshot_still_writes_the_title_and_the_caption()
    {
        var csv = BiReportCsv.Build(new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null), "Last 30 days · All agents", [], [], [], [], []));

        var lines = csv.Split(Environment.NewLine);

        Assert.Equal(2, lines.Length);
        Assert.Equal(BiReportCsv.ReportTitle, lines[0]);
        Assert.Equal("Report,Last 30 days · All agents", lines[1]);
    }

    private static string[] Lines() => BiReportCsv.Build(Snapshot("Deals by status"))
        .Split(Environment.NewLine);

    [Fact]
    public void Demand_rows_form_their_own_table_and_keep_the_ranking_the_screen_shows()
    {
        var snapshot = new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null), "Last 30 days · All agents", [], [], [], [],
            [
                new BiHeatPoint("Blk 4 Lot 9", 7, 14.6, 121.0),
                new BiHeatPoint("Blk 1 Lot 2, \"corner\"", 3, null, null),
                new BiHeatPoint("Blk 2 Lot 5", 1, 14.7, 121.1)
            ]);

        var rows = BiReportCsv.Build(snapshot).Split(Environment.NewLine);

        // Title, caption, blank line, table title and header, then the parcels in snapshot order.
        Assert.Equal(8, rows.Length);
        Assert.Equal(BiReportCsv.DemandTitle, rows[3]);
        Assert.Equal(BiReportCsv.DemandHeader, rows[4]);
        Assert.Equal("Blk 4 Lot 9,7", rows[5]);
        Assert.Equal("\"Blk 1 Lot 2, \"\"corner\"\"\",3", rows[6]);
        Assert.Equal("Blk 2 Lot 5,1", rows[7]);
    }

    [Fact]
    public void A_snapshot_with_no_inquiries_writes_no_demand_table()
    {
        var snapshot = new BiSnapshot(
            new BiFilter(BiPeriod.Last30Days, null), "Last 30 days · All agents", [], [], [], [], []);

        Assert.DoesNotContain(BiReportCsv.DemandTitle, BiReportCsv.Build(snapshot));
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
