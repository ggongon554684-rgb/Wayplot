using System.ComponentModel;
using System.Drawing.Drawing2D;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.Presenters.Shared.MainTransaction;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;
using WayPlot.Views.Admin.BusinessIntelligence;
using WayPlot.Views.Admin.MainTransaction;

namespace WayPlot.Views.Shared.MainTransaction;

/// <summary>
/// Active pipeline summary. Provider-ordered stage cards replace the old flat grid and chip row;
/// every count is derived from the board the presenter already received.
/// </summary>
public partial class PipelineSummaryView : UserControl, IPipelineSummaryView, IScreenView
{
    private const string DefaultSubtitle =
        "Where every lead stands. Select a lead and press Enter to open its contact.";

    /// <summary>The temperature choices, in the order the filter lists them. Index 0 is every band.</summary>
    private static readonly LeadTemperature?[] TemperatureChoices =
        [null, LeadTemperature.Cold, LeadTemperature.Warm, LeadTemperature.Hot];

    private readonly ToolTip _tooltip;
    private readonly BentoGrid _stageGrid = new();
    private readonly List<Control> _extensionControls = [];
    private readonly List<ResolvedTile> _extensionTiles = [];
    private readonly List<ResolvedBadge> _badges = [];
    private readonly HashSet<string> _expandedStages = new(StringComparer.Ordinal);
    private readonly List<Control> _leadRows = [];

    private PipelineSummaryPresenter? _presenter;
    private PipelineBoardDto? _board;
    private IReadOnlyList<PipelineStageGroup> _groups = Array.Empty<PipelineStageGroup>();
    private bool _onLoadFired;
    private bool _initialLoadStarted;
    private bool _refreshingFilterCard;
    private bool _filterActionsWrapped;
    private bool _sizingStageCard;
    private int _filterLoading;

    public PipelineSummaryView()
    {
        InitializeComponent();
        components ??= new Container();
        _tooltip = new ToolTip(components);
        ApplyTheme();
        ConfigureInputWidths();
        ConfigureStageArea();
        // Filled before the change handlers are attached, so showing the default band does not reload.
        cboTemperature.Items.AddRange(["Any temperature", "Cold", "Warm", "Hot"]);
        cboTemperature.SelectedIndex = 0;

        filterBody.Layout += (_, _) => RefreshFilterCard();
        filterBody.SizeChanged += (_, _) => RefreshFilterCard();
        pnlFilters.Layout += (_, _) => RefreshFilterCard();
        headerButtons.Layout += (_, _) => RefreshFilterCard();
        headerButtons.SizeChanged += (_, _) => RefreshFilterCard();
        SizeChanged += (_, _) => RefreshFilterCard();
        VisibleChanged += (_, _) => RefreshFilterCard();
        HandleCreated += (_, _) => RefreshFilterCard();
        FilterCardLayout.WatchVisibleChanges(pnlFilters, RefreshFilterCard);
        FilterCardLayout.WatchVisibleChanges(headerButtons, RefreshFilterCard);

        btnRefresh.Click += (_, _) => AsyncUiEvent.Run(
            this, () => RunWithBusyState(ReloadAsync), "Could not refresh the pipeline summary. Try again.");
        btnConfigureStages.Click += (_, _) => AsyncUiEvent.Run(
            this, ConfigureStagesAsync, "Could not open pipeline stage settings. Reload and try again.");
        btnScoringRules.Click += (_, _) => AsyncUiEvent.Run(
            this, EditScoringRulesAsync, "Could not open the lead scoring rules. Reload and try again.");
        chkClosed.CheckedChanged += (_, _) =>
        {
            if (_board is not null)
            {
                BuildTiles();
                BuildStageCards();
            }
            AsyncUiEvent.Run(this, () => RunWithBusyState(ReloadAsync),
                "Could not refresh the pipeline summary. Try again.");
        };
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            AsyncUiEvent.Run(this, () => RunWithBusyState(ReloadAsync), "Could not search the pipeline. Try again.");
        };
        cboParcel.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not filter the pipeline. Try again.");
        cboBranch.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not filter the pipeline. Try again.");
        cboAgent.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not filter the pipeline. Try again.");
        cboTemperature.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not filter the pipeline. Try again.");
        chkHotFirst.CheckedChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not reorder the pipeline. Try again.");

