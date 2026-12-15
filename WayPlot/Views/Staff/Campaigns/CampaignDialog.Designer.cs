#nullable enable
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Staff.Campaigns;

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
        _scrollHost = new Panel();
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
        _reasonLabel = new Label();
        _reasonBox = new TextBox();
        _goalLabel = new Label();
        _goalRow = new FlowLayoutPanel();
        _goalMetricCombo = new ComboBox();
        _goalTargetBox = new NumericUpDown();
        _goalWindowBox = new NumericUpDown();
        _goalHint = new Label();
        _buttons = new FlowLayoutPanel();
        _cancelButton = new StyledButton();
        _okButton = new StyledButton();
        _scrollHost.SuspendLayout();
        _layout.SuspendLayout();
        _offerStack.SuspendLayout();
        _promoRow.SuspendLayout();
        _promoAddRow.SuspendLayout();
        _datesRow.SuspendLayout();
        _goalRow.SuspendLayout();
        _buttons.SuspendLayout();
        SuspendLayout();

        // _scrollHost
        _scrollHost.Dock = DockStyle.Fill;
        _scrollHost.AutoScroll = true;
        _scrollHost.BackColor = Theme.Surface;

        // _layout
        _layout.Dock = DockStyle.Top;
        _layout.AutoSize = true;
        _layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _layout.ColumnCount = 2;
        _layout.RowCount = 10;
        _layout.Padding = new Padding(Theme.SpaceLg);
        _layout.BackColor = Theme.Surface;
        _layout.AutoScroll = false;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < 10; row++)
            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // labels
        foreach (var label in new[] { _nameLabel, _parcelLabel, _offerLabel, _datesLabel, _channelLabel, _subjectLabel, _bodyLabel, _reasonLabel, _goalLabel })
        {
            label.AutoSize = true;
            label.UseMnemonic = false;
            label.ForeColor = Theme.TextMuted;
            label.Margin = new Padding(0, 8, Theme.SpaceMd, Theme.SpaceSm);
        }

        _nameLabel.Text = "Campaign name";
        _parcelLabel.Text = "Parcel";
        _offerLabel.Text = "Offer";
        _datesLabel.Text = "Valid dates";
        _channelLabel.Text = "Channel";
        _subjectLabel.Text = "Email subject";
        _bodyLabel.Text = "Message";
        _reasonLabel.Text = "Why this campaign";
        _goalLabel.Text = "Goal";
        _reasonBox.Multiline = true;
        _reasonBox.ScrollBars = ScrollBars.Vertical;
        _reasonBox.Height = 64;
        _reasonBox.Dock = DockStyle.Top;
        _reasonBox.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
        _reasonBox.PlaceholderText = "Required: what this campaign should achieve.";

        _nameBox.Dock = DockStyle.Top;
        _nameBox.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
        _offerBox.Dock = DockStyle.Top;
        _subjectBox.Dock = DockStyle.Top;
        _subjectBox.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
        _bodyBox.Multiline = true;
        _bodyBox.ScrollBars = ScrollBars.Vertical;
        _bodyBox.Height = 130;
        _bodyBox.Dock = DockStyle.Top;
        _bodyCount.AutoSize = true;
        _bodyCount.UseMnemonic = false;
        _bodyCount.ForeColor = Theme.TextMuted;
        _bodyCount.Margin = new Padding(0, 2, 0, Theme.SpaceSm);

        _parcelPicker.Height = 150;
        _parcelPicker.Dock = DockStyle.Top;
        _parcelPicker.Margin = new Padding(0, 0, 0, Theme.SpaceSm);

        // Offer and its checklist share one cell: the headline offer, then the promotions the
        // campaign includes, then the box that adds a promotion of the admin's own.
        _offerStack.ColumnCount = 1;
        _offerStack.RowCount = 4;
        _offerStack.AutoSize = true;
        _offerStack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _offerStack.Dock = DockStyle.Top;
        _offerStack.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
        _offerStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < 4; row++)
            _offerStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _promoHint.AutoSize = true;
        _promoHint.UseMnemonic = false;
        _promoHint.Font = Theme.Small;
        _promoHint.ForeColor = Theme.TextMuted;
        _promoHint.Margin = new Padding(0, Theme.SpaceSm, 0, 0);
        _promoHint.Text = "Promotions included — the offer runs for the valid dates below.";

        _promoRow.AutoSize = true;
        _promoRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _promoRow.WrapContents = true;
        _promoRow.Dock = DockStyle.Top;
        _promoRow.Margin = new Padding(0, Theme.SpaceXs, 0, 0);

        _promoAddRow.AutoSize = true;
        _promoAddRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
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
        _datesRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _datesRow.WrapContents = false;
        _datesRow.Dock = DockStyle.Top;
        _datesRow.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
        _fromPicker.Format = DateTimePickerFormat.Short;
        _fromPicker.Width = 140;
        _toPicker.Format = DateTimePickerFormat.Short;
        _toPicker.Width = 140;
        _toPicker.Margin = new Padding(Theme.SpaceMd, 0, 0, 0);
        _datesRow.Controls.Add(_fromPicker);
        _datesRow.Controls.Add(_toPicker);

        _channelCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _channelCombo.Width = 160;
        _channelCombo.Margin = new Padding(0, 0, 0, Theme.SpaceSm);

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
        _layout.Controls.Add(_reasonLabel, 0, 8);
        _layout.Controls.Add(_reasonBox, 1, 8);

        // Goal: one dashboard figure, a target and a window in days. The metric list is the
        // dashboard's own, so a goal can never ask for a number BI does not report.
        _goalRow.AutoSize = true;
        _goalRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _goalRow.WrapContents = true;
        _goalRow.Dock = DockStyle.Top;
        _goalRow.Margin = new Padding(0, Theme.SpaceXs, 0, Theme.SpaceSm);
        _goalMetricCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _goalMetricCombo.Width = 210;
        _goalTargetBox.Minimum = 0;
        _goalTargetBox.Maximum = 1_000_000_000;
        _goalTargetBox.Width = 100;
        _goalTargetBox.DecimalPlaces = 0;
        _goalTargetBox.ThousandsSeparator = true;
        _goalTargetBox.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
        _goalWindowBox.Minimum = 1;
        _goalWindowBox.Maximum = 365;
        _goalWindowBox.Width = 65;
        _goalWindowBox.Value = 14;
        _goalWindowBox.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
        _goalHint.AutoSize = true;
        _goalHint.UseMnemonic = false;
        _goalHint.Font = Theme.Small;
        _goalHint.ForeColor = Theme.TextMuted;
        _goalHint.Text = "within days of sending";
        _goalHint.Margin = new Padding(Theme.SpaceSm, 6, 0, 0);
        _goalRow.Controls.Add(_goalMetricCombo);
        _goalRow.Controls.Add(_goalTargetBox);
        _goalRow.Controls.Add(_goalWindowBox);
        _goalRow.Controls.Add(_goalHint);
        _layout.Controls.Add(_goalLabel, 0, 9);
        _layout.Controls.Add(_goalRow, 1, 9);

        _scrollHost.Controls.Add(_layout);
        Controls.Add(_scrollHost);
        Controls.Add(_buttons);
        _goalRow.ResumeLayout(false);
        _goalRow.PerformLayout();
        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        _scrollHost.ResumeLayout(false);
        _scrollHost.PerformLayout();
        _offerStack.ResumeLayout(false);
        _offerStack.PerformLayout();
        _promoRow.ResumeLayout(false);
        _promoAddRow.ResumeLayout(false);
        _datesRow.ResumeLayout(false);
        _buttons.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel _scrollHost = null!;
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
