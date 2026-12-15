using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Presentation;
using WayPlot.Views.Shared.DealsPayments;
using WayPlot.Views.Staff.DealsPayments;
using WayPlot.Views.Staff.MainTransaction;

namespace WayPlot.Views.Shared.MainTransaction;

public partial class LeadFileDialog : DialogBase
{
    private LeadFileDto _file;
    private readonly ToolTip _actionToolTip = new();

    public LeadFileDialog(LeadFileDto file)
    {
        _file = file;
        Heading = "Lead file";
        Text = "Lead file";

        lblContactName = new Label { AutoSize = true, Text = "Contact", UseMnemonic = false };
        lblContactInfo = new Label { AutoSize = true, Text = "Phone · Email", UseMnemonic = false };
        lblParcel = new Label { AutoSize = true, Text = "Parcel", UseMnemonic = false };
        lblStage = new Label { AutoSize = true, Text = "Stage", UseMnemonic = false };
        lblOffer = new Label { AutoSize = true, Text = "Offer", UseMnemonic = false };
        lblScore = new Label
        {
            AutoSize = true,
            Font = Theme.BodyBold,
            Text = "—",
            UseMnemonic = false,
            AccessibleName = "Lead score and temperature"
        };
        lblScoreWhy = new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            MaximumSize = new Size(LogicalToDeviceUnits(560), 0),
            Text = string.Empty,
            UseMnemonic = false,
            AccessibleName = "Why this lead has its score"
        };
        lblHistory = new Label { AutoSize = true, Text = "Stage history (oldest first)", UseMnemonic = false };
        lblInteractions = new Label { AutoSize = true, Text = "Interactions (newest first)", UseMnemonic = false };
        lblMove = new Label { AutoSize = true, Text = "Stage", UseMnemonic = false };
        lblStatus = new Label { AutoSize = true, Text = string.Empty, UseMnemonic = false };

        colHistoryStage = new ColumnHeader { Text = "Stage", Width = 200 };
        colHistoryDate = new ColumnHeader { Text = "Changed", Width = 180 };
        colHistoryNote = new ColumnHeader { Text = "Note", Width = 390 };
        listHistory = NewList([colHistoryStage, colHistoryDate, colHistoryNote]);

        colInteractionType = new ColumnHeader { Text = "Type", Width = 130 };
        colInteractionChannel = new ColumnHeader { Text = "Channel", Width = 140 };
        colInteractionDirection = new ColumnHeader { Text = "Direction", Width = 130 };
        colInteractionDate = new ColumnHeader { Text = "Occurred", Width = 180 };
        colInteractionNote = new ColumnHeader { Text = "Note", Width = 360 };
        listInteractions = NewList([
            colInteractionType, colInteractionChannel, colInteractionDirection, colInteractionDate,
            colInteractionNote
        ]);


