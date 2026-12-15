using System.ComponentModel;
using System.Text;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.Presenters.Shared.BusinessIntelligence;
using WayPlot.UI.Controls;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.UI.Maps;

namespace WayPlot.Views.Shared.BusinessIntelligence;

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
    private bool _filterActionsWrapped;
    private bool _refreshingFilterCard;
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

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        RefreshFilterCard();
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
        _branchCombo.Font = Theme.Body;
        _agentCombo.Font = Theme.Body;
        _statusLabel.Font = Theme.Small;
        _statusLabel.ForeColor = Theme.TextMuted;
    }

    private void WireEvents()
    {
        _periodCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressFilterEvents || _presenter is null || _periodCombo.SelectedIndex < 0) return;
            // A preset and a custom window are exclusive: choosing a preset turns the window off.
            if (_customCheck.Checked) SetCustomChecked(false);
            var period = Periods[_periodCombo.SelectedIndex].Period;
            AsyncUiEvent.Run(this, () => _presenter.SetPeriodAsync(period),
                "Could not reload the dashboard for that period.");
        };

        _customCheck.CheckedChanged += (_, _) =>
        {
            _fromPicker.Enabled = _customCheck.Checked;
            _toPicker.Enabled = _customCheck.Checked;
            if (_customCheck.Checked) WidenSingleDayWindow();
            if (_suppressFilterEvents || _presenter is null) return;
            AsyncUiEvent.Run(this, ApplyDateFilterAsync,
                "Could not reload the dashboard for that date range.");
        };
        _fromPicker.ValueChanged += (_, _) => DatePicked();
        _toPicker.ValueChanged += (_, _) => DatePicked();

        _branchCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressFilterEvents || _presenter is null) return;
            var branchId = (_branchCombo.SelectedItem as BranchChoice)?.Id;
            AsyncUiEvent.Run(this, () => _presenter.SetBranchAsync(branchId),
                "Could not reload the dashboard for that branch.");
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
        RefreshFilterCard();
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
            var custom = snapshot.Filter.Period == BiPeriod.Custom;
            var periodIndex = Array.FindIndex(Periods, item => item.Period == snapshot.Filter.Period);
            if (periodIndex < 0) periodIndex = 1;
            if (_periodCombo.Items.Count != Periods.Length)
            {
                _periodCombo.Items.Clear();
                foreach (var item in Periods) _periodCombo.Items.Add(item.Text);
            }
            // A custom window has no preset selected, so the combo shows no choice rather than a
            // preset the numbers below do not follow.
            _periodCombo.SelectedIndex = custom ? -1 : periodIndex;
            _customCheck.Checked = custom;
            if (custom)
            {
                _fromPicker.Value = snapshot.Filter.FromUtc?.ToLocalTime().Date ?? DateTime.Today.AddDays(-30);
                _toPicker.Value = snapshot.Filter.ToUtc?.ToLocalTime().Date ?? DateTime.Today;
            }

            var showBranches = !_personal && snapshot.Branches.Count > 0;
            _branchLabel.Visible = showBranches;
            _branchCombo.Visible = showBranches;
            if (showBranches)
            {
                _branchCombo.Items.Clear();
                _branchCombo.Items.Add(new BranchChoice(null, "All branches (Roll-up)"));
                foreach (var branch in snapshot.Branches)
                    _branchCombo.Items.Add(new BranchChoice(branch.Id, branch.Name));

                var selectedBranch = 0;
                for (var index = 0; index < _branchCombo.Items.Count; index++)
                    if (_branchCombo.Items[index] is BranchChoice choice && choice.Id == snapshot.Filter.BranchId)
                        selectedBranch = index;
                _branchCombo.SelectedIndex = selectedBranch;
            }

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
                Dock = DockStyle.Fill,
                AccessibleName = chart.Title
            };
            var key = chart.Key;
            control.CategoryClicked += (_, categoryIndex) => OpenDrilldown(key, categoryIndex);
            // A click on the chart itself, or Enter on it, opens the enlarged view with every row.
            control.Activated += (_, _) => OpenChartDetail(key);
            _toolTip.SetToolTip(control,
                "Click a bar or slice for its records. Click the background, or press Enter, for the enlarged table.");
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

    /// <summary>
    /// Starts a campaign from the selected row. Null when the workspace has no Campaigns screen, so
    /// the button is not offered at all.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<BiCampaignSeed>? CreateCampaignRequested { get; set; }

    /// <summary>
    /// True when this role may draft a campaign: the same TenantAccessPolicy rule the campaign
    /// service checks (CanOperationalWork). A Tenant Admin only reviews campaigns, so the dashboard
    /// hides "Create campaign from this" instead of offering a button that is then refused.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanCreateCampaign { get; set; }

    /// <summary>The hand-off is offered only when the screen exists and the role may use it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool OffersCreateCampaign =>
        BusinessIntelligencePresenter.CanOfferCreateCampaign(
            CreateCampaignRequested is not null, CanCreateCampaign);

    /// <summary>The same tile provider the parcel map uses, so the two maps agree.</summary>
    public void ConfigureMapTiles(MapTileOptions options)
    {
        _mapTiles = options ?? MapTileOptions.Default;
        if (_heatMap is not null)
            _heatMap.Tiles = _mapTiles;
    }

    // ---------------------------------------------------------------- layout

    /// <summary>
    /// Keeps the filter card as tall as its contents. The filters wrap inside the row, and the two
    /// buttons move to a second row when the window is too narrow to hold them beside the filters,
    /// so nothing is cut off at the 1100 px minimum window. The height is measured from the
    /// controls on every pass, never copied from an earlier one.
    /// </summary>
    public void RefreshFilterCard()
    {
        if (_refreshingFilterCard || IsDisposed || _filterCard is null || _content is null) return;
        _refreshingFilterCard = true;
        try
        {
            var dpi = DeviceDpi > 0 ? DeviceDpi : 96;
            var available = _filterCard.Content.ClientSize.Width - _filterCard.Content.Padding.Horizontal;
            if (available <= 0) return;

            var filtersWidth = FilterCardLayout.Width(_filterRow);
            var actionsWidth = FilterCardLayout.Width(_actionRow);
            var wrapped = filtersWidth + actionsWidth > available;
            if (wrapped != _filterActionsWrapped)
            {
                _filterActionsWrapped = wrapped;
                FilterCardLayout.PlaceActions(_filterBody, _actionRow, wrapped, 2);
            }

            _filterRow.Width = wrapped
                ? Math.Max(FilterCardLayout.Scale(160, dpi), available)
                : filtersWidth;
            _actionRow.Width = wrapped ? available : actionsWidth;

            foreach (Control child in _filterRow.Controls)
                FilterCardLayout.ApplyLogicalHeight(child, dpi);
            foreach (Control child in _actionRow.Controls)
                FilterCardLayout.ApplyLogicalHeight(child, dpi);
            _filterRow.PerformLayout();
            _actionRow.PerformLayout();
            FilterCardLayout.ApplyFlowHeight(_filterRow);
            FilterCardLayout.ApplyFlowHeight(_actionRow);

            var filtersHeight = FilterCardLayout.FlowHeight(_filterRow);
            var actionsHeight = FilterCardLayout.FlowHeight(_actionRow);
            var contentDevice = wrapped
                ? filtersHeight + actionsHeight
                : Math.Max(filtersHeight, actionsHeight);
            var paddingLogical = FilterCardLayout.ToLogical(_filterCard.Padding.Top, dpi);
            var margin = _filterCard.Margin.Vertical;
            var measured = FilterCardLayout.Measure(
                FilterCardLayout.ToLogical(contentDevice, dpi), paddingLogical, dpi, margin);

            if (Math.Abs(_filterBody.Height - measured.ContentHeight) > 0.5f)
                _filterBody.Height = measured.ContentHeight;
            _content.RowStyles[0].SizeType = SizeType.Absolute;
            if (Math.Abs(_content.RowStyles[0].Height - measured.CardHeight) > 0.5f)
                _content.RowStyles[0].Height = measured.CardHeight;
        }
        finally
        {
            _refreshingFilterCard = false;
        }
    }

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
        var chartRows = Math.Max(1, (int)Math.Ceiling(Math.Max(1, _chartCards.Count) / (double)chartColumns));

        ApplyGrid(_kpiRow, kpiColumns, kpiRows);
        ApplyGrid(_chartsHost, chartColumns, chartRows);

        for (var index = 0; index < _kpiCards.Count; index++)
            _kpiRow.SetCellPosition(_kpiCards[index],
                new TableLayoutPanelCellPosition(index % kpiColumns, index / kpiColumns));
        // Every chart takes one equal cell. Customer satisfaction used to own a full-width row twice
        // the height of the others, which drew a ring bigger than its legend with half the card empty.
        for (var index = 0; index < _chartCards.Count; index++)
        {
            _chartsHost.SetColumnSpan(_chartCards[index], 1);
            _chartsHost.SetCellPosition(_chartCards[index],
                new TableLayoutPanelCellPosition(index % chartColumns, index / chartColumns));
        }

        _content.SuspendLayout();
        _content.RowStyles[1].SizeType = SizeType.Absolute;
        _content.RowStyles[1].Height = kpiRows * LogicalToDeviceUnits(116);
        var chartHeight = LogicalToDeviceUnits(chartColumns == 1 ? 300 : 280);
        for (var row = 0; row < chartRows; row++)
        {
            _chartsHost.RowStyles[row].SizeType = SizeType.Absolute;
            _chartsHost.RowStyles[row].Height = chartHeight;
        }
        _content.RowStyles[2].SizeType = SizeType.Absolute;
        _content.RowStyles[2].Height = chartRows * chartHeight;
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

    /// <summary>
    /// The enlarged view: the same chart drawn large, every row behind it, and the plain-English
    /// explanation of the row the reader selects.
    /// </summary>
    private void OpenChartDetail(string key)
    {
        if (_snapshot is not { } snapshot) return;
        var drilldown = _presenter?.Drilldown(key, -1);
        var source = snapshot.Charts.FirstOrDefault(chart => chart.Key == key);
        if (drilldown is null || source is null) return;

        using var dialog = new BiChartDetailDialog();
        dialog.ShowChart(ChartForDisplay(source), drilldown,
            row => BusinessIntelligencePresenter.DescribeRow(drilldown, row),
            canOpen: null, canCreateCampaign: OffersCreateCampaign);
        dialog.ShowDialog(FindForm());
        // The enlarged view offers the same two hand-offs as the table: open the record, or start a
        // campaign from the row the reader is looking at.
        if (dialog.RequestedCampaign is { } seed)
            CreateCampaignRequested?.Invoke(seed);
        else if (dialog.RequestedRecord is { } record)
            OpenRecord(record);
    }

    /// <summary>
    /// A custom window keeps its last dates, and its first default is today alone, which made every
    /// chart read "No data for this filter". A one-day window opens as the last 30 days instead; the
    /// reader still picks the exact dates afterwards.
    /// </summary>
    private void WidenSingleDayWindow()
    {
        if (_fromPicker.Value.Date != _toPicker.Value.Date) return;
        _suppressFilterEvents = true;
        try { _fromPicker.Value = _toPicker.Value.Date.AddDays(-29); }
        finally { _suppressFilterEvents = false; }
    }

    /// <summary>Applies whichever date filter is on: the custom window, or the chosen preset.</summary>
    private Task ApplyDateFilterAsync()
    {
        if (_presenter is null) return Task.CompletedTask;
        if (!_customCheck.Checked)
        {
            var period = Periods[Math.Max(0, _periodCombo.SelectedIndex)].Period;
            return _presenter.SetPeriodAsync(period);
        }

        var from = _fromPicker.Value.Date;
        var to = _toPicker.Value.Date;
        if (to < from)
        {
            // Never send a backwards window: the end follows the start instead.
            _suppressFilterEvents = true;
            try { _toPicker.Value = from; }
            finally { _suppressFilterEvents = false; }
            to = from;
        }
        return _presenter.SetCustomRangeAsync(from, to);
    }

    private void DatePicked()
    {
        if (_suppressFilterEvents || !_customCheck.Checked || _presenter is null) return;
        AsyncUiEvent.Run(this, ApplyDateFilterAsync,
            "Could not reload the dashboard for that date range.");
    }

    /// <summary>Changes the custom checkbox without starting a second load.</summary>
    private void SetCustomChecked(bool value)
    {
        _suppressFilterEvents = true;
        try { _customCheck.Checked = value; }
        finally { _suppressFilterEvents = false; }
        _fromPicker.Enabled = value;
        _toPicker.Enabled = value;
    }

    private void OpenDrilldown(string key, int categoryIndex)
    {
        var drilldown = _presenter?.Drilldown(key, categoryIndex);
        if (drilldown is null) return;

        using var dialog = new BiDrilldownDialog();
        dialog.LoadDrilldown(drilldown, CanOpenRecord,
            row => BusinessIntelligencePresenter.DescribeRow(drilldown, row),
            OffersCreateCampaign);
        dialog.ShowDialog(FindForm());

        // Double-click or Enter opens the record; the campaign button hands the card and the row
        // to the Campaigns screen instead. Single-clicking a row stays in the dialog for analysis.
        if (dialog.RequestedCampaign is { } seed)
            CreateCampaignRequested?.Invoke(seed);
        else if (dialog.RequestedRecord is { } record)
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
            if (value)
            {
                _branchLabel.Visible = false;
                _branchCombo.Visible = false;
            }
            RefreshFilterCard();
        }
    }

    private sealed record BranchChoice(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record AgentChoice(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
