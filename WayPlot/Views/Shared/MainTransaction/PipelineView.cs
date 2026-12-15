using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Presenters.Shared.MainTransaction;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.Views.Admin.MainTransaction;
using WayPlot.Views.Shared.DealsPayments;
using WayPlot.Views.Staff.DealsPayments;
using WayPlot.Views.Staff.MainTransaction;

namespace WayPlot.Views.Shared.MainTransaction;

public partial class PipelineView : UserControl, IPipelineView
{
    private PipelinePresenter? _presenter;
    private readonly MenuHost _stageMenu = new();
    private Guid? _selectedLeadId;
    private PipelineBoardDto? _board;
    private readonly ToolTip _tooltip = new();
    private readonly System.Windows.Forms.Timer edgeScrollTimer;
    private IReadOnlyDictionary<string, LeadMoveOptionDto> _dragMoves =
        new Dictionary<string, LeadMoveOptionDto>();

    // Quick-log presets share the domain definitions with the lead file dialog.
    private ComboBox cboQuickChannel = null!;
    private StyledButton btnQuickReplied = null!;
    private StyledButton btnQuickContacted = null!;
    private StyledButton btnQuickViewingAttended = null!;
    private StyledButton btnQuickViewingRequested = null!;

    public PipelineView()
    {
        InitializeComponent();
        BuildQuickLogRow();
        splitDetail.Panel2Collapsed = false;
        splitDetail.SplitterDistance = 420;
        splitDetail.Panel1MinSize = 420;
        splitDetail.Panel2MinSize = 330;
        splitDetail.Panel2Collapsed = true;
        edgeScrollTimer = new System.Windows.Forms.Timer { Interval = 80 };
        edgeScrollTimer.Tick += (_, _) => ScrollBoardFromMouse();
        ApplyTheme();
        txtSearch.TextChanged += (_, _) => { filterTimer.Stop(); filterTimer.Start(); };
        filterTimer.Tick += (_, _) => { filterTimer.Stop(); _ = RunUiAsync(ReloadAsync); };
        cboParcel.SelectedIndexChanged += (_, _) => { if (_filterLoading == 0) _ = RunUiAsync(ReloadAsync); };
        cboAgent.SelectedIndexChanged += (_, _) => { if (_filterLoading == 0) _ = RunUiAsync(ReloadAsync); };
        chkOlder.CheckedChanged += (_, _) => _ = RunUiAsync(ReloadAsync);
        splitDetail.SplitterMoved += (_, _) => SaveDetailWidth();
        btnMove.Click += (_, _) => _ = RunUiAsync(OpenMoveMenuAsync);
        btnLogCall.Click += (_, _) => _ = RunUiAsync(() => LogAsync(InteractionLogKinds.Call));
        btnLogText.Click += (_, _) => _ = RunUiAsync(() => OpenContactChannelAsync(InteractionChannel.Sms));
        btnLogEmail.Click += (_, _) => _ = RunUiAsync(() => OpenContactChannelAsync(InteractionChannel.Email));
        btnLogViewing.Click += (_, _) => _ = RunUiAsync(() => LogAsync(InteractionLogKinds.Viewing));
        btnAddNote.Click += (_, _) => _ = RunUiAsync(() => LogAsync(InteractionLogKinds.Note));
        btnSaveViewingDate.Click += (_, _) => _ = RunUiAsync(SaveViewingDateAsync);
        btnRequestClosed.Click += (_, _) => _ = RunUiAsync(RequestClosedAsync);
        btnSwitchLot.Click += (_, _) => _ = RunUiAsync(SwitchLotAsync);
        btnRecordCase.Click += (_, _) => _ = RunUiAsync(OpenServiceCaseDialogAsync);
        btnCloseDetail.Click += (_, _) => CloseDetail();
        btnConfigureStages.Click += (_, _) => _ = RunUiAsync(ConfigureStagesAsync);

        // Keep pipeline column heights in sync when the board panel is resized.
        boardPanel.Resize += (_, _) =>
        {
            var h = Math.Max(400, boardPanel.ClientSize.Height);
            foreach (Control col in boardPanel.Controls)
                col.Height = h;
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PipelinePresenter? Presenter
    {
        set
        {
            _presenter = value;
            UpdateRoleActions();
            // OnLoad can fire before the presenter is handed over. If that happened,
            // start the one-time initial load here instead of losing it entirely.
            if (_onLoadFired && value is not null)
                _ = RunUiAsync(EnsureInitialLoadAsync);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowParcelOnMap { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowContactRequested { get; set; }

    private bool _onLoadFired;
    private bool _initialLoadStarted;

    protected override async void OnLoad(EventArgs e)
    {
        _onLoadFired = true;
        try
        {
            base.OnLoad(e);
            AppLog.Info($"PipelineView.OnLoad: presenter={_presenter is not null}, designMode={DesignMode}");
            LoadDetailWidth();
            await EnsureInitialLoadAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineView.OnLoad", ex);
            if (!IsDisposed)
                ShowStatus("Could not load the pipeline. Try again.", true);
        }
    }

    /// <summary>Loads filters and the board once, whichever arrives first: OnLoad or the presenter.</summary>
    private async Task EnsureInitialLoadAsync()
    {
        if (_initialLoadStarted || _presenter is null || DesignMode || IsDisposed) return;
        _initialLoadStarted = true;
        if (!await AppLog.TimeAsync(
                "Pipeline.LoadFiltersAsync", LoadFiltersAsync, AppLog.ScreenLoadTimeout))
        {
            ShowStatus("Loading filters took too long. Try again.", true);
            return;
        }
        if (!await AppLog.TimeAsync(
                "Pipeline.ReloadAsync", ReloadAsync, AppLog.ScreenLoadTimeout))
        {
            ShowStatus("Loading the pipeline took too long. Try again.", true);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            edgeScrollTimer.Stop();
            edgeScrollTimer.Dispose();
            if (components != null) components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Page;
        txtSearch.Font = Theme.Body;
        txtSearch.PlaceholderText = "Search contact or parcel";
        cboParcel.Font = cboAgent.Font = Theme.Body;
        lblStatus.Font = Theme.Small;
        lblStatus.ForeColor = Theme.Muted;
        foreach (var button in new[] { btnMove, btnLogCall, btnLogText, btnLogEmail,
                                       btnLogViewing, btnAddNote, btnRequestClosed,
                                       btnSwitchLot, btnOpenContact, btnShowMap, btnRecordCase })
            ButtonStyle.Apply(button, false);
        ButtonStyle.Apply(btnConfigureStages, false);
        ButtonStyle.Apply(btnCloseDetail, false);
        ButtonStyle.Apply(btnSaveViewingDate, false);
        ButtonStyle.Apply(btnRecordCase, false);
        _tooltip.SetToolTip(btnLogText, "Opens your SMS app; WayPlot does not send messages.");
        _tooltip.SetToolTip(btnLogEmail, "Opens your email app; WayPlot does not send messages.");
    }

    // Incremented while filter combos are being populated so the SelectedIndexChanged
    // handlers ignore those programmatic changes and do not trigger a redundant reload.
    private int _filterLoading;

    private async Task LoadFiltersAsync()
    {
        if (_presenter is null) return;

        _filterLoading++;
        try
        {
            var parcels = await AppLog.TimeAsync(
                "Pipeline.ParcelFilterOptionsAsync", () => _presenter.ParcelFilterOptionsAsync());
            if (parcels.Ok && parcels.Value is not null)
            {
                cboParcel.Items.Clear();
                cboParcel.Items.Add(new ParcelFilter(Guid.Empty, "All parcels"));
                foreach (var parcel in parcels.Value)
                    cboParcel.Items.Add(new ParcelFilter(parcel.Id, parcel.Label));
                cboParcel.DisplayMember = nameof(ParcelFilter.Name);
                cboParcel.SelectedIndex = 0;
            }
            else
            {
                // Show a visible hint so the user knows the parcel filter is unavailable.
                ShowStatus("Parcel filter could not be loaded. Pipeline may still load below.", true);
            }

            if (_presenter.IsAdmin)
            {
                var staff = await AppLog.TimeAsync(
                    "Pipeline.StaffAsync", () => _presenter.StaffAsync());
                if (staff.Ok && staff.Value is not null)
                {
                    cboAgent.Items.Clear();
                    cboAgent.Items.Add(new StaffFilter(Guid.Empty, "All agents"));
                    foreach (var member in staff.Value.Where(item => item.Role == Roles.Agent))
                        cboAgent.Items.Add(new StaffFilter(member.Id, member.DisplayName));
                    cboAgent.DisplayMember = nameof(StaffFilter.Name);
                    cboAgent.SelectedIndex = 0;
                    cboAgent.Visible = true;
                }
            }
        }
        finally
        {
            _filterLoading--;
        }
    }

    private async Task ReloadAsync()
    {
        if (_presenter is null) return;
        var parcelId = cboParcel.SelectedItem is ParcelFilter parcel && parcel.Id != Guid.Empty
            ? parcel.Id : (Guid?)null;
        var agentId = cboAgent.Visible && cboAgent.SelectedItem is StaffFilter staff && staff.Id != Guid.Empty
            ? staff.Id : (Guid?)null;
        await _presenter.LoadAsync(new PipelineFilter(
            parcelId, agentId, txtSearch.Text, chkOlder.Checked));
    }

    public void ShowBoard(PipelineBoardDto board)
    {
        if (IsDisposed) return;
        _board = board;
        AppLog.Info($"PipelineView.ShowBoard: columns={board.Columns.Count}, cards=" +
            board.Columns.Sum(column => column.Cards.Count));
        var selectedId = _selectedLeadId;
        boardPanel.SuspendLayout();
        boardPanel.Controls.Clear();
        var colHeight = Math.Max(400, boardPanel.ClientSize.Height);
        foreach (var column in board.Columns)
        {
            var control = new PipelineColumnControl
            {
                Width = 300,
                Height = colHeight,
                Margin = new Padding(0, 0, 8, 0),
                SharedToolTip = _tooltip
            };
            control.SetColumn(column, _presenter?.IsAdmin == true);
            control.CardSelected = card => _ = RunUiAsync(() => SelectCardAsync(card));
            if (_presenter?.CanMutate == true)
            {
                control.MoveRequested = card => _ = RunUiAsync(() => OpenMoveMenuAsync(card.LeadId));
                control.DragStarting = StartDragSafelyAsync;
                control.LeadDropped = (leadId, stageKey) => _ = RunUiAsync(() => DropAsync(leadId, stageKey));
            }
            boardPanel.Controls.Add(control);
        }
        boardPanel.ResumeLayout();
        if (selectedId is { } id)
        {
            var selected = board.Columns.SelectMany(c => c.Cards).FirstOrDefault(c => c.LeadId == id);
            if (selected is not null)
                _ = RunUiAsync(() => SelectCardAsync(selected));
        }
        UpdateRoleActions();
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.Muted;
    }

    private async Task StartDragAsync(Guid leadId)
    {
        if (_presenter is null) return;
        var result = await _presenter.GetAllowedMovesAsync(leadId);
        _dragMoves = result.Ok && result.Value is not null
            ? result.Value
                .Where(move => move.Allowed || move.Reason is not null)
                .ToDictionary(move => PipelineStageDefinition.Key(move.TargetStage), move => move)
            : new Dictionary<string, LeadMoveOptionDto>();
        foreach (PipelineColumnControl column in boardPanel.Controls)
        {
            if (_dragMoves.TryGetValue(column.StageKey, out var move))
                column.SetDropState(move.Allowed, move.Reason);
            else
                column.SetDropState(false, "This target stage is unavailable.");
        }
        edgeScrollTimer.Start();
    }

    private async Task<IReadOnlyList<LeadMoveOptionDto>> StartDragSafelyAsync(LeadCardDto card)
    {
        try
        {
            await StartDragAsync(card.LeadId);
            return _dragMoves.Values.ToList();
        }
        catch (Exception)
        {
            if (!IsDisposed)
                ShowStatus("Could not load pipeline actions. Try again.", true);
            return [];
        }
    }

    private async Task DropAsync(Guid leadId, string stageKey)
    {
        edgeScrollTimer.Stop();
        foreach (PipelineColumnControl column in boardPanel.Controls)
            column.ResetDropState();
        if (!Enum.TryParse<LeadStage>(stageKey, out var target))
            return;
        if (!_dragMoves.TryGetValue(stageKey, out var move) || !move.Allowed)
        {
            ShowStatus(move?.Reason ?? "This move is not allowed.", true);
            await ReloadAsync();
            return;
        }
        await ExecuteMoveAsync(leadId, target, move);
    }

    private async Task OpenMoveMenuAsync()
    {
        if (_selectedLeadId is not { } leadId) return;
        await OpenMoveMenuAsync(leadId);
    }

    private async Task OpenMoveMenuAsync(Guid leadId)
    {
        if (_presenter is null || !_presenter.CanMutate) return;
        var result = await _presenter.GetAllowedMovesAsync(leadId);
        if (!result.Ok || result.Value is null)
        {
            ShowStatus(result.Message, true);
            return;
        }
        var menu = _stageMenu.Reset();
        foreach (var move in result.Value.Where(move => move.Allowed))
        {
            var stageName = _presenter.Stages.FirstOrDefault(stage =>
                stage.Key == PipelineStageDefinition.Key(move.TargetStage))?.Name
                ?? _presenter.StageDisplayName(move.TargetStage);
            menu.Items.Add(stageName, null, (_, _) =>
                _ = RunUiAsync(() => ExecuteMoveAsync(leadId, move.TargetStage, move)));
        }
        if (btnMove.IsHandleCreated)
            menu.Show(btnMove, new Point(0, btnMove.Height));
        else
            menu.Show(Cursor.Position);
    }

    private async Task ExecuteMoveAsync(Guid leadId, LeadStage target, LeadMoveOptionDto move)
    {
        if (_presenter is null) return;
        if (move.OpensClosedRequest)
        {
            await RequestClosedAsync(leadId);
            return;
        }
        using var dialog = new MoveStageDialog(_presenter.Stages);
        dialog.SelectStage(target);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Result is not { } result)
            return;
        var save = await _presenter.MoveAsync(new MoveStageRequest(
            leadId, result.TargetStage, result.Note, result.LostReason));
        if (!save.Ok)
        {
            ShowStatus(save.Message, true);
            await ReloadAsync();
            return;
        }
        ShowStatus(save.Message, false);
        await ReloadAsync();
    }

    private async Task RequestClosedAsync(Guid leadId)
    {
        if (_presenter is null) return;
        var candidates = await _presenter.DealCandidatesAsync();
        if (!candidates.Ok || candidates.Value is null)
        {
            ShowStatus(candidates.Message, true);
            return;
        }
        var candidate = candidates.Value.FirstOrDefault(item => item.LeadId == leadId);
        if (candidate is null)
        {
            ShowStatus("This lead is not eligible for a Closed request.", true);
            return;
        }
        using var dialog = new CreateDealDialog
        {
            Candidates = [candidate],
            SaveHandler = _presenter.RequestClosedAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        ShowStatus("Closed request submitted.", false);
        await ReloadAsync();
    }

    private async Task RequestClosedAsync() =>
        await RequestClosedAsync(_selectedLeadId ?? Guid.Empty);

    private async Task SwitchLotAsync()
    {
        if (_presenter is null || _selectedLeadId is not { } leadId) return;
        var card = _board?.Columns.SelectMany(column => column.Cards)
            .FirstOrDefault(item => item.LeadId == leadId);
        if (card is null) return;
        var parcels = await _presenter.ParcelsAsync();
        if (!parcels.Ok || parcels.Value is null)
        {
            ShowStatus(parcels.Message, true);
            return;
        }
        using var dialog = new SwitchLotDialog(card.ParcelId, card.ParcelLabel);
        dialog.SetParcels(parcels.Value);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedParcel is not { } parcel)
            return;
        var result = await _presenter.SwitchLotAsync(leadId, parcel.Id, dialog.Reason);
        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            await ReloadAsync();
            return;
        }
        ShowStatus(result.Message, false);
        await ReloadAsync();
    }

    private void BuildQuickLogRow()
    {
        cboQuickChannel = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = LogicalToDeviceUnits(90)
        };
        cboQuickChannel.Items.AddRange(["Call", "Text", "Email"]);
        cboQuickChannel.SelectedIndex = 0;
        btnQuickReplied = new StyledButton { Text = "Customer replied", Primary = false, AutoSize = true };
        btnQuickContacted = new StyledButton { Text = "We contacted", Primary = false, AutoSize = true };
        btnQuickViewingAttended = new StyledButton { Text = "Viewing attended", Primary = false, AutoSize = true };
        btnQuickViewingRequested = new StyledButton { Text = "Viewing requested", Primary = false, AutoSize = true };
        detailButtons.Controls.Add(cboQuickChannel);
        detailButtons.Controls.Add(btnQuickReplied);
        detailButtons.Controls.Add(btnQuickContacted);
        detailButtons.Controls.Add(btnQuickViewingAttended);
        detailButtons.Controls.Add(btnQuickViewingRequested);

        btnQuickReplied.Click += (_, _) => _ = RunUiAsync(
            () => QuickLogAsync(QuickLogPresets.CustomerReplied(QuickChannel())));
        btnQuickContacted.Click += (_, _) => _ = RunUiAsync(
            () => QuickLogAsync(QuickLogPresets.WeContacted(QuickChannel())));
        btnQuickViewingAttended.Click += (_, _) => _ = RunUiAsync(
            () => QuickLogAsync(QuickLogPresets.ViewingAttended()));
        btnQuickViewingRequested.Click += (_, _) => _ = RunUiAsync(
            () => QuickLogAsync(QuickLogPresets.ViewingRequested()));
    }

    private InteractionChannel QuickChannel() => cboQuickChannel.SelectedIndex switch
    {
        1 => InteractionChannel.Sms,
        2 => InteractionChannel.Email,
        _ => InteractionChannel.Call
    };

    private static string QuickKind(InteractionChannel channel) => channel switch
    {
        InteractionChannel.Sms => InteractionLogKinds.Text,
        InteractionChannel.Email => InteractionLogKinds.Email,
        InteractionChannel.Viewing => InteractionLogKinds.Viewing,
        _ => InteractionLogKinds.Call
    };

    private async Task QuickLogAsync(QuickLogPreset preset)
    {
        if (_presenter is null || _selectedLeadId is not { } leadId) return;
        var card = _board?.Columns.SelectMany(column => column.Cards)
            .FirstOrDefault(item => item.LeadId == leadId);

        if (preset.TargetStage is { } stage)
        {
            var moved = await _presenter.MoveAsync(
                new MoveStageRequest(leadId, stage, preset.Label));
            ShowStatus(moved.Message, !moved.Ok);
            if (!moved.Ok) return;
        }
        else if (preset.Channel is { } channel)
        {
            var saved = await _presenter.LogAsync(new LogInteractionRequest(
                leadId, QuickKind(channel), channel, DateTime.Now, preset.Label, null, preset.Direction));
            ShowStatus(saved.Message, !saved.Ok);
            if (!saved.Ok) return;
        }

        await ReloadAsync();
        await SelectCardAsync(card);
    }

    private async Task LogAsync(string kind)
    {
        if (_presenter is null || _selectedLeadId is not { } leadId) return;
        var card = _board?.Columns.SelectMany(column => column.Cards)
            .FirstOrDefault(item => item.LeadId == leadId);
        using var dialog = new LogInteractionDialog
        {
            InitialLeadId = leadId,
            InitialLeadText = card is null ? leadId.ToString() : $"{card.ContactName} — {card.ParcelLabel}",
            LeadLocked = true,
            LeadSearchHandler = _presenter.SearchLeadsAsync,
            SaveHandler = _presenter.LogAsync
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await ReloadAsync();
        await SelectCardAsync(card);
    }

    private async Task OpenContactChannelAsync(InteractionChannel channel)
    {
        if (_presenter is null || _selectedLeadId is not { } leadId)
            return;

        var target = await _presenter.GetContactChannelAsync(leadId, channel);
        if (!target.Ok || string.IsNullOrWhiteSpace(target.Value))
        {
            ShowStatus(target.Message, true);
            return;
        }

        var uri = channel == InteractionChannel.Sms
            ? $"sms:{Uri.EscapeDataString(target.Value)}"
            : $"mailto:{Uri.EscapeDataString(target.Value)}";
        try
        {
            var process = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            process?.Dispose();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException
                                   or SecurityException or UriFormatException or ArgumentException)
        {
            ShowStatus("Could not open the contact app. Try again.", true);
            return;
        }

        var kind = channel == InteractionChannel.Sms ? InteractionLogKinds.Text : InteractionLogKinds.Email;
        // Opening the app is us contacting the customer, so it never counts as a customer reply.
        var logged = await _presenter.LogAsync(new LogInteractionRequest(
            leadId, kind, channel, DateTime.Now, "Opened in the user's app", null,
            InteractionDirection.UsToCustomer));
        if (!logged.Ok)
        {
            ShowStatus(logged.Message, true);
            return;
        }

        ShowStatus("Opened the app and logged the interaction.", false);
        await ReloadAsync();
    }

    private async Task SaveViewingDateAsync()
    {
        if (_presenter is null || _selectedLeadId is not { } leadId)
            return;
        var result = await _presenter.SetAppointmentAsync(
            leadId, dtpViewingDate.Checked ? dtpViewingDate.Value : null);
        ShowStatus(result.Message, !result.Ok);
        if (result.Ok)
            await ReloadAsync();
    }

    private async Task SelectCardAsync(LeadCardDto? card)
    {
        if (_presenter is null || card is null) return;
        _selectedLeadId = card.LeadId;
        ApplyPreferredDetailWidth();
        splitDetail.Panel2Collapsed = false;
        lblContact.Text = card.ContactName;
        lblParcel.Text = card.ParcelLabel;
        lblStage.Text = card.StageName;
        lblAgent.Text = card.AgentName ?? "Unassigned";
        dtpViewingDate.Checked = card.AppointmentAtUtc is not null;
        if (card.AppointmentAtUtc is { } appointment)
            dtpViewingDate.Value = appointment.ToLocalTime();
        var timeline = await _presenter.TimelineAsync(card.LeadId);
        timelineList.Controls.Clear();
        if (card.AppointmentAtUtc is { } viewingDate)
        {
            timelineList.Controls.Add(new Label
            {
                Text = $"Viewing date: {viewingDate.ToLocalTime():g}",
                AutoSize = true,
                MaximumSize = new Size(360, int.MaxValue),
                Margin = new Padding(8)
            });
        }
        if (!timeline.Ok || timeline.Value is null)
        {
            timelineList.Controls.Add(new Label { Text = timeline.Message, AutoSize = true });
        }
        else
        {
            foreach (var item in timeline.Value)
            {
                timelineList.Controls.Add(new Label
                {
                    Text = $"{item.When.ToLocalTime():g} — {item.Title}" +
                           (string.IsNullOrWhiteSpace(item.Detail) ? "" : $" — {item.Detail}") +
                           (string.IsNullOrWhiteSpace(item.ByStaffName) ? "" : $" ({item.ByStaffName})"),
                    AutoSize = true,
                    MaximumSize = new Size(360, int.MaxValue),
                    Margin = new Padding(8)
                });
            }
        }
        UpdateRoleActions();
    }

    private async Task RunUiAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineView.RunUiAsync", ex);
            if (!IsDisposed)
                ShowStatus("The pipeline action could not be completed. Try again.", true);
        }
    }

    private void CloseDetail()
    {
        _selectedLeadId = null;
        splitDetail.Panel2Collapsed = true;
    }

    private void UpdateRoleActions()
    {
        if (_presenter is null) return;
        var canMutate = _presenter.CanMutate;
        var selectedCard = _board?.Columns.SelectMany(column => column.Cards)
            .FirstOrDefault(card => card.LeadId == _selectedLeadId);
        var selectedStage = _board?.Columns.SelectMany(column => column.Cards)
            .FirstOrDefault(card => card.LeadId == _selectedLeadId)?.Stage;
        var canRequestClosed = selectedStage == _presenter.ClosingStage;
        var requestClosedReason = !canMutate
            ? _presenter.MutationUnavailableReason
            : canRequestClosed
                ? null
                : $"Request Closed is available only from {_presenter.StageDisplayName(_presenter.ClosingStage)}.";
        btnConfigureStages.Visible = _presenter.IsAdmin;
        btnRecordCase.Visible = _presenter.CanActOnLeads && _presenter.CanRecordCases;
        var canSetViewingDate = _presenter.CanManageViewingDates
            && selectedStage is not (LeadStage.Closed or LeadStage.Lost);
        var viewingDateReason = !_presenter.CanActOnLeads
            ? "Only Agents and Tenant Admins can set a viewing date."
            : !_presenter.CanManageViewingDates
                ? _presenter.MutationUnavailableReason
                : selectedStage is null
                    ? "Select a lead first."
                    : selectedStage is LeadStage.Closed or LeadStage.Lost
                        ? "Viewing dates are available only for open leads."
                        : null;
        viewingDateLayout.Visible = _presenter.CanActOnLeads;
        dtpViewingDate.Enabled = canSetViewingDate && selectedCard is not null;
        _tooltip.SetToolTip(dtpViewingDate, viewingDateReason ?? string.Empty);
        var canSendText = _presenter.CanSendContactMessages && selectedCard is { CanText: true }
            && selectedCard.Stage is not (LeadStage.Closed or LeadStage.Lost);
        var canSendEmail = _presenter.CanSendContactMessages && selectedCard is { CanEmail: true }
            && selectedCard.Stage is not (LeadStage.Closed or LeadStage.Lost);
        var textReason = selectedCard is null
            ? "Select a lead first. WayPlot does not send messages; it only opens your SMS app."
            : selectedCard.Stage is LeadStage.Closed or LeadStage.Lost
                ? "This lead is already finished. WayPlot does not send messages; it only opens your SMS app."
                : selectedCard.CanText
                    ? null
                    : "A mobile number and SMS consent are required. WayPlot does not send messages; it only opens your SMS app.";
        var emailReason = selectedCard is null
            ? "Select a lead first. WayPlot does not send messages; it only opens your email app."
            : selectedCard.Stage is LeadStage.Closed or LeadStage.Lost
                ? "This lead is already finished. WayPlot does not send messages; it only opens your email app."
                : selectedCard.CanEmail
                    ? null
                    : "An email address and email consent are required. WayPlot does not send messages; it only opens your email app.";
        ButtonStyle.ApplyAvailability([
            new ButtonAvailability(btnMove, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnLogCall, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnLogText, _presenter.CanSendContactMessages, canSendText, textReason, false),
            new ButtonAvailability(btnLogEmail, _presenter.CanSendContactMessages, canSendEmail, emailReason, false),
            new ButtonAvailability(btnLogViewing, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnAddNote, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnQuickReplied, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnQuickContacted, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnQuickViewingAttended, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnQuickViewingRequested, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnRequestClosed, canMutate, canMutate && canRequestClosed, requestClosedReason, false),
            new ButtonAvailability(btnSwitchLot, canMutate, canMutate, _presenter.MutationUnavailableReason, false),
            new ButtonAvailability(btnSaveViewingDate, _presenter.CanActOnLeads,
                canSetViewingDate && selectedCard is not null,
                viewingDateReason ?? (selectedCard is null ? "Select a lead first." : null), false),
            new ButtonAvailability(btnRecordCase, btnRecordCase.Visible,
                btnRecordCase.Visible && canMutate && selectedCard is not null,
                selectedCard is null ? "Select a lead first." : _presenter.MutationUnavailableReason, false)
        ], _tooltip);
        if (btnLogText.Enabled)
            _tooltip.SetToolTip(btnLogText, "Opens your SMS app; WayPlot does not send messages.");
        if (btnLogEmail.Enabled)
            _tooltip.SetToolTip(btnLogEmail, "Opens your email app; WayPlot does not send messages.");
        btnOpenContact.Visible = true;
        btnShowMap.Visible = true;
    }

    private async Task OpenServiceCaseDialogAsync()
    {
        if (_presenter is null || _selectedLeadId is not { } leadId || !_presenter.CanRecordCases)
            return;
        var card = _board?.Columns.SelectMany(column => column.Cards)
            .FirstOrDefault(item => item.LeadId == leadId);
        if (card is null) return;
        var parcelResult = await _presenter.ParcelsAsync();
        if (!parcelResult.Ok || parcelResult.Value is null)
        {
            ShowStatus(parcelResult.Message, true);
            return;
        }
        var parcel = parcelResult.Value.FirstOrDefault(item => item.Id == card.ParcelId);
        if (parcel is null)
        {
            ShowStatus("The selected parcel could not be loaded.", true);
            return;
        }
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
            [new ServiceCaseDialogOption(
                leadId, $"{card.ParcelLabel} — {card.StageName}", ParcelId: card.ParcelId)],
            [new ServiceCaseDialogOption(parcel.Id, parcel.Label)],
            [],
            staffResult.Value.Where(staff => staff.IsActive
                    && (staff.Role is Roles.TenantAdmin or Roles.Agent))
                .Select(staff => new ServiceCaseDialogOption(staff.Id, staff.DisplayName)).ToArray(),
            initialLeadId: leadId,
            initialParcelId: parcel.Id);
        dialog.SaveHandler = _presenter.RecordServiceCaseAsync;
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK && dialog.Result is { Ok: true } result)
            ShowStatus(result.Message, false);
        else if (dialog.Result is { Ok: false } failed)
            ShowStatus(failed.Message, true);
    }