        btnLogInteraction = new StyledButton { Text = "Log interaction", Primary = false };
        var interactionHeader = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1
        };
        interactionHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        interactionHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        interactionHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        interactionHeader.Controls.Add(lblInteractions, 0, 0);
        interactionHeader.Controls.Add(btnLogInteraction, 1, 0);

        // Quick log: the presets live in the domain, so these buttons only choose one and hand it over.
        cboQuickChannel = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = LogicalToDeviceUnits(90)
        };
        cboQuickChannel.Items.AddRange(["Call", "Text", "Email"]);
        cboQuickChannel.SelectedIndex = 0;
        txtQuickNote = new TextBox
        {
            PlaceholderText = "Note (optional)",
            Width = LogicalToDeviceUnits(220)
        };
        btnQuickReplied = new StyledButton { Text = "Customer replied", Primary = false };
        btnQuickContacted = new StyledButton { Text = "We contacted", Primary = false };
        btnQuickViewingAttended = new StyledButton { Text = "Viewing attended", Primary = false };
        btnQuickViewingRequested = new StyledButton { Text = "Viewing requested", Primary = false };
        var quickLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = Padding.Empty
        };
        quickLayout.Controls.AddRange([
            cboQuickChannel, btnQuickReplied, btnQuickContacted, btnQuickViewingAttended,
            btnQuickViewingRequested, txtQuickNote
        ]);

        btnMoveStage = new StyledButton { Text = "Move stage...", Primary = true };
        btnRequestClosed = new StyledButton { Text = "Request Closed", Primary = false };
        var moveLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 1
        };
        moveLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        moveLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        moveLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        moveLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        moveLayout.Controls.Add(lblMove, 0, 0);
        moveLayout.Controls.Add(btnMoveStage, 1, 0);
        moveLayout.Controls.Add(btnRequestClosed, 2, 0);

        var section = new FormSection("Lead file");
        section.AddRows([
            new FieldRow(lblContactName) { LabelText = "Contact name" },
            new FieldRow(lblContactInfo) { LabelText = "Contact details" },
            new FieldRow(lblParcel) { LabelText = "Parcel" },
            new FieldRow(lblStage) { LabelText = "Pipeline stage" },
            new FieldRow(lblOffer) { LabelText = "Offer" },
            new FieldRow(lblScore) { LabelText = "Score" },
            new FieldRow(lblScoreWhy) { LabelText = "Why" },
            new FieldRow(lblHistory),
            new FieldRow(interactionHeader),
            new FieldRow(quickLayout) { LabelText = "Quick log" }
        ]);
        AddFillingListRow(section, listHistory, "Stage history");
        AddFillingListRow(section, listInteractions, "Interactions");
        section.AddRow(new FieldRow(moveLayout));
        section.AddRow(new FieldRow(lblStatus));
        AddSection(section);

        btnClose = AddFooterButton("Close", false, DialogResult.Cancel);
        AcceptButton = btnMoveStage;
        CancelButton = btnClose;

        btnMoveStage.Click += (_, _) => AsyncUiEvent.Run(this, MoveStageAsync, "Could not move the lead. Try again.");
        btnRequestClosed.Click += (_, _) => AsyncUiEvent.Run(this, OpenRequestClosedDialogAsync,
            "Could not open the Closed request. Try again.");
        btnLogInteraction.Click += (_, _) => AsyncUiEvent.Run(this, LogInteractionAsync, "Could not log the interaction. Try again.");
        btnQuickReplied.Click += (_, _) => AsyncUiEvent.Run(this,
            () => QuickLogAsync(QuickLogPresets.CustomerReplied(QuickChannel())),
            "Could not save the quick log. Try again.");
        btnQuickContacted.Click += (_, _) => AsyncUiEvent.Run(this,
            () => QuickLogAsync(QuickLogPresets.WeContacted(QuickChannel())),
            "Could not save the quick log. Try again.");
        btnQuickViewingAttended.Click += (_, _) => AsyncUiEvent.Run(this,
            () => QuickLogAsync(QuickLogPresets.ViewingAttended()),
            "Could not save the quick log. Try again.");
        btnQuickViewingRequested.Click += (_, _) => AsyncUiEvent.Run(this,
            () => QuickLogAsync(QuickLogPresets.ViewingRequested()),
            "Could not save the quick log. Try again.");
        btnClose.Click += (_, _) => Close();
        ApplyTheme();
        ShowFile(_file);
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<MoveStageRequest, Task<ServiceResult<LeadDto>>>? MoveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Guid, Task<ServiceResult<LeadFileDto>>>? LoadHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?, Task<ServiceResult<IReadOnlyList<LeadListItem>>>>? LeadSearchHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<LogInteractionRequest, Task<ServiceResult<InteractionListItem>>>? InteractionSaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Guid, Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>>>? AllowedMovesHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Task<ServiceResult<IReadOnlyList<DealCandidateItem>>>>? DealCandidatesHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CreateDealRequest, Task<ServiceResult<DealListItem>>>? RequestClosedHandler { get; set; }

    private bool _requestClosedConfigured;
    private bool _requestClosedRoleAllowed;
    private bool _requestClosedReadOnly;
    private string _requestClosedUnavailableReason = "This action is unavailable for your role.";
    private LeadMoveOptionDto? _requestClosedOption;

    private bool _moveConfigured;
    private bool _moveRoleAllowed;
    private bool _moveReadOnly;
    private string _moveUnavailableReason = "This action is unavailable for your role.";
    private IReadOnlyList<LeadMoveOptionDto>? _leadMoves;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanMoveStage { get; set; } = true;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanLogInteraction { get; set; } = true;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string MutationUnavailableReason { get; set; } = "This action is unavailable for your role.";

    public void ConfigureMutationActions(bool canMoveStage, bool canLogInteraction, string unavailableReason)
    {
        CanMoveStage = canMoveStage;
        CanLogInteraction = canLogInteraction;
        MutationUnavailableReason = unavailableReason;
        UpdateActionAvailability();
    }

    /// <summary>
    /// FIX2 L3: asks the existing allowed-moves service for the Closed option. The option itself
    /// carries the stage rule, so this view never compares stage names. Role denial hides the
    /// button; state denial keeps it visible and muted with the service reason.
    /// </summary>
    public async Task ConfigureRequestClosedButtonAsync(
        Guid leadId, bool roleAllowed, bool readOnly, string unavailableReason)
    {
        _requestClosedRoleAllowed = roleAllowed;
        _requestClosedReadOnly = readOnly;
        _requestClosedUnavailableReason = string.IsNullOrWhiteSpace(unavailableReason)
            ? "This action is unavailable for your role."
            : unavailableReason;
        _requestClosedOption = null;
        _requestClosedConfigured = true;

        if (!roleAllowed || AllowedMovesHandler is null)
        {
            ApplyRequestClosedAvailability();
            return;
        }

        try
        {
            var moves = await AllowedMovesHandler(leadId);
            if (IsDisposed) return;
            if (!moves.Ok || moves.Value is null)
            {
                ShowStatus(moves.Message, true);
                ApplyRequestClosedAvailability();
                return;
            }

            _requestClosedOption = moves.Value.FirstOrDefault(item => item.OpensClosedRequest);
            ApplyRequestClosedAvailability();
        }
        catch (Exception)
        {
            if (IsDisposed) return;
            ShowStatus("Closed request options are unavailable.", true);
            ApplyRequestClosedAvailability();
        }
    }

    /// <summary>
    /// FIX2 L4: loads the lead's allowed moves once and drives both stage actions. Move stage
    /// offers every non-Closed option the service allows; Request Closed keeps its L3 rule.
    /// </summary>
    public async Task ConfigureStageActionsAsync(
        Guid leadId, bool roleAllowed, bool readOnly, string unavailableReason)
    {
        var reason = string.IsNullOrWhiteSpace(unavailableReason)
            ? "This action is unavailable for your role."
            : unavailableReason;
        _moveRoleAllowed = roleAllowed;
        _moveReadOnly = readOnly;
        _moveUnavailableReason = reason;
        _requestClosedRoleAllowed = roleAllowed;
        _requestClosedReadOnly = readOnly;
        _requestClosedUnavailableReason = reason;
        _leadMoves = null;
        _requestClosedOption = null;
        _moveConfigured = true;
        _requestClosedConfigured = true;

        if (!roleAllowed || AllowedMovesHandler is null)
        {
            ApplyStageActions();
            return;
        }

        try
        {
            var moves = await AllowedMovesHandler(leadId);
            if (IsDisposed) return;
            if (!moves.Ok || moves.Value is null)
            {
                ShowStatus(moves.Message, true);
                ApplyStageActions();
                return;
            }

            _leadMoves = moves.Value;
            _requestClosedOption = moves.Value.FirstOrDefault(item => item.OpensClosedRequest);
            ApplyStageActions();
        }
        catch (Exception)
        {
            if (IsDisposed) return;
            ShowStatus("Stage options are unavailable.", true);
            ApplyStageActions();
        }
    }

    /// <summary>
    /// Headless save contract shared with CreateDealDialog: calls the presenter once, shows the
    /// service message inline and refreshes this lead file after a successful request.
    /// </summary>
    public async Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request)
    {
        if (RequestClosedHandler is null)
        {
            const string unavailable = "Closed requests are unavailable in this workspace.";
            ShowStatus(unavailable, true);
            return ServiceResult<DealListItem>.Fail(unavailable);
        }

        var result = await RequestClosedHandler(request);
        if (IsDisposed) return result;

        if (!result.Ok)
        {
            ShowStatus(result.Message, true);
            return result;
        }

        if (LoadHandler is not null)
        {
            var refreshed = await LoadHandler(_file.Id);
            if (IsDisposed) return result;
            if (!refreshed.Ok || refreshed.Value is null)
            {
                ShowStatus(refreshed.Message, true);
                return result;
            }

            _file = refreshed.Value;
            ShowFile(_file);
        }

        ShowStatus("Closed request submitted.", false);
        return result;
    }

    private async Task OpenRequestClosedDialogAsync()
    {
        if (DealCandidatesHandler is null || RequestClosedHandler is null)
        {
            ShowStatus("Closed requests are unavailable in this workspace.", true);
            return;
        }

        var candidates = await DealCandidatesHandler();
        if (IsDisposed) return;
        if (!candidates.Ok || candidates.Value is null)
        {
            ShowStatus(candidates.Message, true);
            return;
        }

        var candidate = candidates.Value.FirstOrDefault(item => item.LeadId == _file.Id);
        if (candidate is null)
        {
            ShowStatus("This lead is not eligible for a Closed request.", true);
            return;
        }

        using var dialog = new CreateDealDialog
        {
            Candidates = [candidate],
            SaveHandler = RequestClosedAsync
        };
        dialog.ShowDialog(this);
    }

    private ListView NewList(IEnumerable<ColumnHeader> columns)
    {
        var list = new ListView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            UseCompatibleStateImageBehavior = false,
            View = View.Details
        };
        list.Columns.AddRange(columns.ToArray());
        return list;
    }

    private void AddFillingListRow(FormSection section, ListView list, string label)
    {
        var row = new FieldRow(list)
        {
            LabelText = label,
            AutoSize = false,
            MinimumSize = new Size(0, LogicalToDeviceUnits(180))
        };
        section.AddRow(row);
        section.RowStyles[section.RowCount - 1] = new RowStyle(SizeType.Percent, 100F);
    }

    private void ApplyTheme()
    {
        lblContactName.Font = Theme.Heading;
        lblContactName.ForeColor = Theme.Navy;
        lblContactInfo.ForeColor = Theme.Muted;
        lblParcel.ForeColor = Theme.Text;
        lblStage.ForeColor = Theme.Text;
        lblOffer.ForeColor = Theme.Text;
        lblHistory.Font = Theme.BodyBold;
        lblHistory.ForeColor = Theme.Navy;
        lblInteractions.Font = Theme.BodyBold;
        lblInteractions.ForeColor = Theme.Navy;
        lblMove.ForeColor = Theme.Muted;
        lblStatus.ForeColor = Theme.Muted;
        listHistory.Font = Theme.Body;
        listHistory.BackColor = Theme.Surface;
        listHistory.ForeColor = Theme.Text;
        listInteractions.Font = Theme.Body;
        listInteractions.BackColor = Theme.Surface;
        listInteractions.ForeColor = Theme.Text;
        ButtonStyle.Apply(btnMoveStage, primary: true);
        ButtonStyle.Apply(btnRequestClosed, primary: false);
        ButtonStyle.Apply(btnLogInteraction, primary: false);
        ButtonStyle.Apply(btnClose, primary: false);
    }

    private async Task MoveStageAsync()
    {
        if (MoveHandler is null || IsDisposed) return;
        var choices = LeadStagePresentation.MoveStageChoices(_file.Stages, _leadMoves);
        if (choices.Count == 0)
        {
            ShowStatus(LeadStagePresentation.NoMoveReason, true);
            return;
        }

        using var dialog = new MoveStageDialog(choices);
        dialog.SelectStage(_file.Stage);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is not { } move)
            return;

        await SubmitMoveStageAsync(new MoveStageRequest(
            _file.Id, move.TargetStage, move.Note, move.LostReason));
    }

    /// <summary>
    /// Headless save contract for the stage move: the service message is shown inline, a refusal
    /// is never swallowed, and a successful move refreshes this lead file.
    /// </summary>
    public async Task<ServiceResult<LeadDto>> SubmitMoveStageAsync(MoveStageRequest request)
    {
        if (MoveHandler is null)
        {
            const string unavailable = "Stage moves are unavailable in this workspace.";
            ShowStatus(unavailable, true);
            return ServiceResult<LeadDto>.Fail(unavailable);
        }

        var wasEnabled = btnMoveStage.Enabled;
        btnMoveStage.Enabled = false;
        try
        {
            var result = await MoveHandler(request);
            if (IsDisposed) return result;
            ShowStatus(result.Message, !result.Ok);
            if (!result.Ok || LoadHandler is null) return result;

            var refreshed = await LoadHandler(_file.Id);
            if (IsDisposed) return result;
            if (!refreshed.Ok || refreshed.Value is null)
            {
                ShowStatus(refreshed.Message, true);
                return result;
            }

            _file = refreshed.Value;
            ShowFile(_file);
            ShowStatus(result.Message, false);
            return result;
        }
        finally
        {
            if (!IsDisposed) btnMoveStage.Enabled = wasEnabled;
        }
    }

    private async Task LogInteractionAsync()
    {
        if (LeadSearchHandler is null || InteractionSaveHandler is null || LoadHandler is null)
        {
            ShowStatus("Interaction logging is unavailable.", true);
            return;
        }

        using var dialog = new LogInteractionDialog
        {
            InitialLeadId = _file.Id,
            InitialLeadText = $"{_file.ContactName} — {_file.ParcelLabel}",
            LeadLocked = true,
            LeadSearchHandler = LeadSearchHandler,
            SaveHandler = InteractionSaveHandler
        };
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is not { } saved)
            return;

        var refreshed = await LoadHandler(_file.Id);
        if (IsDisposed) return;
        if (!refreshed.Ok || refreshed.Value is null)
        {
            ShowStatus(refreshed.Message, true);
            return;
        }

        _file = refreshed.Value;
        ShowFile(_file);
        ShowStatus(saved.Message, false);
    }

    private InteractionChannel QuickChannel() => cboQuickChannel.SelectedIndex switch
    {
        1 => InteractionChannel.Sms,
        2 => InteractionChannel.Email,
        _ => InteractionChannel.Call
    };

    private static string KindFor(InteractionChannel channel) => channel switch
    {
        InteractionChannel.Sms => InteractionLogKinds.Text,
        InteractionChannel.Email => InteractionLogKinds.Email,
        InteractionChannel.Viewing => InteractionLogKinds.Viewing,
        _ => InteractionLogKinds.Call
    };

    /// <summary>
    /// One click on a preset. A preset that logs an interaction goes through the same service the dialog
    /// uses; the viewing request moves the lead, because the stage is what scoring reads for it.
    /// </summary>
    private async Task QuickLogAsync(QuickLogPreset preset)
    {
        var note = string.IsNullOrWhiteSpace(txtQuickNote.Text) ? preset.Label : txtQuickNote.Text.Trim();

        if (preset.TargetStage is { } stage)
        {
            if (MoveHandler is null || LoadHandler is null)
            {
                ShowStatus("Quick log is unavailable.", true);
                return;
            }

            var moved = await MoveHandler(new MoveStageRequest(_file.Id, stage, note));
            if (IsDisposed) return;
            if (!moved.Ok)
            {
                ShowStatus(moved.Message, true);
                return;
            }

            txtQuickNote.Clear();
            await RefreshAsync(moved.Message);
            return;
        }

        if (InteractionSaveHandler is null || LoadHandler is null || preset.Channel is not { } channel)
        {
            ShowStatus("Quick log is unavailable.", true);
            return;
        }

        var saved = await InteractionSaveHandler(new LogInteractionRequest(
            _file.Id, KindFor(channel), channel, DateTime.Now, note, null, preset.Direction));
        if (IsDisposed) return;
        if (!saved.Ok)
        {
            ShowStatus(saved.Message, true);
            return;
        }

        txtQuickNote.Clear();
        await RefreshAsync(saved.Message);
    }

    private async Task RefreshAsync(string message)
    {
        if (LoadHandler is null) return;
        var refreshed = await LoadHandler(_file.Id);
        if (IsDisposed) return;
        if (!refreshed.Ok || refreshed.Value is null)
        {
            ShowStatus(refreshed.Message, true);
            return;
        }

        _file = refreshed.Value;
        ShowFile(_file);
        ShowStatus(message, false);
    }

    private void ShowFile(LeadFileDto file)
    {
        if (IsDisposed) return;
        lblContactName.Text = file.ContactName;
        lblContactInfo.Text = $"Phone: {Dash(file.ContactPhone)} · Email: {Dash(file.ContactEmail)}";
        lblParcel.Text = "Parcel: " + file.ParcelLabel;
        lblStage.Text = "Stage: " + file.StageName;
        lblOffer.Text = file.OfferAmount is { } offer
            ? "Offer: ₱" + offer.ToString("N0", CultureInfo.CurrentCulture)
            : "Offer: —";

        // Tier B only: the file explains its own band, and the lines add up to the score.
        lblScore.Text = file.Score is { } score
            ? $"{score.Score} points · {EnumText.Pretty(score.Temperature)}"
            : "Not scored in this plan.";
        lblScoreWhy.Text = file.Score is { Contributions.Count: > 0 } breakdown
            ? string.Join("   ", breakdown.Contributions.Select(item =>
                $"{item.Rule} {item.Points:+0;-#}"))
            : string.Empty;
        lblScoreWhy.Visible = !string.IsNullOrWhiteSpace(lblScoreWhy.Text);

        listHistory.BeginUpdate();
        listHistory.Items.Clear();
        foreach (var row in file.History)
        {
            var from = row.FromStage is not null ? row.FromStageName : "Start";
            var item = new ListViewItem($"{from} → {row.ToStageName}");
            item.SubItems.Add(row.ChangedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));
            item.SubItems.Add(Dash(row.Note));
            listHistory.Items.Add(item);
        }
        listHistory.EndUpdate();

        listInteractions.BeginUpdate();
        listInteractions.Items.Clear();
        foreach (var row in file.Interactions)
        {
            var item = new ListViewItem(EnumText.Pretty(row.Type));
            item.SubItems.Add(EnumText.Pretty(row.Channel));
            item.SubItems.Add(Dash(InteractionDirectionText.Describe(row.Direction)));
            item.SubItems.Add(row.OccurredAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));
            var legacyDetails = new List<string>();
            if (!string.IsNullOrWhiteSpace(row.Note))
                legacyDetails.Add(row.Note);
            if (row.Type == InteractionType.Feedback && row.Rating is { } rating)
                legacyDetails.Add($"Rating: {rating}/5");
            if (row.Type == InteractionType.Complaint && row.ComplaintStatus is { } complaintStatus)
                legacyDetails.Add($"Complaint: {EnumText.Pretty(complaintStatus)}");
            if (row.ResolvedAtUtc is { } resolvedAt)
                legacyDetails.Add($"Resolved: {resolvedAt.ToLocalTime():g}");
            item.SubItems.Add(Dash(string.Join(" — ", legacyDetails)));
            listInteractions.Items.Add(item);
        }
        listInteractions.EndUpdate();
        UpdateActionAvailability();
    }

    private void UpdateActionAvailability()
    {
        if (_moveConfigured)
            ApplyMoveStageAvailability();
        else
            ButtonStyle.ApplyAvailability(
                [new ButtonAvailability(btnMoveStage, CanMoveStage, CanMoveStage,
                    CanMoveStage ? null : MutationUnavailableReason, Primary: true)],
                _actionToolTip);
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnLogInteraction, CanLogInteraction, CanLogInteraction,
                CanLogInteraction ? null : MutationUnavailableReason, Primary: false),
             new ButtonAvailability(btnQuickReplied, CanLogInteraction, CanLogInteraction,
                CanLogInteraction ? null : MutationUnavailableReason, Primary: false),
             new ButtonAvailability(btnQuickContacted, CanLogInteraction, CanLogInteraction,
                CanLogInteraction ? null : MutationUnavailableReason, Primary: false),
             new ButtonAvailability(btnQuickViewingAttended, CanLogInteraction, CanLogInteraction,
                CanLogInteraction ? null : MutationUnavailableReason, Primary: false),
             new ButtonAvailability(btnQuickViewingRequested, CanMoveStage, CanMoveStage,
                CanMoveStage ? null : MutationUnavailableReason, Primary: false)],
            _actionToolTip);
        ApplyRequestClosedAvailability();
    }

    private void ApplyStageActions()
    {
        ApplyMoveStageAvailability();
        ApplyRequestClosedAvailability();
    }

    private void ApplyMoveStageAvailability()
    {
        if (!_moveConfigured) return;
        var state = LeadStagePresentation.MoveStageAction(
            _moveRoleAllowed, _moveReadOnly, _file.Stages, _leadMoves);
        var reason = state.Reason ?? _moveUnavailableReason;
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnMoveStage, state.Visible, state.Enabled,
                state.Enabled ? null : reason, Primary: true)],
            _actionToolTip);
    }

    private void ApplyRequestClosedAvailability()
    {
        if (!_requestClosedConfigured || _requestClosedOption is null)
        {
            ButtonStyle.ApplyAvailability(
                [new ButtonAvailability(btnRequestClosed, false, false, null, Primary: false)],
                _actionToolTip);
            return;
        }

        var view = DealActionPresentation.Apply(
            _requestClosedRoleAllowed,
            _requestClosedOption.Allowed,
            _requestClosedOption.Reason ?? _requestClosedUnavailableReason,
            _requestClosedReadOnly,
            mutation: true,
            ButtonKind.Secondary);
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnRequestClosed, view.Visible, view.Enabled, view.Reason, view.Kind)],
            _actionToolTip);
    }

    private void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.Muted;
    }

    private static string Dash(string? text) => string.IsNullOrWhiteSpace(text) ? "—" : text;
}
