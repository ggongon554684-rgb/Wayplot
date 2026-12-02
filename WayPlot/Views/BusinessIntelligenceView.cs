using System.ComponentModel;
using System.Text;
using WayPlot.domain.Contracts;
using WayPlot.domain.Services.Intelligence;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

/// <summary>
/// Tier B business intelligence: six KPI cards over the workspace charts, with one period and one agent
/// filter. Clicking a card, a bar, a pie slice or a month opens a table of the records behind it with
/// a short description. The view never queries and never decides access; it renders the snapshot
/// the presenter supplies.
/// </summary>
public partial class BusinessIntelligenceView : UserControl, IBusinessIntelligenceView, IScreenView
{
    private static readonly (BiPeriod Period, string Text)[] Periods =
    [
        (BiPeriod.Last30Days, "Last 30 days"),
        (BiPeriod.Last90Days, "Last 90 days"),
        (BiPeriod.Last12Months, "Last 12 months"),
        (BiPeriod.AllTime, "All time")
    ];

    private readonly ToolTip _toolTip = new();
    private readonly List<BiKpiCard> _kpiCards = [];
    private readonly List<Card> _chartCards = [];
    private Card? _heatCard;
    private InquiryHeatMap? _heatMap;
    private MapTileOptions _mapTiles = MapTileOptions.Default;
    private BusinessIntelligencePresenter? _presenter;
    private BiSnapshot? _snapshot;
    private bool _suppressFilterEvents;
    private int _kpiColumns;
    private int _chartColumns;

    public BusinessIntelligenceView()
    {
        InitializeComponent();
        ApplyTheme();
        WireEvents();
        _exportButton.Enabled = false;
        _toolTip.SetToolTip(_exportButton, "Wait for the dashboard to load.");
    }

    public string Title => "Business intelligence";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BusinessIntelligencePresenter? Presenter
    {
        set => _presenter = value;
    }

    protected override async void OnLoad(EventArgs e)
    {
        try
        {
            base.OnLoad(e);
            if (DesignMode || _presenter is null) return;
            await _presenter.LoadAsync();
        }
        catch (Exception)
        {
            if (!IsDisposed) ShowStatus("Could not load the dashboard. Try again.", true);
        }
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Canvas;
        _periodCombo.Font = Theme.Body;
        _agentCombo.Font = Theme.Body;
        _statusLabel.Font = Theme.Small;
        _statusLabel.ForeColor = Theme.TextMuted;
    }

