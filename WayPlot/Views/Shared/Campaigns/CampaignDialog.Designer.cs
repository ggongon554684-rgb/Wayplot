#nullable enable
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.Campaigns;

partial class CampaignDialog
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _layout = new TableLayoutPanel();
        _nameLabel = new Label();
        _nameBox = new TextBox();
        _parcelLabel = new Label();
        _parcelPicker = new ParcelPickerControl();
        _offerLabel = new Label();
        _offerBox = new TextBox();
        _offerStack = new TableLayoutPanel();
        _promoHint = new Label();
        _promoRow = new FlowLayoutPanel();
        _promoAddRow = new FlowLayoutPanel();
        _promoAddBox = new TextBox();
        _promoAddButton = new StyledButton();
        _datesLabel = new Label();
        _datesRow = new FlowLayoutPanel();
        _fromPicker = new DateTimePicker();
        _toPicker = new DateTimePicker();
        _channelLabel = new Label();
        _channelCombo = new ComboBox();
        _subjectLabel = new Label();
        _subjectBox = new TextBox();
        _bodyLabel = new Label();
        _bodyBox = new TextBox();
        _bodyCount = new Label();
        _audienceLabel = new Label();
        _audienceRow = new TableLayoutPanel();
        _temperatureRow = new FlowLayoutPanel();
        _coldCheck = new CheckBox();
        _warmCheck = new CheckBox();
        _hotCheck = new CheckBox();
        _sourceCombo = new ComboBox();
        _parcelList = new CheckedListBox();
        _previewRow = new FlowLayoutPanel();
        _previewButton = new StyledButton();
        _reasonLabel = new Label();
        _reasonBox = new TextBox();
        _goalLabel = new Label();
        _goalRow = new FlowLayoutPanel();
        _goalMetricCombo = new ComboBox();
        _goalTargetBox = new NumericUpDown();
        _goalWindowBox = new NumericUpDown();
        _goalHint = new Label();
        _previewLabel = new Label();
        _buttons = new FlowLayoutPanel();
        _cancelButton = new StyledButton();
        _okButton = new StyledButton();
        _layout.SuspendLayout();
        _offerStack.SuspendLayout();
        _promoRow.SuspendLayout();
        _promoAddRow.SuspendLayout();
        _datesRow.SuspendLayout();
        _audienceRow.SuspendLayout();
        _temperatureRow.SuspendLayout();
        _previewRow.SuspendLayout();
        _buttons.SuspendLayout();
        SuspendLayout();

        // _layout
        _layout.Dock = DockStyle.Fill;
        _layout.ColumnCount = 2;
        _layout.RowCount = 13;
        _layout.Padding = new Padding(Theme.SpaceLg);
        _layout.BackColor = Theme.Surface;
        _layout.AutoScroll = true;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        // labels
        foreach (var label in new[] { _nameLabel, _parcelLabel, _offerLabel, _datesLabel, _channelLabel, _subjectLabel, _bodyLabel, _audienceLabel, _reasonLabel, _goalLabel })
        {
            label.AutoSize = true;
            label.ForeColor = Theme.TextMuted;
            label.Margin = new Padding(0, 8, Theme.SpaceMd, 0);
        }

        _nameLabel.Text = "Campaign name";
        _parcelLabel.Text = "Parcel";
        _offerLabel.Text = "Offer";
        _datesLabel.Text = "Valid dates";
        _channelLabel.Text = "Channel";
        _subjectLabel.Text = "Email subject";
        _bodyLabel.Text = "Message";
        _audienceLabel.Text = "Audience";
        _reasonLabel.Text = "Why this campaign";
        _goalLabel.Text = "Goal";
        _reasonBox.Multiline = true;
        _reasonBox.ScrollBars = ScrollBars.Vertical;
        _reasonBox.Height = 64;
        _reasonBox.Dock = DockStyle.Top;
        _reasonBox.PlaceholderText = "Required: what this campaign should achieve.";

        _nameBox.Dock = DockStyle.Top;
        _offerBox.Dock = DockStyle.Fill;
        _subjectBox.Dock = DockStyle.Top;
        _bodyBox.Multiline = true;
        _bodyBox.ScrollBars = ScrollBars.Vertical;
        _bodyBox.Height = 130;
        _bodyBox.Dock = DockStyle.Top;
        _bodyCount.AutoSize = true;
        _bodyCount.ForeColor = Theme.TextMuted;

        _parcelPicker.Height = 150;
        _parcelPicker.Dock = DockStyle.Top;

        // Offer and its checklist share one cell: the headline offer, then the promotions the
        // campaign includes, then the box that adds a promotion of the admin's own.
        _offerStack.ColumnCount = 1;
        _offerStack.RowCount = 4;
        _offerStack.AutoSize = true;
        _offerStack.Dock = DockStyle.Top;
        _offerStack.Margin = Padding.Empty;
        _offerStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < 4; row++)
            _offerStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _promoHint.AutoSize = true;
        _promoHint.Font = Theme.Small;
        _promoHint.ForeColor = Theme.TextMuted;
        _promoHint.Margin = new Padding(0, Theme.SpaceSm, 0, 0);
        _promoHint.Text = "Promotions included — the offer runs for the valid dates below.";

        _promoRow.AutoSize = true;
        _promoRow.WrapContents = true;
        _promoRow.Dock = DockStyle.Top;
        _promoRow.Margin = new Padding(0, Theme.SpaceXs, 0, 0);

        _promoAddRow.AutoSize = true;
        _promoAddRow.WrapContents = false;
        _promoAddRow.Dock = DockStyle.Top;
        _promoAddRow.Margin = new Padding(0, Theme.SpaceXs, 0, 0);
        _promoAddBox.Width = 240;
        _promoAddBox.PlaceholderText = "Add another promotion";
        _promoAddButton.Text = "Add promotion";
        _promoAddButton.Kind = ButtonKind.Secondary;
        _promoAddButton.AutoSize = true;
        _promoAddRow.Controls.Add(_promoAddBox);
        _promoAddRow.Controls.Add(_promoAddButton);

        _offerStack.Controls.Add(_offerBox, 0, 0);
        _offerStack.Controls.Add(_promoHint, 0, 1);
        _offerStack.Controls.Add(_promoRow, 0, 2);
        _offerStack.Controls.Add(_promoAddRow, 0, 3);

        _datesRow.AutoSize = true;
        _datesRow.WrapContents = false;
        _fromPicker.Format = DateTimePickerFormat.Short;
        _toPicker.Format = DateTimePickerFormat.Short;
        _toPicker.Margin = new Padding(Theme.SpaceMd, 0, 0, 0);
        _datesRow.Controls.Add(_fromPicker);
        _datesRow.Controls.Add(_toPicker);

        _channelCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _channelCombo.Width = 160;

        _temperatureRow.AutoSize = true;
        _temperatureRow.WrapContents = false;
        _coldCheck.Text = "Cold";
        _warmCheck.Text = "Warm";
        _hotCheck.Text = "Hot";
        _temperatureRow.Controls.Add(_coldCheck);
        _temperatureRow.Controls.Add(_warmCheck);
        _temperatureRow.Controls.Add(_hotCheck);

        _sourceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _sourceCombo.Width = 200;

        _parcelList.CheckOnClick = true;
        _parcelList.Height = 110;
        _parcelList.Dock = DockStyle.Top;
        _parcelList.DisplayMember = "Label";

        _audienceRow.ColumnCount = 2;
        _audienceRow.RowCount = 2;
        _audienceRow.AutoSize = true;
        _audienceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        _audienceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        _audienceRow.Controls.Add(_temperatureRow, 0, 0);
        _audienceRow.Controls.Add(_sourceCombo, 1, 0);
        _audienceRow.Controls.Add(_parcelList, 0, 1);
        _audienceRow.SetColumnSpan(_parcelList, 2);

        _previewButton.Text = "Count recipients";
        _previewButton.Kind = ButtonKind.Secondary;
        _previewButton.AutoSize = true;
        _previewLabel.AutoSize = true;
        _previewLabel.ForeColor = Theme.TextMuted;
        _previewLabel.Margin = new Padding(Theme.SpaceMd, 9, 0, 0);
        _previewRow.AutoSize = true;
        _previewRow.Controls.Add(_previewButton);
        _previewRow.Controls.Add(_previewLabel);

        // _buttons
        _buttons.Dock = DockStyle.Bottom;
        _buttons.FlowDirection = FlowDirection.RightToLeft;
        _buttons.Padding = new Padding(Theme.SpaceLg, Theme.SpaceSm, Theme.SpaceLg, Theme.SpaceMd);
        _buttons.AutoSize = true;
        _okButton.Text = "Save draft";
        _okButton.AutoSize = true;
        _cancelButton.Text = "Cancel";
        _cancelButton.Kind = ButtonKind.Secondary;
        _cancelButton.AutoSize = true;
        _buttons.Controls.Add(_okButton);
        _buttons.Controls.Add(_cancelButton);

        _layout.Controls.Add(_nameLabel, 0, 0);
        _layout.Controls.Add(_nameBox, 1, 0);
        _layout.Controls.Add(_parcelLabel, 0, 1);
        _layout.Controls.Add(_parcelPicker, 1, 1);
        _layout.Controls.Add(_offerLabel, 0, 2);
        _layout.Controls.Add(_offerStack, 1, 2);
        _layout.Controls.Add(_datesLabel, 0, 3);
        _layout.Controls.Add(_datesRow, 1, 3);
        _layout.Controls.Add(_channelLabel, 0, 4);
        _layout.Controls.Add(_channelCombo, 1, 4);
        _layout.Controls.Add(_subjectLabel, 0, 5);
        _layout.Controls.Add(_subjectBox, 1, 5);
        _layout.Controls.Add(_bodyLabel, 0, 6);
        _layout.Controls.Add(_bodyBox, 1, 6);
        _layout.Controls.Add(_bodyCount, 1, 7);
        _layout.Controls.Add(_audienceLabel, 0, 8);
        _layout.Controls.Add(_audienceRow, 1, 8);
        _layout.Controls.Add(_previewRow, 1, 9);
        _layout.SetColumnSpan(_previewRow, 2);
        _layout.Controls.Add(_reasonLabel, 0, 10);
        _layout.Controls.Add(_reasonBox, 1, 10);

        // Goal: one dashboard figure, a target and a window in days. The metric list is the
        // dashboard's own, so a goal can never ask for a number BI does not report.
        _goalRow.AutoSize = true;
        _goalRow.WrapContents = true;
        _goalRow.Dock = DockStyle.Top;
        _goalRow.Margin = new Padding(0, Theme.SpaceXs, 0, 0);
        _goalMetricCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _goalMetricCombo.Width = 240;
        _goalTargetBox.Minimum = 0;
        _goalTargetBox.Maximum = 1_000_000_000;
        _goalTargetBox.Width = 110;
        _goalTargetBox.DecimalPlaces = 0;
        _goalTargetBox.ThousandsSeparator = true;
        _goalTargetBox.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
        _goalWindowBox.Minimum = 1;
        _goalWindowBox.Maximum = 365;
        _goalWindowBox.Width = 70;
        _goalWindowBox.Value = 14;
        _goalWindowBox.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
        _goalHint.AutoSize = true;
        _goalHint.Font = Theme.Small;
        _goalHint.ForeColor = Theme.TextMuted;
        _goalHint.Text = "within days of sending";
        _goalHint.Margin = new Padding(Theme.SpaceSm, 6, 0, 0);
        _goalRow.Controls.Add(_goalMetricCombo);
        _goalRow.Controls.Add(_goalTargetBox);
        _goalRow.Controls.Add(_goalWindowBox);
        _goalRow.Controls.Add(_goalHint);
        _layout.Controls.Add(_goalRow, 1, 11);
        _layout.SetColumnSpan(_goalRow, 2);

        Controls.Add(_layout);
        Controls.Add(_buttons);
        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        _offerStack.ResumeLayout(false);
        _offerStack.PerformLayout();
        _promoRow.ResumeLayout(false);
        _promoAddRow.ResumeLayout(false);
        _datesRow.ResumeLayout(false);
        _audienceRow.ResumeLayout(false);
        _temperatureRow.ResumeLayout(false);
        _previewRow.ResumeLayout(false);
        _buttons.ResumeLayout(false);
        ResumeLayout(false);
    }

    private TableLayoutPanel _layout = null!;
    private Label _nameLabel = null!;
    private TextBox _nameBox = null!;
    private Label _parcelLabel = null!;
    private ParcelPickerControl _parcelPicker = null!;
    private Label _offerLabel = null!;
    private TextBox _offerBox = null!;
    private TableLayoutPanel _offerStack = null!;
    private Label _promoHint = null!;
    private FlowLayoutPanel _promoRow = null!;
    private FlowLayoutPanel _promoAddRow = null!;
    private TextBox _promoAddBox = null!;
    private StyledButton _promoAddButton = null!;
    private Label _datesLabel = null!;
    private FlowLayoutPanel _datesRow = null!;
    private DateTimePicker _fromPicker = null!;
    private DateTimePicker _toPicker = null!;
    private Label _channelLabel = null!;
    private ComboBox _channelCombo = null!;
    private Label _subjectLabel = null!;
    private TextBox _subjectBox = null!;
    private Label _bodyLabel = null!;
    private TextBox _bodyBox = null!;
    private Label _bodyCount = null!;
    private Label _audienceLabel = null!;
    private TableLayoutPanel _audienceRow = null!;
    private FlowLayoutPanel _temperatureRow = null!;
    private CheckBox _coldCheck = null!;
    private CheckBox _warmCheck = null!;
    private CheckBox _hotCheck = null!;
    private ComboBox _sourceCombo = null!;
    private CheckedListBox _parcelList = null!;
    private FlowLayoutPanel _previewRow = null!;
    private StyledButton _previewButton = null!;
    private Label _previewLabel = null!;
    private Label _reasonLabel = null!;
    private TextBox _reasonBox = null!;
    private Label _goalLabel = null!;
    private FlowLayoutPanel _goalRow = null!;
    private ComboBox _goalMetricCombo = null!;
    private NumericUpDown _goalTargetBox = null!;
    private NumericUpDown _goalWindowBox = null!;
    private Label _goalHint = null!;
    private FlowLayoutPanel _buttons = null!;
    private StyledButton _cancelButton = null!;
    private StyledButton _okButton = null!;
}
