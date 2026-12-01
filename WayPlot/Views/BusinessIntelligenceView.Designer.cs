#nullable enable
using WayPlot.UI;

namespace WayPlot.Views;

partial class BusinessIntelligenceView
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            _toolTip.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _page = new Panel();
        _content = new TableLayoutPanel();
        _filterCard = new Card();
        _filterRow = new FlowLayoutPanel();
        _periodLabel = new Label();
        _periodCombo = new ComboBox();
        _agentLabel = new Label();
        _agentCombo = new ComboBox();
        _refreshButton = new StyledButton();
        _exportButton = new StyledButton();
        _kpiRow = new TableLayoutPanel();
        _chartsHost = new TableLayoutPanel();
        _statusLabel = new Label();
        _page.SuspendLayout();
        _content.SuspendLayout();
        _filterCard.SuspendLayout();
        _filterRow.SuspendLayout();
        SuspendLayout();

        // _page
        _page.Dock = DockStyle.Fill;
        _page.AutoScroll = true;
        _page.BackColor = Theme.Canvas;
        _page.Padding = new Padding(Theme.SpaceLg);
        _page.Name = "_page";

        // _content
        _content.Dock = DockStyle.Top;
        _content.AutoSize = true;
        _content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _content.ColumnCount = 1;
        _content.RowCount = 5;
        _content.BackColor = Theme.Canvas;
        _content.Margin = Padding.Empty;
        _content.Padding = Padding.Empty;
        _content.Name = "_content";
        _content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        // Filter, KPI cards, charts, caption. The view rewrites the KPI and chart row heights and
        // the grid column counts on resize; these values are the 1100 px-wide default.
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 232F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 840F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 460F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));

        // _filterCard
        _filterCard.Dock = DockStyle.Fill;
        _filterCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
        _filterCard.Name = "_filterCard";
        _filterCard.Title = string.Empty;

        // _filterRow
        _filterRow.Dock = DockStyle.Fill;
        _filterRow.FlowDirection = FlowDirection.LeftToRight;
        _filterRow.WrapContents = false;
        _filterRow.AutoSize = false;
        _filterRow.BackColor = Theme.Surface;
        _filterRow.Margin = Padding.Empty;
        _filterRow.Name = "_filterRow";

        // _periodLabel
        _periodLabel.AutoSize = true;
        _periodLabel.Font = Theme.SmallBold;
        _periodLabel.ForeColor = Theme.TextMuted;
        _periodLabel.Margin = new Padding(0, 9, Theme.SpaceSm, 0);
        _periodLabel.Text = "Period";
        _periodLabel.UseMnemonic = false;

        // _periodCombo
        _periodCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _periodCombo.FlatStyle = FlatStyle.Flat;
        _periodCombo.Font = Theme.Body;
        _periodCombo.Width = 150;
        _periodCombo.Margin = new Padding(0, 4, Theme.SpaceXl, 0);
        _periodCombo.Name = "_periodCombo";
        _periodCombo.AccessibleName = "Period filter";

        // _agentLabel
        _agentLabel.AutoSize = true;
        _agentLabel.Font = Theme.SmallBold;
        _agentLabel.ForeColor = Theme.TextMuted;
        _agentLabel.Margin = new Padding(0, 9, Theme.SpaceSm, 0);
        _agentLabel.Text = "Agent";
        _agentLabel.UseMnemonic = false;

        // _agentCombo
        _agentCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _agentCombo.FlatStyle = FlatStyle.Flat;
        _agentCombo.Font = Theme.Body;
        _agentCombo.Width = 220;
        _agentCombo.Margin = new Padding(0, 4, Theme.SpaceXl, 0);
        _agentCombo.Name = "_agentCombo";
        _agentCombo.AccessibleName = "Agent filter";

        // _refreshButton
        _refreshButton.Text = "Refresh";
        _refreshButton.Kind = ButtonKind.Secondary;
        _refreshButton.Width = 96;
        _refreshButton.Margin = new Padding(0, 3, 0, 0);
        _refreshButton.Name = "_refreshButton";

        // _exportButton
        _exportButton.Text = "Export CSV";
        _exportButton.Kind = ButtonKind.Secondary;
        _exportButton.Width = 110;
        _exportButton.Margin = new Padding(Theme.SpaceSm, 3, 0, 0);
        _exportButton.Name = "_exportButton";

        _filterRow.Controls.Add(_periodLabel);
        _filterRow.Controls.Add(_periodCombo);
        _filterRow.Controls.Add(_agentLabel);
        _filterRow.Controls.Add(_agentCombo);
        _filterRow.Controls.Add(_refreshButton);
        _filterRow.Controls.Add(_exportButton);
        _filterCard.Content.Controls.Add(_filterRow);

        // _kpiRow
        _kpiRow.Dock = DockStyle.Fill;
        // Three across at the 1100 px minimum; six across on a wide window (BusinessIntelligenceView.ReflowDashboard).
        _kpiRow.ColumnCount = 3;
        _kpiRow.RowCount = 2;
        _kpiRow.BackColor = Theme.Canvas;
        _kpiRow.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
        _kpiRow.Name = "_kpiRow";
        for (var index = 0; index < 2; index++)
            _kpiRow.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        for (var index = 0; index < 3; index++)
            _kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3));

        // _chartsHost
        _chartsHost.Dock = DockStyle.Fill;
        // Two columns at the 1100 px minimum; three columns on a wide window.
        _chartsHost.ColumnCount = 2;
        _chartsHost.RowCount = 3;
        _chartsHost.BackColor = Theme.Canvas;
        _chartsHost.Margin = Padding.Empty;
        _chartsHost.Name = "_chartsHost";
        for (var index = 0; index < 3; index++)
            _chartsHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / 3));
        for (var index = 0; index < 2; index++)
            _chartsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        // _statusLabel
        _statusLabel.AutoSize = false;
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.Font = Theme.Small;
        _statusLabel.ForeColor = Theme.TextMuted;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Name = "_statusLabel";

        _content.Controls.Add(_filterCard, 0, 0);
        _content.Controls.Add(_kpiRow, 0, 1);
        _content.Controls.Add(_chartsHost, 0, 2);
        _content.Controls.Add(_statusLabel, 0, 4);
        _page.Controls.Add(_content);

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        BackColor = Theme.Canvas;
        Controls.Add(_page);
        Name = "BusinessIntelligenceView";
        Size = new Size(1100, 760);

        _page.ResumeLayout(false);
        _page.PerformLayout();
        _content.ResumeLayout(false);
        _content.PerformLayout();
        _filterCard.ResumeLayout(false);
        _filterRow.ResumeLayout(false);
        _filterRow.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _page = null!;
    private TableLayoutPanel _content = null!;
    private Card _filterCard = null!;
    private FlowLayoutPanel _filterRow = null!;
    private Label _periodLabel = null!;
    private ComboBox _periodCombo = null!;
    private Label _agentLabel = null!;
    private ComboBox _agentCombo = null!;
    private StyledButton _refreshButton = null!;
    private StyledButton _exportButton = null!;
    private TableLayoutPanel _kpiRow = null!;
    private TableLayoutPanel _chartsHost = null!;
    private Label _statusLabel = null!;
}
