#nullable enable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.BusinessIntelligence;

partial class BiChartDetailDialog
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
        _chart = new BiChartControl();
        _description = new Label();
        _grid = new DataGridView();
        _analysisLabel = new Label();
        _analysis = new TextBox();
        _total = new Label();
        _layout.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        SuspendLayout();

        // _layout
        _layout.Dock = DockStyle.Fill;
        _layout.ColumnCount = 1;
        _layout.RowCount = 6;
        _layout.BackColor = Theme.Surface;
        _layout.Margin = Padding.Empty;
        _layout.Name = "_layout";
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        // The chart takes what is left, so the table below it never shrinks to a single row.
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 98F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

        // _chart
        _chart.Dock = DockStyle.Fill;
        _chart.Margin = Padding.Empty;
        _chart.Name = "_chart";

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

        // _analysisLabel
        _analysisLabel.Dock = DockStyle.Fill;
        _analysisLabel.Font = Theme.BodyBold;
        _analysisLabel.ForeColor = Theme.TextPrimary;
        _analysisLabel.Text = "Selected row";
        _analysisLabel.TextAlign = ContentAlignment.MiddleLeft;
        _analysisLabel.Margin = Padding.Empty;
        _analysisLabel.Name = "_analysisLabel";

        // _analysis
        _analysis.Dock = DockStyle.Fill;
        _analysis.Multiline = true;
        _analysis.ReadOnly = true;
        _analysis.ScrollBars = ScrollBars.Vertical;
        _analysis.BackColor = Theme.SurfaceAlt;
        _analysis.BorderStyle = BorderStyle.FixedSingle;
        _analysis.Margin = Padding.Empty;
        _analysis.Name = "_analysis";

        // _total
        _total.Dock = DockStyle.Fill;
        _total.Font = Theme.BodyBold;
        _total.ForeColor = Theme.TextPrimary;
        _total.TextAlign = ContentAlignment.MiddleRight;
        _total.Margin = new Padding(0, Theme.SpaceSm, 0, 0);
        _total.UseMnemonic = false;
        _total.Name = "_total";

        _layout.Controls.Add(_chart, 0, 0);
        _layout.Controls.Add(_description, 0, 1);
        _layout.Controls.Add(_grid, 0, 2);
        _layout.Controls.Add(_analysisLabel, 0, 3);
        _layout.Controls.Add(_analysis, 0, 4);
        _layout.Controls.Add(_total, 0, 5);
        ContentPanel.Controls.Add(_layout);

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(980, 720);
        MinimumSize = new Size(760, 520);
        Name = "BiChartDetailDialog";
        Text = "Business intelligence";

        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
        ResumeLayout(false);
    }

    private TableLayoutPanel _layout = null!;
    private BiChartControl _chart = null!;
    private Label _description = null!;
    private DataGridView _grid = null!;
    private Label _analysisLabel = null!;
    private TextBox _analysis = null!;
    private Label _total = null!;
}