    private async Task ConfigureStagesAsync()
    {
        if (_presenter is null || !_presenter.IsAdmin) return;
        var stages = await _presenter.GetPipelineStagesForAdminAsync();
        if (!stages.Ok || stages.Value is null)
        {
            ShowStatus(stages.Message, true);
            return;
        }

        using var dialog = new PipelineStagesDialog(stages.Value, _presenter.SavePipelineStagesAsync);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        ShowStatus(dialog.Result?.Message ?? "Pipeline stages saved.", false);
        await ReloadAsync();
    }

    private void ScrollBoardFromMouse()
    {
        var point = boardPanel.PointToClient(Cursor.Position);
        if (point.X < 48)
            boardPanel.HorizontalScroll.Value = Math.Max(0, boardPanel.HorizontalScroll.Value - 24);
        else if (point.X > boardPanel.Width - 48)
            boardPanel.HorizontalScroll.Value = Math.Min(boardPanel.HorizontalScroll.Maximum,
                boardPanel.HorizontalScroll.Value + 24);
    }

    private static readonly string InspectorWidthPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WayPlot", "parcel-map.settings");

    private void LoadDetailWidth()
    {
        try
        {
            if (File.Exists(InspectorWidthPath)
                && int.TryParse(File.ReadAllText(InspectorWidthPath), out var width)
                && width >= splitDetail.Panel2MinSize)
                _preferredDetailWidth = width;
        }
        catch { }
    }

    private int _preferredDetailWidth = 380;

    private void ApplyPreferredDetailWidth()
    {
        var max = splitDetail.ClientSize.Width - splitDetail.Panel1MinSize - splitDetail.SplitterWidth;
        if (max < splitDetail.Panel2MinSize) return;
        splitDetail.SplitterDistance = splitDetail.ClientSize.Width
            - Math.Clamp(_preferredDetailWidth, splitDetail.Panel2MinSize, max)
            - splitDetail.SplitterWidth;
    }

    private void SaveDetailWidth()
    {
        if (splitDetail.Panel2Collapsed) return;
        var width = splitDetail.ClientSize.Width - splitDetail.SplitterDistance - splitDetail.SplitterWidth;
        if (width < splitDetail.Panel2MinSize) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(InspectorWidthPath)!);
            File.WriteAllText(InspectorWidthPath, width.ToString());
        }
        catch { }
    }

    private sealed record ParcelFilter(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record StaffFilter(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }
}
