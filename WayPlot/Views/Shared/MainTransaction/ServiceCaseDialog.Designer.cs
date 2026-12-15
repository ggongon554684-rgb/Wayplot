using WayPlot.domain.Entities;

#nullable disable
namespace WayPlot.Views.Shared.MainTransaction;

partial class ServiceCaseDialog
{
    private TableLayoutPanel layout;
    private ComboBox cboKind;
    private ComboBox cboChannel;
    private DateTimePicker dtpOccurredAt;
    private TextBox txtSummary;
    private TextBox txtDetails;
    private ComboBox cboRating;
    private ComboBox cboSubjectStaff;
    private ComboBox cboLead;
    private ComboBox cboParcel;
    private ComboBox cboDeal;

    private void InitializeComponent()
    {
        layout = new TableLayoutPanel();
        cboKind = new ComboBox();
        cboChannel = new ComboBox();
        dtpOccurredAt = new DateTimePicker();
        txtSummary = new TextBox();
        txtDetails = new TextBox();
        cboRating = new ComboBox();
        cboSubjectStaff = new ComboBox();
        cboLead = new ComboBox();
        cboParcel = new ComboBox();
        cboDeal = new ComboBox();
        layout.SuspendLayout();
        SuspendLayout();

        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowCount = 10;
        for (var row = 0; row < layout.RowCount; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Dock = DockStyle.Top;
        layout.AutoSize = true;
        layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        layout.Padding = new Padding(12);
        layout.Name = "layout";

        cboKind.Name = "cboKind";
        cboChannel.Name = "cboChannel";
        ConfigureCombo(cboKind);
        ConfigureCombo(cboChannel);
        ConfigureCombo(cboRating);
        ConfigureCombo(cboSubjectStaff);
        ConfigureCombo(cboLead);
        ConfigureCombo(cboParcel);
        ConfigureCombo(cboDeal);
        dtpOccurredAt.Dock = DockStyle.Fill;
        txtSummary.Dock = DockStyle.Fill;
        txtSummary.MaxLength = 200;
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Multiline = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.MaxLength = 2000;

        AddRow("Kind", cboKind, 0);
        AddRow("Channel", cboChannel, 1);
        AddRow("When", dtpOccurredAt, 2);
        AddRow("Summary", txtSummary, 3);
        AddRow("Details", txtDetails, 4);
        AddRow("Rating", cboRating, 5);
        AddRow("Complaint is about", cboSubjectStaff, 6);
        AddRow("Lead", cboLead, 7);
        AddRow("Parcel", cboParcel, 8);
        AddRow("Deal", cboDeal, 9);
        ContentPanel.Controls.Add(layout);

        Name = "ServiceCaseDialog";
        layout.ResumeLayout(false);
        layout.PerformLayout();
        ResumeLayout(false);
    }

    private void AddRow(string label, Control control, int row)
    {
        // Top-aligned rather than filled: on the tall Details row a filled label floats into
        // the middle of the box and reads as a caption for the field below it.
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left | AnchorStyles.Top,
            Margin = new Padding(0, LogicalToDeviceUnits(6), 3, 0),
            Text = label,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, row);
        layout.Controls.Add(control, 1, row);
    }

    private static void ConfigureCombo(ComboBox combo)
    {
        combo.Dock = DockStyle.Fill;
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
    }
}
