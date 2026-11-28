using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.UI;

namespace WayPlot.Views;

public partial class LogInteractionDialog : DialogBase
{
    private readonly InteractionChannel[] _channels = Enum.GetValues<InteractionChannel>();
    private readonly FieldRow _errorRow;
    private readonly List<Guid> _leadIds = [];
    private int _searchTicket;

    public LogInteractionDialog()
    {
        Heading = "Log interaction";

        txtLeadSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Search contact or parcel"
        };
        cboLead = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        lblLeadStatus = new Label { AutoSize = true, ForeColor = Theme.TextMuted };
        cboType = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        cboChannel = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        dtpOccurredAt = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Format = DateTimePickerFormat.Custom,
            ShowUpDown = true
        };
        txtNote = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            MaxLength = 2000,
            MinimumSize = new Size(0, LogicalToDeviceUnits(136))
        };
        cboRating = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        ratingLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 1
        };
        ratingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        ratingLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        ratingLayout.Controls.Add(cboRating, 0, 0);
        _errorRow = new FieldRow(new Label { AutoSize = true }) { LabelText = "Message" };

        components = new System.ComponentModel.Container();
        searchTimer = new System.Windows.Forms.Timer(components) { Interval = 300 };

        foreach (var kind in InteractionLogKinds.All)
            cboType.Items.Add(kind);
        foreach (var channel in _channels)
            cboChannel.Items.Add(EnumText.Pretty(channel));
        cboRating.Items.Add("No rating");
        for (var rating = 1; rating <= 5; rating++)
            cboRating.Items.Add(rating.ToString());
        cboType.SelectedIndex = 0;
        cboRating.SelectedIndex = 0;
        dtpOccurredAt.Value = DateTime.Now;
        UpdateInteractionFields();

        var section = new FormSection("Interaction details");
        section.AddRows([
            new FieldRow(txtLeadSearch) { LabelText = "Lead", Required = true },
            new FieldRow(cboLead) { LabelText = "Selected lead", Required = true },
            new FieldRow(lblLeadStatus) { LabelText = "Search result" },
            new FieldRow(cboType) { LabelText = "Type", Required = true },
            new FieldRow(cboChannel) { LabelText = "Channel", Required = true },
            new FieldRow(dtpOccurredAt) { LabelText = "When", Required = true },
            new FieldRow(txtNote) { LabelText = "Note" },
            new FieldRow(ratingLayout) { LabelText = "Rating" },
            _errorRow
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // SaveAsync sets OK only after a successful save, so the button itself stays None.
        btnSave = AddFooterButton("Log interaction", true, DialogResult.None);
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        cboType.SelectedIndexChanged += (_, _) => UpdateInteractionFields();
        txtLeadSearch.TextChanged += (_, _) => { searchTimer.Stop(); searchTimer.Start(); };
        searchTimer.Tick += (_, _) => AsyncUiEvent.Run(this, async () =>
        {
            searchTimer.Stop();
            await LoadLeadsAsync();
        }, "Could not search leads. Try again.");
        btnSave.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not save the interaction. Try again.");
        Shown += (_, _) => AsyncUiEvent.Run(this, InitializeLeadAsync, "Could not load the lead. Try again.");
        FormClosed += (_, _) => searchTimer.Stop();
        ratingLayout.Paint += ratingLayout_Paint;
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?, Task<ServiceResult<IReadOnlyList<LeadListItem>>>>? LeadSearchHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<LogInteractionRequest, Task<ServiceResult<InteractionListItem>>>? SaveHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Guid? InitialLeadId { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? InitialLeadText { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool LeadLocked { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<InteractionListItem>? Result { get; private set; }

    private async Task InitializeLeadAsync()
    {
        if (LeadLocked)
        {
            if (InitialLeadId is not { } leadId)
            {
                ShowLeadStatus("The selected lead could not be loaded.", true);
                return;
            }

            _leadIds.Clear();
            _leadIds.Add(leadId);
            cboLead.Items.Clear();
            cboLead.Items.Add(InitialLeadText ?? leadId.ToString());
            cboLead.SelectedIndex = 0;
            cboLead.Enabled = false;
            txtLeadSearch.Enabled = false;
            return;
        }

        await LoadLeadsAsync();
    }

    private async Task LoadLeadsAsync()
    {
        var ticket = ++_searchTicket;
        if (LeadLocked) return;
        if (LeadSearchHandler is null)
        {
            ShowLeadStatus("Lead search is unavailable.", true);
            return;
        }

        ShowLeadStatus("Loading leads...", false);
        var result = await LeadSearchHandler(txtLeadSearch.Text);
        if (IsDisposed || ticket != _searchTicket) return;
        if (!result.Ok || result.Value is null)
        {
            ShowLeadStatus(result.Message, true);
            return;
        }

        _leadIds.Clear();
        cboLead.BeginUpdate();
        cboLead.Items.Clear();
        foreach (var lead in result.Value)
        {
            _leadIds.Add(lead.Id);
            cboLead.Items.Add($"{lead.ContactName} — {lead.ParcelLabel} ({lead.StageName})");
        }
        cboLead.EndUpdate();
        ShowLeadStatus(result.Value.Count == 0 ? "No leads found." : $"{result.Value.Count} leads found.", false);
    }

    private void UpdateInteractionFields()
    {
        if (cboType.SelectedItem is not string kind) return;

        var requiredChannel = kind switch
        {
            InteractionLogKinds.Call => InteractionChannel.Call,
            InteractionLogKinds.Text => InteractionChannel.Sms,
            InteractionLogKinds.Viewing => InteractionChannel.Viewing,
            InteractionLogKinds.Email => InteractionChannel.Email,
            InteractionLogKinds.Note => InteractionChannel.Note,
            _ => (InteractionChannel?)null
        };
        if (requiredChannel is { } channel)
        {
            cboChannel.SelectedIndex = Array.IndexOf(_channels, channel);
            cboChannel.Enabled = false;
        }
        else
        {
            cboChannel.Enabled = true;
            if (cboChannel.SelectedIndex < 0)
                cboChannel.SelectedIndex = Array.IndexOf(_channels, InteractionChannel.Note);
        }

        var isFeedback = kind == InteractionLogKinds.Feedback;
        cboRating.Enabled = isFeedback;
        if (!isFeedback)
            cboRating.SelectedIndex = 0;
    }

    private async Task SaveAsync()
    {
        if (SaveHandler is null)
        {
            ShowError("Interaction logging is unavailable.");
            return;
        }
        if (cboLead.SelectedIndex < 0 || cboLead.SelectedIndex >= _leadIds.Count)
        {
            ShowError("Select a lead.");
            return;
        }
        if (cboType.SelectedItem is not string kind || cboChannel.SelectedIndex < 0)
        {
            ShowError("Choose an interaction type and channel.");
            return;
        }

        int? rating = kind == InteractionLogKinds.Feedback &&
                      cboRating.SelectedIndex > 0 &&
                      int.TryParse(cboRating.SelectedItem?.ToString(), out var parsedRating)
            ? parsedRating
            : null;
        var request = new LogInteractionRequest(
            _leadIds[cboLead.SelectedIndex],
            kind,
            _channels[cboChannel.SelectedIndex],
            dtpOccurredAt.Value.ToUniversalTime(),
            txtNote.Text,
            rating);

        _errorRow.ClearError();
        btnSave.Enabled = false;
        try
        {
            var result = await SaveHandler(request);
            if (IsDisposed) return;
            if (!result.Ok)
            {
                ShowError(result.Message);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;
        }
        finally
        {
            if (!IsDisposed) btnSave.Enabled = true;
        }
    }

    private void ShowLeadStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblLeadStatus.Text = text;
        lblLeadStatus.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private void ShowError(string text)
    {
        if (IsDisposed) return;
        _errorRow.SetError(text);
    }

    private void ratingLayout_Paint(object? sender, PaintEventArgs e)
    {

    }
}