        ApplyRoleActions();
        ApplyExtensionSlots();
        SetRefreshBusy(false);
        listOverlay.SetEmpty(PipelineSummaryState.EmptyMessage(false));
    }

    public string Title => "Pipeline summary";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowContactRequested { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PipelineSummaryPresenter? Presenter
    {
        get => _presenter;
        set
        {
            _presenter = value;
            if (value is not null)
            {
                ApplyRoleActions();
                ApplyExtensionSlots();
            }
            // OnLoad can run before the presenter is handed over; start the one-time load either way.
            if (_onLoadFired && value is not null)
                _ = RunUiAsync(EnsureInitialLoadAsync);
        }
    }

    /// <summary>The one boolean the view uses instead of a role literal for the agent filter.</summary>
    public bool IsAgentFilterable(StaffListItem staff) =>
        _presenter?.IsAgentFilterable(staff) ?? PipelineSummaryPresenter.IsAgentFilterableRole(staff.Role);

    protected override async void OnLoad(EventArgs e)
    {
        _onLoadFired = true;
        try
        {
            base.OnLoad(e);
            ApplyRoleActions();
            ApplyExtensionSlots();
            if (!DesignMode)
                await RunUiAsync(EnsureInitialLoadAsync);
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineSummaryView.OnLoad", ex);
            if (!IsDisposed) ShowError("The pipeline summary could not be loaded. Try again.");
        }
        finally
        {
            if (!IsDisposed && listOverlay.State == ViewState.Loading)
                ShowError("The pipeline summary could not be loaded. Try again.");
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        RefreshFilterCard();
    }

    /// <summary>
    /// Keeps the two action buttons on the filter row while they fit and on a second AutoSize row
    /// when they do not. Card height is measured from the controls on every pass, independent of
    /// when the host gives this view its final width or handle.
    /// </summary>
    public void RefreshFilterCard()
    {
        if (_refreshingFilterCard || IsDisposed) return;
        _refreshingFilterCard = true;
        try
        {
            var dpi = DeviceDpi > 0 ? DeviceDpi : 96;
            var available = filterBody.ClientSize.Width > 0
                ? filterBody.ClientSize.Width
                : Math.Max(0, filterCard.ClientSize.Width - filterCard.Padding.Horizontal);
            if (available <= 0) return;
            var filtersWidth = FilterCardLayout.Width(pnlFilters);
            var actionsWidth = FilterCardLayout.Width(headerButtons);
            var wrapped = filtersWidth + actionsWidth > available;
            if (wrapped != _filterActionsWrapped)
            {
                _filterActionsWrapped = wrapped;
                FilterCardLayout.PlaceActions(filterBody, headerButtons, wrapped, 2);
            }

            pnlFilters.Width = wrapped
                ? Math.Max(FilterCardLayout.Scale(160, dpi),
                    available - FilterCardLayout.Scale(Theme.SpaceMd, dpi))
                : filtersWidth;
            headerButtons.Width = wrapped ? available : actionsWidth;

            // Every visible filter child gets its full logical height at the current DPI. The
            // flow panels then measure their wrapped rows from the positions those children take.
            foreach (Control child in pnlFilters.Controls)
                FilterCardLayout.ApplyLogicalHeight(child, dpi);
            foreach (Control child in headerButtons.Controls)
                FilterCardLayout.ApplyLogicalHeight(child, dpi);
            pnlFilters.PerformLayout();
            headerButtons.PerformLayout();
            FilterCardLayout.ApplyFlowHeight(pnlFilters);
            FilterCardLayout.ApplyFlowHeight(headerButtons);

            var filtersHeight = FilterCardLayout.FlowHeight(pnlFilters);
            var actionsHeight = FilterCardLayout.FlowHeight(headerButtons);
            var contentDevice = wrapped ? filtersHeight + actionsHeight : Math.Max(filtersHeight, actionsHeight);
            var paddingLogical = FilterCardLayout.ToLogical(filterCard.Padding.Top, dpi);
            var margin = filterCard.Margin.Vertical;
            var measured = FilterCardLayout.Measure(
                FilterCardLayout.ToLogical(contentDevice, dpi), paddingLogical, dpi, margin);
            if (Math.Abs(filterBody.Height - measured.ContentHeight) > 0.5f)
                filterBody.Height = measured.ContentHeight;
            filterBody.PerformLayout();
            root.RowStyles[0].SizeType = SizeType.Absolute;
            if (Math.Abs(root.RowStyles[0].Height - measured.CardHeight) > 0.5f)
                root.RowStyles[0].Height = measured.CardHeight;
            // The card is docked inside the row minus its margin, so it is that much shorter.
            var cardHeight = Math.Max(0, measured.CardHeight - margin);
            if (Math.Abs(filterCard.Height - cardHeight) > 0.5f)
                filterCard.Height = cardHeight;
            pnlFilters.PerformLayout();
            headerButtons.PerformLayout();
        }
        finally
        {
            _refreshingFilterCard = false;
        }
    }

    private void SyncStageCardSize(Card card, TableLayoutPanel host)
    {
        if (_sizingStageCard || host.Height <= 0) return;
        _sizingStageCard = true;
        try
        {
            if (card.Content.Height != host.Height) card.Content.Height = host.Height;
            var height = host.Height + card.Padding.Vertical;
            if (card.Height != height) card.Height = height;
        }
        finally
        {
            _sizingStageCard = false;
        }
    }

    private async Task RunUiAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineSummaryView.RunUiAsync", ex);
            if (!IsDisposed) ShowError("The action could not be completed. Try again.");
        }
    }

    private async Task EnsureInitialLoadAsync()
    {
        if (_initialLoadStarted || _presenter is null || DesignMode || IsDisposed) return;
        _initialLoadStarted = true;
        await LoadFiltersAsync();
        await RunWithBusyState(ReloadAsync);
    }

    private void ApplyTheme()
    {
        // Only cards are white: the page, scroll host and layout panels are Canvas.
        BackColor = Theme.Canvas;
        root.BackColor = Theme.Canvas;
        filterCard.BackColor = Theme.Surface;
        filterBody.BackColor = Theme.Surface;
        pnlFilters.BackColor = Theme.Surface;
        headerButtons.BackColor = Theme.Surface;
        tileGrid.BackColor = Theme.Canvas;
        listOverlay.BackColor = Theme.Canvas;
        stageHost.BackColor = Theme.Canvas;
        stageHeader.BackColor = Theme.Canvas;
        stageScroll.BackColor = Theme.Canvas;
        lblSubtitle.BackColor = Theme.Canvas;
        lblSubtitle.Font = Theme.Small;
        lblSubtitle.ForeColor = Theme.TextMuted;
        foreach (var label in new[] { lblSearch, lblParcel, lblBranch, lblAgent, lblTemperature })
        {
            label.Font = Theme.Small;
            label.ForeColor = Theme.Muted;
        }
        ButtonStyle.Apply(btnRefresh, primary: false);
        ButtonStyle.Apply(btnConfigureStages, primary: false);
        ButtonStyle.Apply(btnScoringRules, primary: false);
        _tooltip.SetToolTip(chkClosed, "Uncheck to hide the Closed and Lost cards; no data is changed.");
    }

    private void ConfigureInputWidths()
    {
        var dpi = DeviceDpi > 0 ? DeviceDpi : 96;
        txtSearch.Width = FilterCardLayout.Scale(160, dpi);
        cboParcel.Width = FilterCardLayout.Scale(140, dpi);
        cboBranch.Width = FilterCardLayout.Scale(140, dpi);
        cboAgent.Width = FilterCardLayout.Scale(130, dpi);
        cboTemperature.Width = FilterCardLayout.Scale(120, dpi);
        // Labels and the checkbox stay AutoSize: their text must never be clipped, and a fixed
        // width is what pushed the agent label away from its combo at the minimum window.
        foreach (var label in new[] { lblSearch, lblParcel, lblBranch, lblAgent, lblTemperature })
            label.AutoSize = true;
        chkClosed.AutoSize = true;
        chkHotFirst.AutoSize = true;
        foreach (var control in new Control[]
                 { txtSearch, cboParcel, cboBranch, cboAgent, cboTemperature, chkClosed, chkHotFirst,
                   lblSearch, lblParcel, lblBranch, lblAgent, lblTemperature })
            FilterCardLayout.ApplyLogicalHeight(control, dpi);
    }

    private void ConfigureStageArea()
    {
        _stageGrid.Margin = Padding.Empty;
        stageScroll.Controls.Add(_stageGrid);
        listOverlay.ContentControl = stageHost;
    }

    private void ApplyRoleActions()
    {
        // S6: role denial is hidden; read-only workspace is a state, so Configure stays muted.
        var admin = _presenter?.IsAdmin ?? false;
        var canConfigure = _presenter?.CanConfigureStages ?? false;
        var configureReason = _presenter?.ConfigureStagesUnavailableReason
                              ?? "Stage settings are unavailable until the screen is ready.";
        // Scoring exists only where the plan includes it, so a Tier A workspace shows no control at all.
        // A read-only workspace still sees it, muted, with the reason.
        var scoringVisible = admin && _presenter?.Features?.BusinessIntelligence == true;
        var canEditScoring = _presenter?.CanEditScoringRules ?? false;
        var scoringReason = _presenter?.EditScoringRulesUnavailableReason
                            ?? "Scoring rules are unavailable until the screen is ready.";
        ButtonStyle.ApplyAvailability([
            new ButtonAvailability(btnConfigureStages, admin, canConfigure,
                canConfigure ? null : configureReason, false),
            new ButtonAvailability(btnScoringRules, scoringVisible, canEditScoring,
                canEditScoring ? null : scoringReason, false)
        ], _tooltip);

        var branchFilterVisible = admin && _presenter?.HasBranching == true;
        lblBranch.Visible = branchFilterVisible;
        cboBranch.Visible = branchFilterVisible;

        lblAgent.Visible = admin;
        cboAgent.Visible = admin;
        if (!admin)
            _tooltip.SetToolTip(cboAgent, null);

        // Temperature exists only on a plan that scores leads; a Tier A workspace has no bands at all.
        var scored = _presenter?.Features?.BusinessIntelligence == true;
        lblTemperature.Visible = scored;
        cboTemperature.Visible = scored;
        chkHotFirst.Visible = scored;
        RefreshFilterCard();
    }

    private void ApplyExtensionSlots()
    {
        ClearExtensionControls();
        _extensionTiles.Clear();
        _badges.Clear();
        if (_presenter is null) return;

        var user = _presenter.CurrentUser;
        var features = _presenter.Features;
        foreach (var item in ScreenExtensions.Resolve(SlotKeys.PipelineFilters, user, features))
        {
            if (item.Factory() is not FilterContribution filter || filter.Click is null) continue;
            var button = new StyledButton
            {
                Text = filter.Text,
                Primary = filter.Kind == ButtonKind.Primary,
                Margin = new Padding(Theme.SpaceSm, 0, 0, 0)
            };
            pnlFilters.Controls.Add(button);
            _extensionControls.Add(button);

            var muted = item.Visibility == ModuleVisibility.Muted;
            var reason = string.IsNullOrWhiteSpace(item.Reason) ? "Not available for this workspace." : item.Reason;
            ButtonStyle.ApplyAvailability([
                new ButtonAvailability(button, true, !muted,
                    muted ? reason : null, filter.Kind == ButtonKind.Primary)
            ], _tooltip);
            if (muted) _tooltip.SetToolTip(button, reason);
            var click = filter.Click;
            button.Click += (_, _) =>
            {
                if (!button.Enabled) return;
                AsyncUiEvent.Run(this, () => { click(); return Task.CompletedTask; },
                    "Could not complete the filter action. Try again.");
            };
        }

        foreach (var item in ScreenExtensions.Resolve(SlotKeys.PipelineCardBadges, user, features))
        {
            if (item.Factory() is not BadgeContribution badge) continue;
            var reason = string.IsNullOrWhiteSpace(item.Reason) ? "Not available for this workspace." : item.Reason;
            _badges.Add(new ResolvedBadge(badge, item.Visibility == ModuleVisibility.Muted, reason));
        }

        foreach (var item in ScreenExtensions.Resolve(SlotKeys.PipelineTiles, user, features))
        {
            if (item.Factory() is not TileContribution tile) continue;
            var reason = string.IsNullOrWhiteSpace(item.Reason) ? "Not available for this workspace." : item.Reason;
            _extensionTiles.Add(new ResolvedTile(tile, item.Visibility == ModuleVisibility.Muted, reason));
        }

        pnlFilters.PerformLayout();
        RefreshFilterCard();
        filterCard.PerformLayout();
        root.PerformLayout();
    }

    private void ClearExtensionControls()
    {
        foreach (var control in _extensionControls)
        {
            control.Parent?.Controls.Remove(control);
            control.Dispose();
        }
        _extensionControls.Clear();
    }

    private async Task LoadFiltersAsync()
    {
        if (_presenter is null || IsDisposed) return;
        _filterLoading++;
        try
        {
            var parcels = await _presenter.ParcelsAsync();
            if (!IsDisposed && parcels.Ok && parcels.Value is not null)
            {
                cboParcel.Items.Clear();
                cboParcel.Items.Add(new ParcelChoice(Guid.Empty, "All parcels"));
                foreach (var parcel in parcels.Value)
                    cboParcel.Items.Add(new ParcelChoice(parcel.Id, parcel.Label));
                cboParcel.SelectedIndex = 0;
            }
            else if (!IsDisposed)
            {
                ShowStatus(parcels.Message, true);
            }

            if (_presenter.IsAdmin)
            {
                if (_presenter.HasBranching)
                {
                    var branches = await _presenter.BranchesAsync();
                    if (!IsDisposed && branches.Ok && branches.Value is not null)
                    {
                        cboBranch.Items.Clear();
                        cboBranch.Items.Add(new BranchChoice(Guid.Empty, "All branches"));
                        foreach (var branch in branches.Value)
                            cboBranch.Items.Add(new BranchChoice(branch.Id, branch.Name));
                        cboBranch.SelectedIndex = 0;
                    }
                }

                var staff = await _presenter.StaffAsync();
                if (!IsDisposed && staff.Ok && staff.Value is not null)
                {
                    cboAgent.Items.Clear();
                    cboAgent.Items.Add(new StaffListItem(Guid.Empty, "", "All agents", "", null, true, 0, 0));
                    foreach (var member in staff.Value.Where(item => IsAgentFilterable(item) && item.IsActive))
                        cboAgent.Items.Add(member);
                    cboAgent.SelectedIndex = 0;
                }
                else if (!IsDisposed)
                {
                    ShowStatus(staff.Message, true);
                }
            }
        }
        finally
        {
            _filterLoading--;
        }
    }

    private async Task FilterChangedAsync()
    {
        if (_filterLoading > 0 || _presenter is null) return;
        await RunWithBusyState(ReloadAsync);
    }

    private async Task RunWithBusyState(Func<Task> action)
    {
        SetRefreshBusy(true);
        if (!IsDisposed) listOverlay.SetLoading("Loading pipeline summary...");
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineSummaryView.RunWithBusyState", ex);
            if (!IsDisposed) ShowError("Could not load the pipeline summary. Try again.");
        }
        finally
        {
            if (!IsDisposed)
            {
                SetRefreshBusy(false);
                if (listOverlay.State == ViewState.Loading)
                    ShowError("Could not load the pipeline summary. Try again.");
            }
        }
    }

    /// <summary>Mutes Refresh while a load is running and explains why it cannot be clicked.</summary>
    private void SetRefreshBusy(bool busy)
    {
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnRefresh, true, !busy,
                busy ? "Wait for the summary to finish loading." : "Reload the current filters.", false)],
            _tooltip);
    }

    private async Task ReloadAsync()
    {
        if (_presenter is null || IsDisposed) return;
        var parcelId = cboParcel.SelectedItem is ParcelChoice parcel && parcel.Id != Guid.Empty ? parcel.Id : (Guid?)null;
        var branchId = _presenter.IsAdmin && _presenter.HasBranching
            && cboBranch.SelectedItem is BranchChoice branch && branch.Id != Guid.Empty
            ? branch.Id : (Guid?)null;
        var staffId = _presenter.IsAdmin && cboAgent.SelectedItem is StaffListItem member && member.Id != Guid.Empty
            ? member.Id : (Guid?)null;
        var temperature = cboTemperature.SelectedIndex > 0 && cboTemperature.SelectedIndex < TemperatureChoices.Length
            ? TemperatureChoices[cboTemperature.SelectedIndex]
            : null;
        await _presenter.LoadAsync(new PipelineFilter(
            parcelId, staffId, txtSearch.Text.Trim(), chkClosed.Checked, temperature, chkHotFirst.Checked, branchId));
    }

    public void ShowLoading(string message)
    {
        if (IsDisposed) return;
        lblSubtitle.Text = message;
        lblSubtitle.ForeColor = Theme.TextMuted;
        listOverlay.SetLoading(message);
    }

    public void ShowError(string message)
    {
        if (IsDisposed) return;
        lblSubtitle.Text = message;
        lblSubtitle.ForeColor = Theme.Danger;
        listOverlay.SetError(message);
        listOverlay.SetAction("Retry", () => AsyncUiEvent.Run(
            this, () => RunWithBusyState(ReloadAsync), "Could not refresh the pipeline summary. Try again."));
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblSubtitle.Text = string.IsNullOrWhiteSpace(text) ? DefaultSubtitle : text;
        lblSubtitle.ForeColor = isError ? Theme.Danger : Theme.TextMuted;
    }

    public void ShowSummary(PipelineBoardDto board)
    {
        if (IsDisposed) return;
        _board = board;
        _groups = PipelineSummaryPresentation.GroupByStage(board);
        BuildTiles();
        BuildStageCards();

        var visibleCount = PipelineSummaryPresentation
            .ForDisplay(_groups, chkClosed.Checked)
            .Sum(group => group.Leads.Count);
        var state = PipelineSummaryState.ForBoard(true, visibleCount);
        if (state == ViewState.Empty)
            listOverlay.SetEmpty(PipelineSummaryState.EmptyMessage(false));
        else
            listOverlay.SetContent();
        listOverlay.ClearAction();
        ShowStatus(string.Empty, false);
        RefreshFilterCard();
    }

    private void BuildTiles()
    {
        tileGrid.SuspendLayout();
        foreach (var oldTile in tileGrid.Controls.Cast<Control>().ToList())
            oldTile.Dispose();
        tileGrid.Controls.Clear();

        // The tiles describe what the cards show. Unchecking "Include closed and lost leads"
        // removes those two cards, so their tiles go with them and the totals recount.
        var showClosed = chkClosed.Checked;
        var counts = PipelineSummaryPresentation.Counts(
            PipelineSummaryPresentation.ForDisplay(_groups, showClosed));
        var fixedTiles = showClosed ? 4 : 2;
        var availableWidth = Math.Max(tileGrid.Width, root.ClientSize.Width - root.Padding.Horizontal);
        var tileWidth = LogicalToDeviceUnits(174);
        var gap = LogicalToDeviceUnits(Theme.SpaceSm);
        var singleRow = PipelineSummaryPresentation.UseSingleTileRow(
            availableWidth, tileWidth, gap, fixedTiles);
        var totalTiles = fixedTiles + _extensionTiles.Count;
        var columns = singleRow ? totalTiles : Math.Min(2, totalTiles);
        if (columns < 1) columns = 1;
        var rows = Math.Max(singleRow ? 1 : 2, (int)Math.Ceiling(totalTiles / (double)columns));

        tileGrid.ColumnCount = columns;
        tileGrid.RowCount = rows;
        while (tileGrid.ColumnStyles.Count < columns)
            tileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        while (tileGrid.ColumnStyles.Count > columns)
            tileGrid.ColumnStyles.RemoveAt(tileGrid.ColumnStyles.Count - 1);
        while (tileGrid.RowStyles.Count < rows)
            tileGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        while (tileGrid.RowStyles.Count > rows)
            tileGrid.RowStyles.RemoveAt(tileGrid.RowStyles.Count - 1);
        for (var column = 0; column < columns; column++)
            tileGrid.ColumnStyles[column] = new ColumnStyle(SizeType.Percent, 100f / columns);
        for (var row = 0; row < rows; row++)
            tileGrid.RowStyles[row] = new RowStyle(SizeType.AutoSize);

        AddTile("Total leads", counts.Total.ToString(), 0, 0);
        AddTile("Open leads", counts.Open.ToString(), 1, 0);
        if (showClosed)
        {
            AddTile("Closed", counts.Closed.ToString(), 2, singleRow ? 0 : 1);
            AddTile("Lost", counts.Lost.ToString(), singleRow ? 3 : 1, singleRow ? 0 : 1);
        }

        for (var index = 0; index < _extensionTiles.Count; index++)
        {
            var item = _extensionTiles[index];
            var ordinal = index + fixedTiles;
            var tile = AddTile(
                item.Contribution.Label,
                item.Muted ? "—" : item.Contribution.Value(),
                ordinal % columns,
                ordinal / columns);
            tile.Name = $"extensionTile{index + 1}";
            tile.Secondary = item.Muted ? item.Reason : string.Empty;
            tile.Enabled = !item.Muted;
            tile.AccessibleName = item.Muted
                ? $"{item.Contribution.Label}: {item.Reason}"
                : item.Contribution.Label;
            if (item.Muted) _tooltip.SetToolTip(tile, item.Reason);
        }

        tileGrid.ResumeLayout(true);
    }

    private SummaryTile AddTile(string label, string value, int column, int row)
    {
        var tile = new SummaryTile
        {
            Label = label,
            Value = value,
            Dock = DockStyle.Fill,
            Margin = new Padding(Theme.SpaceXs)
        };
        tileGrid.Controls.Add(tile, column, row);
        return tile;
    }

    private void BuildStageCards()
    {
        _leadRows.Clear();
        _stageGrid.Clear();
        var groups = PipelineSummaryPresentation.ForDisplay(_groups, chkClosed.Checked);
        foreach (var group in groups)
        {
            var card = new Card
            {
                AutoSize = false,
                BackColor = Theme.Surface,
                Margin = new Padding(Theme.SpaceSm),
                AccessibleName = $"{group.StageName}: {group.Leads.Count} leads"
            };
            card.Content.Dock = DockStyle.Top;
            card.Content.AutoSize = false;
            var host = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Top,
                Margin = Padding.Empty,
                RowCount = 1,
                BackColor = Theme.Surface
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            host.Controls.Add(StageHeader(group));

            if (group.Leads.Count == 0)
            {
                host.RowCount = 2;
                host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                host.Controls.Add(new Label
                {
                    AutoSize = true,
                    Text = "No leads",
                    Font = Theme.Small,
                    ForeColor = Theme.TextMuted,
                    UseMnemonic = false,
                    Margin = new Padding(Theme.SpaceMd, Theme.SpaceXs, Theme.SpaceMd, Theme.SpaceMd)
                }, 0, 1);
            }
            else
            {
                var expanded = _expandedStages.Contains(group.StageKey);
                var leads = PipelineSummaryPresentation.VisibleLeads(group, expanded);
                for (var index = 0; index < leads.Count; index++)
                {
                    host.RowCount = index + 2;
                    host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    host.Controls.Add(CreateLeadRow(leads[index]), 0, index + 1);
                }

                var hidden = PipelineSummaryPresentation.HiddenLeadCount(group, expanded);
                if (hidden > 0 || expanded)
                {
                    var row = host.RowCount;
                    host.RowCount = row + 1;
                    host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    host.Controls.Add(CreateShowMoreLink(group, hidden, expanded), 0, row);
                }
            }

            card.Content.Controls.Add(host);
            host.Layout += (_, _) => SyncStageCardSize(card, host);
            host.SizeChanged += (_, _) => SyncStageCardSize(card, host);
            SyncStageCardSize(card, host);
            _stageGrid.AddCard(card);
        }

        for (var index = 0; index < _leadRows.Count; index++)
            _leadRows[index].TabIndex = index;
        stageScroll.AutoScrollPosition = Point.Empty;
        _stageGrid.PerformLayout();
    }

    private Control StageHeader(PipelineStageGroup group)
    {
        var title = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty
        };
        var dot = new StageDot();
        dot.SetStage(group.StageName);
        title.Controls.Add(dot);
        title.Controls.Add(new Label
        {
            AutoSize = true,
            // Provider-supplied stage names can be very long; cap the label narrower than the
            // smallest stage column so it wraps inside the header instead of overflowing it.
            MaximumSize = new Size(LogicalToDeviceUnits(160), 0),
            Text = group.StageName,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            UseMnemonic = false,
            Margin = new Padding(Theme.SpaceXs, 0, Theme.SpaceSm, 0)
        });

        var header = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Dock = DockStyle.Top,
            RowCount = 1,
            BackColor = Theme.Surface,
            Padding = new Padding(Theme.SpaceMd, Theme.SpaceMd, Theme.SpaceMd, Theme.SpaceXs)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.Controls.Add(title, 0, 0);
        var count = new StatusPill();
        count.SetStatus("PipelineStage", group.StageName, group.Leads.Count.ToString());
        header.Controls.Add(count, 1, 0);
        return header;
    }

    private Control CreateLeadRow(LeadCardDto card)
    {
        var row = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Dock = DockStyle.Top,
            RowCount = 4,
            BackColor = Theme.Surface,
            Tag = card,
            TabStop = true,
            Margin = new Padding(Theme.SpaceMd, Theme.SpaceXs, Theme.SpaceMd, Theme.SpaceXs),
            AccessibleName = $"{card.ContactName}, {card.StageName}"
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        row.Controls.Add(new Label
        {
            AutoSize = true,
            Text = card.ContactName,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            UseMnemonic = false
        }, 0, 0);
        var branchText = string.IsNullOrWhiteSpace(card.BranchName) ? string.Empty : $"  •  {card.BranchName}";
        row.Controls.Add(new Label
        {
            AutoSize = true,
            Text = $"{card.ParcelLabel}{branchText}  •  {card.AgentName ?? "-"}  •  {card.DaysInStage}d in stage",
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            UseMnemonic = false
        }, 0, 1);
        row.SetRowSpan((Control)row.Controls[1], 1);

        var pills = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = Padding.Empty,
            Dock = DockStyle.Fill
        };
        if (card.HasPendingClosedRequest)
            pills.Controls.Add(Pill("ClosedRequest", "Requested", "Closed request requested"));
        if (card.DealStatus is { } deal)
            pills.Controls.Add(Pill("DealStatus", deal.ToString(), EnumText.Pretty(deal)));
        // Tier B only: the service leaves this null in a workspace without business intelligence.
        if (card.Temperature is { } temperature)
            pills.Controls.Add(Pill("LeadTemperature", temperature.ToString(), EnumText.Pretty(temperature)));
        foreach (var badge in _badges)
            pills.Controls.Add(Pill(badge.Contribution.Category, badge.Contribution.Value,
                badge.Contribution.Value, badge.Muted, badge.Reason, card.LeadId));
        row.SetColumnSpan(pills, 2);
        row.Controls.Add(pills, 0, 2);

        var recordCase = new StyledButton
        {
            Text = "Record case",
            AutoSize = true,
            Primary = false,
            Margin = new Padding(0, Theme.SpaceXs, 0, 0)
        };
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(
                recordCase,
                _presenter?.CanSeeCaseAction == true,
                _presenter?.CanRecordCases == true,
                _presenter?.CaseActionUnavailableReason ?? "Case handling is unavailable.",
                ButtonKind.Secondary)],
            _tooltip);
        recordCase.Click += (_, _) => AsyncUiEvent.Run(
            this, () => OpenServiceCaseDialogAsync(card), "Could not record the case. Try again.");
        row.Controls.Add(recordCase, 0, 3);
        row.SetColumnSpan(recordCase, 2);

        AttachLeadGestures(row, card);
        _leadRows.Add(row);
        return row;
    }

    private static StatusPill Pill(
        string category, string value, string displayText,
        bool muted = false, string? reason = null, Guid? recordId = null)
    {
        var pill = new StatusPill { AccessibleName = displayText, Tag = recordId };
        pill.SetStatus(category, value, displayText);
        pill.Enabled = !muted;
        if (muted && !string.IsNullOrWhiteSpace(reason))
            pill.AccessibleName = $"{displayText}: {reason}";
        return pill;
    }

    private void AttachLeadGestures(Control host, LeadCardDto card)
    {
        host.DoubleClick += (_, _) => OpenLead(card);
        host.MouseDown += (_, _) => host.Focus();
        host.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    e.SuppressKeyPress = true;
                    OpenLead(card);
                    break;
                case Keys.Up:
                    e.SuppressKeyPress = true;
                    MoveLeadFocus(host, -1);
                    break;
                case Keys.Down:
                    e.SuppressKeyPress = true;
                    MoveLeadFocus(host, 1);
                    break;
            }
        };
        foreach (Control child in host.Controls)
            AttachLeadGestures(child, card);
    }

    private void MoveLeadFocus(Control current, int delta)
    {
        var index = _leadRows.IndexOf(current);
        if (index < 0) return;
        var next = index + delta;
        if (next < 0 || next >= _leadRows.Count) return;
        _leadRows[next].Focus();
    }

    private void OpenLead(LeadCardDto card) => ShowContactRequested?.Invoke(card.ContactId);

    private async Task OpenServiceCaseDialogAsync(LeadCardDto card)
    {
        if (_presenter is null || !_presenter.CanRecordCases) return;
        var staffResult = await _presenter.StaffAsync();
        if (!staffResult.Ok || staffResult.Value is null)
        {
            ShowStatus(staffResult.Message, true);
            return;
        }

        using var dialog = new ServiceCaseDialog();
        dialog.Configure(
            card.ContactId,
            null,
            [new ServiceCaseDialogOption(card.LeadId, $"{card.ParcelLabel} — {card.StageName}",
                ParcelId: card.ParcelId)],
            [new ServiceCaseDialogOption(card.ParcelId, card.ParcelLabel)],
            [],
            staffResult.Value.Where(_presenter.CanAssignServiceCaseTo)
                .Select(staff => new ServiceCaseDialogOption(staff.Id, staff.DisplayName)).ToArray(),
            card.LeadId,
            card.ParcelId);
        dialog.SaveHandler = _presenter.RecordServiceCaseAsync;
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { Ok: true } result)
        {
            if (dialog.Result is { Ok: false } failed) ShowStatus(failed.Message, true);
            return;
        }

        await RunWithBusyState(ReloadAsync);
        ShowStatus(result.Message, false);
    }

    private Control CreateShowMoreLink(PipelineStageGroup group, int hidden, bool expanded)
    {
        var link = new StyledButton
        {
            Kind = ButtonKind.Link,
            Text = expanded ? "Show less" : $"Show {hidden} more",
            AccessibleName = expanded ? $"Show fewer leads in {group.StageName}" : $"Show {hidden} more leads in {group.StageName}",
            AutoSize = true,
            Margin = new Padding(Theme.SpaceMd, Theme.SpaceXs, Theme.SpaceMd, Theme.SpaceMd)
        };
        link.Click += (_, _) =>
        {
            if (expanded)
                _expandedStages.Remove(group.StageKey);
            else
                _expandedStages.Add(group.StageKey);
            BuildStageCards();
        };
        return link;
    }

    /// <summary>
    /// Opens the Tenant Admin scoring table. Scores are computed on read, so the board is reloaded after a
    /// save: the pills on the cards re-derive from the new thresholds without any stored score to refresh.
    /// </summary>
    private async Task EditScoringRulesAsync()
    {
        var presenter = _presenter;
        if (presenter is null || !presenter.CanEditScoringRules) return;

        var snapshot = await presenter.GetScoringRulesAsync();
        if (IsDisposed) return;
        if (!snapshot.Ok || snapshot.Value is null)
        {
            ShowError(snapshot.Message);
            return;
        }

        using var dialog = new LeadScoringRulesDialog
        {
            Rules = snapshot.Value,
            SaveHandler = presenter.SaveScoringRulesAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        ShowStatus("Lead scoring rules saved.", false);
        await RunWithBusyState(ReloadAsync);
    }

    private async Task ConfigureStagesAsync()
    {
        if (_presenter is null || !_presenter.CanConfigureStages) return;
        var snapshot = await _presenter.GetPipelineStagesForAdminAsync();
        if (!snapshot.Ok || snapshot.Value is null)
        {
            ShowError(snapshot.Message);
            return;
        }

        using var dialog = new PipelineStagesDialog(snapshot.Value, _presenter.SavePipelineStagesAsync);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        ShowStatus("Pipeline stages saved.", false);
        await RunWithBusyState(ReloadAsync);
    }

    private sealed record ParcelChoice(Guid Id, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record BranchChoice(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record ResolvedBadge(BadgeContribution Contribution, bool Muted, string Reason);

    private sealed record ResolvedTile(TileContribution Contribution, bool Muted, string Reason);

    /// <summary>A provider-coloured dot drawn with an antialiased path, never a Region.</summary>
    private sealed class StageDot : Control
    {
        private Color _colour = Theme.TextMuted;

        public StageDot()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(LogicalToDeviceUnits(10), LogicalToDeviceUnits(10));
            Margin = new Padding(0, Theme.SpaceXs, Theme.SpaceXs, 0);
        }

        public void SetStage(string stageName) =>
            _colour = StatusStyleRegistry.ResolveTextColor("PipelineStage", stageName);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 0 || Height <= 0) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            path.AddEllipse(new Rectangle(0, 0, Width - 1, Height - 1));
            using var brush = new SolidBrush(Enabled ? _colour : Theme.DisabledText);
            e.Graphics.FillPath(brush, path);
        }
    }
}