    private void WireEvents()
    {
        _periodCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressFilterEvents || _presenter is null || _periodCombo.SelectedIndex < 0) return;
            var period = Periods[_periodCombo.SelectedIndex].Period;
            AsyncUiEvent.Run(this, () => _presenter.SetPeriodAsync(period),
                "Could not reload the dashboard for that period.");
        };

        _agentCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressFilterEvents || _presenter is null) return;
            var agentId = (_agentCombo.SelectedItem as AgentChoice)?.Id;
            AsyncUiEvent.Run(this, () => _presenter.SetAgentAsync(agentId),
                "Could not reload the dashboard for that agent.");
        };

        _refreshButton.Click += (_, _) =>
        {
            if (_presenter is null) return;
            AsyncUiEvent.Run(this, _presenter.ReloadAsync, "Could not reload the dashboard.");
        };

        _exportButton.Click += (_, _) => ExportReport();

        // The card grids reflow when the window crosses a breakpoint, not on every resize tick.
        Resize += (_, _) => ReflowDashboard();
    }

    // ---------------------------------------------------------------- binding

    public void ShowDashboard(BiSnapshot snapshot)
    {
        if (IsDisposed) return;
        _snapshot = snapshot;
        _exportButton.Enabled = true;
        _toolTip.SetToolTip(_exportButton, "Save the figures on this screen to a CSV file.");
        BindFilters(snapshot);
        RenderKpis(snapshot);
        RenderCharts(snapshot);
        ReflowDashboard(force: true);
        _statusLabel.ForeColor = Theme.TextMuted;
        _statusLabel.Text = snapshot.Caption;
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        _statusLabel.Text = text;
        _statusLabel.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private void BindFilters(BiSnapshot snapshot)
    {
        _suppressFilterEvents = true;
        try
        {
            var periodIndex = Array.FindIndex(Periods, item => item.Period == snapshot.Filter.Period);
            if (periodIndex < 0) periodIndex = 1;
            if (_periodCombo.Items.Count != Periods.Length)
            {
                _periodCombo.Items.Clear();
                foreach (var item in Periods) _periodCombo.Items.Add(item.Text);
            }
            _periodCombo.SelectedIndex = periodIndex;

            _agentCombo.Items.Clear();
            _agentCombo.Items.Add(new AgentChoice(null, "All agents"));
            foreach (var agent in snapshot.Agents)
                _agentCombo.Items.Add(new AgentChoice(agent.Id, agent.Name));

            var selected = 0;
            for (var index = 0; index < _agentCombo.Items.Count; index++)
                if (_agentCombo.Items[index] is AgentChoice choice && choice.Id == snapshot.Filter.AgentStaffId)
                    selected = index;
            _agentCombo.SelectedIndex = selected;
        }
        finally
        {
            _suppressFilterEvents = false;
        }
    }

    private bool _personal;

    private void RenderKpis(BiSnapshot snapshot)
    {
        foreach (var card in _kpiCards)
        {
            _kpiRow.Controls.Remove(card);
            card.Dispose();
        }
        _kpiCards.Clear();
        _kpiRow.Controls.Clear();

        for (var index = 0; index < snapshot.Kpis.Count; index++)
        {
            var kpi = snapshot.Kpis[index];
            var margin = new Padding(index == 0 ? 0 : Theme.SpaceXs, 0,
                index == snapshot.Kpis.Count - 1 ? 0 : Theme.SpaceXs, 0);
            var card = new BiKpiCard
            {
                Caption = kpi.Caption,
                Value = kpi.Value,
                Note = kpi.Note,
                Dock = DockStyle.Fill,
                Margin = margin,
                Tag = kpi.Key,
                AccessibleName = $"{kpi.Caption}: {kpi.Value}. {kpi.Note}"
            };
            var key = kpi.Key;
            card.Activated += (_, _) => OpenDrilldown(key, -1);
            _toolTip.SetToolTip(card, kpi.Description);
            _kpiRow.Controls.Add(card);
            _kpiCards.Add(card);
        }
    }

    private void RenderCharts(BiSnapshot snapshot)
    {
        foreach (Control control in _chartsHost.Controls.Cast<Control>().ToList())
        {
            _chartsHost.Controls.Remove(control);
            control.Dispose();
        }
        _chartCards.Clear();

        // The heat map is not a chart cell: it owns the full-width row under the chart grid.
        if (_heatCard is not null)
        {
            _content?.Controls.Remove(_heatCard);
            _heatCard.Dispose();
            _heatCard = null;
            _heatMap = null;
        }

        for (var index = 0; index < snapshot.Charts.Count; index++)
        {
            var sourceChart = snapshot.Charts[index];
            var chart = ChartForDisplay(sourceChart);
            var card = new Card
            {
                Title = chart.Title,
                Dock = DockStyle.Fill,
                Margin = new Padding(Theme.SpaceXs, Theme.SpaceXs, Theme.SpaceXs, Theme.SpaceXs),
                Tag = chart.Key
            };
            var control = new BiChartControl
            {
                Chart = chart,
                IsPieChart = chart.Key == "service-cases",
                Dock = DockStyle.Fill,
                AccessibleName = chart.Title
            };
            var key = chart.Key;
            control.CategoryClicked += (_, categoryIndex) => OpenDrilldown(key, categoryIndex);
            card.Content.Controls.Add(control);
            _chartsHost.Controls.Add(card);
            _chartCards.Add(card);
        }

        // Demand by region: a real map of the whole area the plotted regions span, under the bubbles.
        if (snapshot.Heat.Count > 0 && _content is not null)
        {
            var heatMap = new InquiryHeatMap
            {
                Points = snapshot.Heat,
                Tiles = _mapTiles,
                Dock = DockStyle.Fill,
                AccessibleName = "Inquiries by region"
            };
            var rankList = new HeatRankList
            {
                Points = snapshot.Heat,
                Dock = DockStyle.Fill
            };
            var heatHost = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Theme.Surface,
                Margin = Padding.Empty
            };
            heatHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            heatHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            heatHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            heatHost.Controls.Add(heatMap, 0, 0);
            heatHost.Controls.Add(rankList, 1, 0);

            var heatCard = new Card
            {
                Title = "Inquiries by region",
                Dock = DockStyle.Fill,
                Margin = new Padding(Theme.SpaceXs, Theme.SpaceXs, Theme.SpaceXs, Theme.SpaceXs)
            };
            heatCard.Content.Controls.Add(heatHost);
            _content.Controls.Add(heatCard, 0, 3);
            _heatCard = heatCard;
            _heatMap = heatMap;
        }
    }

    private static BiChart ChartForDisplay(BiChart chart)
    {
        if (chart.Key != "service-cases" || chart.Kind != BiChartKind.StackedColumn)
            return chart;

        var counts = chart.Categories
            .Select((_, index) => chart.Series.Sum(series =>
                index < series.Values.Count ? series.Values[index] : 0))
            .ToList();
        return chart with
        {
            Kind = BiChartKind.Donut,
            Series = [new BiSeries("Cases", counts)]
        };
    }

    /// <summary>Opens one lead's file. Null when the workspace has no parcel map to host it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? OpenLeadRequested { get; set; }

    /// <summary>Opens one deal on the deals screen. Null when the workspace has no deals module.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? OpenDealRequested { get; set; }

    /// <summary>The same tile provider the parcel map uses, so the two maps agree.</summary>
    public void ConfigureMapTiles(MapTileOptions options)
    {
        _mapTiles = options ?? MapTileOptions.Default;
        if (_heatMap is not null)
            _heatMap.Tiles = _mapTiles;
    }

    // ---------------------------------------------------------------- layout

    /// <summary>
    /// Reflows the dashboard for the current width: six KPI cards in one row on a wide window and
    /// three by two at the 1100 px minimum, and two chart columns below 1500 px so no chart is
    /// squeezed. Row heights are set explicitly because the page content is docked Top with
    /// AutoSize; the page itself scrolls, so nothing is clipped at the minimum window.
    /// </summary>
    private void ReflowDashboard(bool force = false)
    {
        if (_page is null || _content is null) return;

        // Two layouts only. The shell's sidebar leaves this view about 765 px in the 1100 px minimum
        // window, so a narrower view cannot happen and needs no third breakpoint.
        var wide = Width >= LogicalToDeviceUnits(1200);
        var kpiColumns = wide ? 6 : 3;
        var chartColumns = wide ? 3 : 2;
        if (!force && kpiColumns == _kpiColumns && chartColumns == _chartColumns) return;
        _kpiColumns = kpiColumns;
        _chartColumns = chartColumns;

        var kpiRows = Math.Max(1, (int)Math.Ceiling(Math.Max(1, _kpiCards.Count) / (double)kpiColumns));
        var serviceCasesIndex = _chartCards.FindIndex(card =>
            string.Equals(card.Tag as string, "service-cases", StringComparison.Ordinal));
        var standardChartCount = _chartCards.Count - (serviceCasesIndex < 0 ? 0 : 1);
        var chartRows = serviceCasesIndex < 0
            ? Math.Max(1, (int)Math.Ceiling(Math.Max(1, standardChartCount) / (double)chartColumns))
            : Math.Max(1, (int)Math.Ceiling(standardChartCount / (double)chartColumns) + 1);
        var serviceCasesRow = serviceCasesIndex < 0 ? -1 : chartRows - 1;

        ApplyGrid(_kpiRow, kpiColumns, kpiRows);
        ApplyGrid(_chartsHost, chartColumns, chartRows);

        for (var index = 0; index < _kpiCards.Count; index++)
            _kpiRow.SetCellPosition(_kpiCards[index],
                new TableLayoutPanelCellPosition(index % kpiColumns, index / kpiColumns));
        var standardIndex = 0;
        for (var index = 0; index < _chartCards.Count; index++)
        {
            if (index == serviceCasesIndex) continue;
            _chartsHost.SetCellPosition(_chartCards[index],
                new TableLayoutPanelCellPosition(standardIndex % chartColumns, standardIndex / chartColumns));
            standardIndex++;
        }
        if (serviceCasesIndex >= 0)
        {
            _chartsHost.SetCellPosition(_chartCards[serviceCasesIndex],
                new TableLayoutPanelCellPosition(0, serviceCasesRow));
            _chartsHost.SetColumnSpan(_chartCards[serviceCasesIndex], chartColumns);
        }

        _content.SuspendLayout();
        _content.RowStyles[1].SizeType = SizeType.Absolute;
        _content.RowStyles[1].Height = kpiRows * LogicalToDeviceUnits(116);
        var standardChartHeight = LogicalToDeviceUnits(chartColumns == 1 ? 300 : 280);
        var enlargedChartHeight = LogicalToDeviceUnits(420);
        var chartRowHeights = Enumerable.Repeat(standardChartHeight, chartRows).ToArray();
        if (serviceCasesRow >= 0)
            chartRowHeights[serviceCasesRow] = enlargedChartHeight;
        for (var row = 0; row < chartRows; row++)
        {
            _chartsHost.RowStyles[row].SizeType = SizeType.Absolute;
            _chartsHost.RowStyles[row].Height = chartRowHeights[row];
        }
        _content.RowStyles[2].SizeType = SizeType.Absolute;
        _content.RowStyles[2].Height = chartRowHeights.Sum();
        // The map takes the whole bottom row, tall enough to read the city around the parcels.
        _content.RowStyles[3].SizeType = SizeType.Absolute;
        _content.RowStyles[3].Height = LogicalToDeviceUnits(wide ? 460 : 380);
        _content.ResumeLayout();
        _content.PerformLayout();
        _page.PerformLayout();
    }

    /// <summary>Rebuilds one card grid for a given column and row count, all cells equal.</summary>
    private static void ApplyGrid(TableLayoutPanel grid, int columns, int rows)
    {
        grid.SuspendLayout();
        grid.ColumnCount = columns;
        grid.RowCount = rows;
        grid.ColumnStyles.Clear();
        grid.RowStyles.Clear();
        for (var index = 0; index < columns; index++)
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        for (var index = 0; index < rows; index++)
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
        grid.ResumeLayout();
    }

    /// <summary>
    /// Saves the figures on this screen as they are shown. The rows come from the snapshot the
    /// presenter supplied, so no number is recomputed for the file.
    /// </summary>
    private void ExportReport()
    {
        if (_snapshot is not { } snapshot)
        {
            ShowStatus("There are no figures to export yet.", true);
            return;
        }

        using var picker = new SaveFileDialog
        {
            AddExtension = true,
            DefaultExt = "csv",
            FileName = "business-intelligence.csv",
            Filter = "CSV files (*.csv)|*.csv",
            Title = "Save business intelligence report"
        };
        if (picker.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            File.WriteAllText(picker.FileName, BiReportCsv.Build(snapshot), new UTF8Encoding(true));
            ShowStatus($"Report saved to {Path.GetFileName(picker.FileName)}.", false);
        }
        catch (IOException)
        {
            ShowStatus("Could not save the report file.", true);
        }
        catch (UnauthorizedAccessException)
        {
            ShowStatus("You do not have permission to save the report file.", true);
        }
    }

    private void OpenDrilldown(string key, int categoryIndex)
    {
        var drilldown = _presenter?.Drilldown(key, categoryIndex);
        if (drilldown is null) return;

        using var dialog = new BiDrilldownDialog();
        dialog.LoadDrilldown(drilldown, CanOpenRecord);
        dialog.ShowDialog(FindForm());

        // The table closes on a row click, then the record opens on its own screen.
        if (dialog.RequestedRecord is { } record)
            OpenRecord(record);
    }

    /// <summary>
    /// A row can be opened only when this role's workspace includes the screen that owns it, so the
    /// hand-off is wired (or left null) by whoever created the view.
    /// </summary>
    private bool CanOpenRecord(BiDrillRow row) => row.RecordId is not null && row.RecordKind switch
    {
        BiRecordKind.Lead => OpenLeadRequested is not null,
        BiRecordKind.Deal => OpenDealRequested is not null,
        _ => false
    };

    private void OpenRecord(BiDrillRow row)
    {
        if (row.RecordId is not { } id) return;
        switch (row.RecordKind)
        {
            case BiRecordKind.Lead:
                OpenLeadRequested?.Invoke(id);
                break;
            case BiRecordKind.Deal:
                OpenDealRequested?.Invoke(id);
                break;
        }
    }

    /// <summary>One combo entry. A null id means "All agents".</summary>
    /// <summary>
    /// My performance: the same dashboard narrowed to the signed-in Agent. There is nothing to choose in
    /// an agent filter and nobody to rank, so the filter is hidden here and the calculator drops the
    /// "Top agents" chart (it is still shown to a Tenant Admin or Branch Manager).
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Personal
    {
        set
        {
            _personal = value;
            _agentLabel.Visible = !value;
            _agentCombo.Visible = !value;
        }
    }

    private sealed record AgentChoice(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
