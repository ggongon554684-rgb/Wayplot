using WayPlot.domain.Common;

namespace WayPlot.domain.Contracts;

/// <summary>The date window the dashboard is filtered to.</summary>
public enum BiPeriod { Last30Days, Last90Days, Last12Months, AllTime }

/// <summary>One dashboard filter selection. No tenant, branch or role is supplied by the screen.</summary>
public sealed record BiFilter(BiPeriod Period, Guid? AgentStaffId)
{
    public static readonly BiFilter Default = new(BiPeriod.Last90Days, null);
}

/// <summary>An agent the dashboard can be filtered to. Agents come from the tenant's own Staff table.</summary>
public sealed record BiAgent(Guid Id, string Name);

public enum BiChartKind { Line, Column, StackedColumn, Donut, Funnel, HorizontalBar }

/// <summary>One KPI card. Value is already formatted; the caption sits left, the value right.</summary>
public sealed record BiKpi(string Key, string Caption, string Value, string Note, string Description);

/// <summary>One named series. Values line up with the chart's Categories by index.</summary>
public sealed record BiSeries(string Name, IReadOnlyList<decimal> Values);

/// <summary>One dashboard chart. Keys are stable so a chart click can open its drilldown.</summary>
public sealed record BiChart(
    string Key,
    string Title,
    string Subtitle,
    BiChartKind Kind,
    IReadOnlyList<string> Categories,
    IReadOnlyList<BiSeries> Series,
    bool IsMoney)
{
    public bool IsEmpty => Categories.Count == 0 || Series.Count == 0
        || Series.All(series => series.Values.All(value => value == 0));
}

/// <summary>A drilldown table column. Numeric columns are right-aligned by the dialog.</summary>
public sealed record BiColumn(string Name, bool IsNumeric);

/// <summary>The record a drilldown row stands for, so a row click can open that record's screen.</summary>
public enum BiRecordKind { None, Lead, Deal, Contact }

/// <summary>
/// One drilldown row. CategoryIndex links the row to the chart category (month, status, source,
/// stage, agent) that was clicked; -1 means the row belongs to a KPI card. RecordKind and RecordId
/// name the single record the row was built from, when there is a screen to open it on.
/// </summary>
public sealed record BiDrillRow(
    IReadOnlyList<string> Cells,
    int CategoryIndex = -1,
    BiRecordKind RecordKind = BiRecordKind.None,
    Guid? RecordId = null,
    string? DetailText = null)
{
    public bool HasRecord => RecordKind is not BiRecordKind.None && RecordId is not null;
}

/// <summary>The table and explanation behind one KPI card or one chart category.</summary>
public sealed record BiDrilldown(
    string Key,
    string Title,
    string Description,
    IReadOnlyList<BiColumn> Columns,
    IReadOnlyList<BiDrillRow> Rows,
    string? TotalLabel = null,
    string? TotalValue = null);

/// <summary>
/// One parcel's demand in the selected period: how many inquiries (leads) landed on it, and where
/// it is on the map. A parcel with no coordinates still appears in the ranked list.
/// </summary>
public sealed record BiHeatPoint(string Label, int Inquiries, double? Latitude, double? Longitude);

/// <summary>Everything one dashbord load produces. The view formats nothing and queries nothing.</summary>
public sealed record BiSnapshot(
    BiFilter Filter,
    string Caption,
    IReadOnlyList<BiAgent> Agents,
    IReadOnlyList<BiKpi> Kpis,
    IReadOnlyList<BiChart> Charts,
    IReadOnlyList<BiDrilldown> Drilldowns,
    IReadOnlyList<BiHeatPoint> Heat)
{
    public BiDrilldown? Find(string key) =>
        Drilldowns.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));
}
