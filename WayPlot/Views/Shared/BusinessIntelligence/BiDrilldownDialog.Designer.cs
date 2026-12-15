#nullable enable
using WayPlot.UI;

namespace WayPlot.Views.Shared.BusinessIntelligence;

partial class BiDrilldownDialog
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _layout = new TableLayoutPanel();
        _description = new Label();
        _grid = new DataGridView();
        _recordDetailsLabel = new Label();
        _recordDetails = new TextBox();
        _total = new Label();
        _layout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        SuspendLayout();

        // _layout
        _layout.Dock = DockStyle.Fill;
        _layout.ColumnCount = 1;
        _layout.RowCount = 5;
        _layout.BackColor = Theme.Surface;
        _layout.Margin = Padding.Empty;
        _layout.Name = "_layout";
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

        // _description
        _description.Dock = DockStyle.Fill;
        _description.Font = Theme.Small;
        _description.ForeColor = Theme.TextMuted;
        _description.TextAlign = ContentAlignment.TopLeft;
        _description.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
        _description.UseMnemonic = false;
        _description.Name = "_description";

        // _grid
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.BackgroundColor = Theme.Surface;
        _grid.BorderStyle = BorderStyle.None;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.MultiSelect = false;
        _grid.Name = "_grid";
        _grid.ReadOnly = true;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _recordDetailsLabel.Dock = DockStyle.Fill;
        _recordDetailsLabel.Font = Theme.BodyBold;
        _recordDetailsLabel.ForeColor = Theme.TextPrimary;
        _recordDetailsLabel.Text = "Selected case details";
        _recordDetailsLabel.TextAlign = ContentAlignment.MiddleLeft;
        _recordDetailsLabel.Margin = Padding.Empty;
        _recordDetailsLabel.Name = "_recordDetailsLabel";
        _recordDetailsLabel.Visible = false;

        _recordDetails.Dock = DockStyle.Fill;
        _recordDetails.Multiline = true;
        _recordDetails.ReadOnly = true;
        _recordDetails.ScrollBars = ScrollBars.Vertical;
        _recordDetails.BackColor = Theme.SurfaceAlt;
        _recordDetails.BorderStyle = BorderStyle.FixedSingle;
        _recordDetails.Margin = Padding.Empty;
        _recordDetails.Name = "_recordDetails";
        _recordDetails.Visible = false;

        // _total
        _total.Dock = DockStyle.Fill;
        _total.Font = Theme.BodyBold;
        _total.ForeColor = Theme.TextPrimary;
        _total.TextAlign = ContentAlignment.MiddleRight;
        _total.Margin = new Padding(0, Theme.SpaceSm, 0, 0);
        _total.UseMnemonic = false;
        _total.Name = "_total";

        _layout.Controls.Add(_description, 0, 0);
        _layout.Controls.Add(_grid, 0, 1);
        _layout.Controls.Add(_recordDetailsLabel, 0, 2);
        _layout.Controls.Add(_recordDetails, 0, 3);
        _layout.Controls.Add(_total, 0, 4);
        ContentPanel.Controls.Add(_layout);

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(900, 560);
        MinimumSize = new Size(720, 420);
        Name = "BiDrilldownDialog";
        Text = "Business intelligence";

        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
        ResumeLayout(false);
    }

    private TableLayoutPanel _layout = null!;
    private Label _description = null!;
    private DataGridView _grid = null!;
    private Label _recordDetailsLabel = null!;
    private TextBox _recordDetails = null!;
    private Label _total = null!;
}
