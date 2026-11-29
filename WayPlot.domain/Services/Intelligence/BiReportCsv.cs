using System.Globalization;
using WayPlot.domain.Contracts;

namespace WayPlot.domain.Services.Intelligence;

/// <summary>
/// Turns the figures the dashboard is already showing into a CSV file. Pure: it formats the snapshot
/// the service produced and never queries, so the file cannot disagree with the screen it came from.
/// One row per KPI card, chart value and ranked parcel, with the report caption above them.
/// </summary>
public static class BiReportCsv
{
    public const string Header = "Section,Title,Series,Item,Value";
    public const string DemandTitle = "Where buyers are inquiring";
    public const string DemandSeries = "Inquiries";

    public static string Build(BiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var rows = new List<string>
        {
            Header,
            Row("Report", snapshot.Caption, string.Empty, string.Empty, string.Empty)
        };

        foreach (var kpi in snapshot.Kpis)
            rows.Add(Row("KPI", kpi.Caption, string.Empty, kpi.Note, kpi.Value));

        foreach (var chart in snapshot.Charts)
        foreach (var series in chart.Series)
            for (var index = 0; index < chart.Categories.Count && index < series.Values.Count; index++)
                rows.Add(Row("Chart", chart.Title, series.Name, chart.Categories[index],
                    Value(series.Values[index], chart.IsMoney)));

        // The demand heat map keeps the snapshot's own order, which is the ranking the screen draws:
        // most inquiries first, then by parcel label. Nothing is re-sorted here.
        foreach (var point in snapshot.Heat)
            rows.Add(Row("Demand", DemandTitle, DemandSeries, point.Label, point.Inquiries.ToString()));

        return string.Join(Environment.NewLine, rows);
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
