using System.Globalization;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// Turns the figures the dashboard is already showing into a CSV file. Pure: it formats the snapshot
/// the service produced and never queries, so the file cannot disagree with the screen it came from.
///
/// The file is laid out as readable blocks rather than one flat list: a title and the report caption,
/// then one table per part of the dashboard. Every table has its own header row and one row per item,
/// and a blank line separates the tables, so the file reads the way the screen is arranged instead of
/// repeating the section, chart and series names on every line.
/// </summary>
public static class BiReportCsv
{
    public const string ReportTitle = "WayPlot business intelligence";
    public const string KeyFiguresTitle = "Key figures";
    public const string KpiHeader = "Caption,Value,Note";
    public const string ChartCategoryHeader = "Category";
    public const string DemandTitle = "Inquiries by region";
    public const string DemandSeries = "Inquiries";
    public const string DemandHeader = "Region," + DemandSeries;

    public static string Build(BiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var blocks = new List<string>
        {
            Row(ReportTitle),
            Row("Report", snapshot.Caption)
        };

        if (snapshot.Kpis.Count > 0)
            blocks.Add(Block(
                KeyFiguresTitle,
                KpiHeader,
                snapshot.Kpis.Select(kpi => Row(kpi.Caption, kpi.Value, kpi.Note)).ToList()));

        foreach (var chart in snapshot.Charts)
            blocks.Add(ChartBlock(chart));

        // The demand heat map keeps the snapshot's own order, which is the ranking the screen draws:
        // most inquiries first, then by parcel label. Nothing is re-sorted here.
        if (snapshot.Heat.Count > 0)
            blocks.Add(Block(
                DemandTitle,
                DemandHeader,
                snapshot.Heat
                    .Select(point => Row(point.Label, point.Inquiries.ToString(CultureInfo.InvariantCulture)))
                    .ToList()));

        return string.Join(Environment.NewLine, blocks);
    }

    /// <summary>
    /// One chart as a small table: the categories down the side, one column per series. A series
    /// shorter than the categories writes only the values it has, and a category with no value at all
    /// is left out rather than printed as an empty line.
    /// </summary>
    private static string ChartBlock(BiChart chart)
    {
        var header = Row([ChartCategoryHeader, .. chart.Series.Select(series => series.Name)]);
        var rows = new List<string>();
        for (var index = 0; index < chart.Categories.Count; index++)
        {
            var cells = new List<string> { chart.Categories[index] };
            var hasValue = false;
            foreach (var series in chart.Series)
            {
                if (index < series.Values.Count)
                {
                    cells.Add(Value(series.Values[index], chart.IsMoney));
                    hasValue = true;
                }
                else
                {
                    cells.Add(string.Empty);
                }
            }

            if (hasValue) rows.Add(Row(cells.ToArray()));
        }

        return Block(chart.Title, header, rows);
    }

    /// <summary>A table under its own title, separated from the previous one by a blank line.</summary>
    private static string Block(string title, string header, IReadOnlyList<string> rows)
    {
        var lines = new List<string> { string.Empty, Row(title), header };
        lines.AddRange(rows);
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>KPI values arrive already formatted for the screen; chart values are numbers.</summary>
    private static string Value(decimal value, bool isMoney) =>
        (isMoney ? "₱" : string.Empty)
        + value.ToString(isMoney ? "N2" : "0.##", CultureInfo.InvariantCulture);

    private static string Row(params string[] cells) => string.Join(",", cells.Select(Escape));

    private static string Escape(string cell) =>
        cell.IndexOfAny(['"', ',', '\n', '\r']) < 0
            ? cell
            : "\"" + cell.Replace("\"", "\"\"") + "\"";
}
