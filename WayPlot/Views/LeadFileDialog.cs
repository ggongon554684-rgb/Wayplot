using System.ComponentModel;
using System.Globalization;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.UI;

namespace WayPlot.Views;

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
        lblContactInfo = new Label { AutoSize = true, Text = "Phone Ã‚Â· Email", UseMnemonic = false };
        lblParcel = new Label { AutoSize = true, Text = "Parcel", UseMnemonic = false };
        lblStage = new Label { AutoSize = true, Text = "Stage", UseMnemonic = false };
        lblOffer = new Label { AutoSize = true, Text = "Offer", UseMnemonic = false };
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
        colInteractionDate = new ColumnHeader { Text = "Occurred", Width = 180 };
        colInteractionNote = new ColumnHeader { Text = "Note", Width = 360 };
        listInteractions = NewList([
            colInteractionType, colInteractionChannel, colInteractionDate, colInteractionNote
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

        btnMoveStage = new StyledButton { Text = "Move stage...", Primary = true };
        var moveLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1
        };
        moveLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        moveLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        moveLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        moveLayout.Controls.Add(lblMove, 0, 0);
        moveLayout.Controls.Add(btnMoveStage, 1, 0);

        var section = new FormSection("Lead file");
        section.AddRows([
            new FieldRow(lblContactName) { LabelText = "Contact name" },
            new FieldRow(lblContactInfo) { LabelText = "Contact details" },
            new FieldRow(lblParcel) { LabelText = "Parcel" },
            new FieldRow(lblStage) { LabelText = "Pipeline stage" },
            new FieldRow(lblOffer) { LabelText = "Offer" },
            new FieldRow(lblHistory),
            new FieldRow(interactionHeader)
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
        btnLogInteraction.Click += (_, _) => AsyncUiEvent.Run(this, LogInteractionAsync, "Could not log the interaction. Try again.");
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
        ButtonStyle.Apply(btnLogInteraction, primary: false);
        ButtonStyle.Apply(btnClose, primary: false);
    }

    private async Task MoveStageAsync()
    {
        if (MoveHandler is null) return;

        using var dialog = new MoveStageDialog(_file.Stages);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is not { } move)
            return;

        var request = new MoveStageRequest(_file.Id, move.TargetStage, move.Note, move.LostReason);
        btnMoveStage.Enabled = false;
        try
        {
            var result = await MoveHandler(request);
            if (IsDisposed) return;
            ShowStatus(result.Message, !result.Ok);
            if (!result.Ok || LoadHandler is null) return;

            var refreshed = await LoadHandler(_file.Id);
            if (IsDisposed) return;
            if (!refreshed.Ok || refreshed.Value is null)
            {
                ShowStatus(refreshed.Message, true);
                return;
            }

            _file = refreshed.Value;
            ShowFile(_file);
            ShowStatus(result.Message, false);
        }
        finally
        {
            if (!IsDisposed) btnMoveStage.Enabled = true;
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
            InitialLeadText = $"{_file.ContactName} Ã¢â‚¬â€ {_file.ParcelLabel}",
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

    private void ShowFile(LeadFileDto file)
    {
        if (IsDisposed) return;
        lblContactName.Text = file.ContactName;
        lblContactInfo.Text = $"Phone: {Dash(file.ContactPhone)} Ã‚Â· Email: {Dash(file.ContactEmail)}";
        lblParcel.Text = "Parcel: " + file.ParcelLabel;
        lblStage.Text = "Stage: " + file.StageName;
        lblOffer.Text = file.OfferAmount is { } offer
            ? "Offer: Ã¢â€šÂ±" + offer.ToString("N0", CultureInfo.CurrentCulture)
            : "Offer: Ã¢â‚¬â€";

        listHistory.BeginUpdate();
        listHistory.Items.Clear();
        foreach (var row in file.History)
        {
            var from = row.FromStage is not null ? row.FromStageName : "Start";
            var item = new ListViewItem($"{from} Ã¢â€ â€™ {row.ToStageName}");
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
            item.SubItems.Add(row.OccurredAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));
            item.SubItems.Add(Dash(row.Note));
            listInteractions.Items.Add(item);
        }
        listInteractions.EndUpdate();
        UpdateActionAvailability();
    }

    private void UpdateActionAvailability()
    {
        ButtonStyle.ApplyAvailability(
            [
                new ButtonAvailability(btnMoveStage, CanMoveStage, CanMoveStage,
                    CanMoveStage ? null : MutationUnavailableReason, Primary: true),
                new ButtonAvailability(btnLogInteraction, CanLogInteraction, CanLogInteraction,
                    CanLogInteraction ? null : MutationUnavailableReason, Primary: false)
            ],
            _actionToolTip);
    }

    private void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.Muted;
    }

    private static string Dash(string? text) => string.IsNullOrWhiteSpace(text) ? "Ã¢â‚¬â€" : text;
}
