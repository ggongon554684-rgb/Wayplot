#nullable enable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.Actions;

partial class ActionsView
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
        _page = new Panel();
        _content = new TableLayoutPanel();
        _filterCard = new Card();
        _filterRow = new FlowLayoutPanel();
        _rulesLabel = new Label();
        _refreshButton = new StyledButton();
        _dismissButton = new StyledButton();
        _editRulesButton = new StyledButton();
        components = new System.ComponentModel.Container();
        _actionToolTip = new ToolTip(components);
        _listCard = new Card();
        _listQueue = new ListView();
        colReminder = new ColumnHeader();
        colWhen = new ColumnHeader();
        _detailCard = new Card();
        _detailHost = new Panel();
        _statusLabel = new Label();
        _statusHost = new FlowLayoutPanel();
        _undoLink = new LinkLabel();
        _page.SuspendLayout();
        _content.SuspendLayout();
        _filterCard.SuspendLayout();
        _filterRow.SuspendLayout();
        _listCard.SuspendLayout();
        _detailCard.SuspendLayout();
        SuspendLayout();

        // _page
        _page.Dock = DockStyle.Fill;
        _page.BackColor = Theme.Canvas;
        _page.Padding = new Padding(Theme.SpaceLg);
        _page.Name = "_page";

        // _content
        _content.Dock = DockStyle.Fill;
        _content.ColumnCount = 2;
        _content.RowCount = 3;
        _content.BackColor = Theme.Canvas;
        _content.Margin = Padding.Empty;
        _content.Name = "_content";
        _content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        _content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
        _content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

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

        // _rulesLabel
        _rulesLabel.AutoSize = true;
        _rulesLabel.Font = Theme.Small;
        _rulesLabel.ForeColor = Theme.TextMuted;
        _rulesLabel.Margin = new Padding(0, 11, Theme.SpaceLg, 0);
        _rulesLabel.Text = "Reminder periods load with the list.";
        _rulesLabel.UseMnemonic = false;

        // _refreshButton
        _refreshButton.Text = "Refresh";
        _refreshButton.Kind = ButtonKind.Secondary;
        _refreshButton.Width = 96;
        _refreshButton.Margin = new Padding(0, 3, 0, 0);
        _refreshButton.Name = "_refreshButton";

        // _dismissButton
        _dismissButton.Text = "Dismiss";
        _dismissButton.Kind = ButtonKind.Secondary;
        _dismissButton.Width = 96;
        _dismissButton.Margin = new Padding(Theme.SpaceSm, 3, 0, 0);
        _dismissButton.Name = "_dismissButton";

        // _editRulesButton: Tenant Admin only. Other roles see it muted with the service's reason.
        _editRulesButton.Text = "Reminder rules";
        _editRulesButton.Kind = ButtonKind.Secondary;
        _editRulesButton.Width = 128;
        _editRulesButton.Margin = new Padding(Theme.SpaceSm, 3, 0, 0);
        _editRulesButton.Name = "_editRulesButton";
        _editRulesButton.AccessibleName = "Edit the reminder periods";

        _filterRow.Controls.Add(_rulesLabel);
        _filterRow.Controls.Add(_editRulesButton);
        _filterRow.Controls.Add(_refreshButton);
        _filterRow.Controls.Add(_dismissButton);
        _filterCard.Content.Controls.Add(_filterRow);

        // _listCard
        _listCard.Dock = DockStyle.Fill;
        _listCard.Margin = new Padding(0, 0, Theme.SpaceSm, 0);
        _listCard.Name = "_listCard";
        _listCard.Title = "Reminders";

        // _listQueue
        _listQueue.Dock = DockStyle.Fill;
        _listQueue.View = View.Details;
        _listQueue.FullRowSelect = true;
        _listQueue.HideSelection = false;
        _listQueue.MultiSelect = false;
        _listQueue.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _listQueue.BorderStyle = BorderStyle.None;
        _listQueue.Columns.AddRange(new[] { colReminder, colWhen });
        _listQueue.Name = "_listQueue";
        _listQueue.AccessibleName = "Reminders";
        colReminder.Text = "Reminder";
        colReminder.Width = 380;
        colWhen.Text = "When";
        colWhen.Width = 160;
        _listCard.Content.Controls.Add(_listQueue);

        // _detailCard
        _detailCard.Dock = DockStyle.Fill;
        _detailCard.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
        _detailCard.Name = "_detailCard";
        _detailCard.Title = "Reminder";

        // _detailHost
        _detailHost.Dock = DockStyle.Fill;
        _detailHost.BackColor = Theme.Surface;
        _detailHost.Name = "_detailHost";

        _detailCard.Content.Controls.Add(_detailHost);

        // _statusLabel
        _statusLabel.AutoSize = true;
        _statusLabel.Font = Theme.Small;
        _statusLabel.ForeColor = Theme.TextMuted;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Margin = new Padding(0, 0, Theme.SpaceSm, 0);
        _statusLabel.Name = "_statusLabel";

        // _undoLink: offered only while the last dismissal can still be put back.
        _undoLink.AutoSize = true;
        _undoLink.Font = Theme.SmallBold;
        _undoLink.LinkColor = Theme.Primary;
        _undoLink.ActiveLinkColor = Theme.PrimaryDark;
        _undoLink.Text = "Undo";
        _undoLink.TabStop = true;
        _undoLink.Visible = false;
        _undoLink.Margin = Padding.Empty;
        _undoLink.AccessibleName = "Undo the last dismissal";
        _undoLink.Name = "_undoLink";

        // _statusHost
        _statusHost.AutoSize = true;
        _statusHost.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _statusHost.Dock = DockStyle.Fill;
        _statusHost.FlowDirection = FlowDirection.LeftToRight;
        _statusHost.WrapContents = false;
        _statusHost.BackColor = Theme.Canvas;
        _statusHost.Margin = Padding.Empty;
        _statusHost.Name = "_statusHost";
        _statusHost.Controls.Add(_statusLabel);
        _statusHost.Controls.Add(_undoLink);

        _content.Controls.Add(_filterCard, 0, 0);
        _content.SetColumnSpan(_filterCard, 2);
        _content.Controls.Add(_listCard, 0, 1);
        _content.Controls.Add(_detailCard, 1, 1);
        _content.Controls.Add(_statusHost, 0, 2);
        _content.SetColumnSpan(_statusHost, 2);
        _page.Controls.Add(_content);

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        BackColor = Theme.Canvas;
        Controls.Add(_page);
        Name = "ActionsView";
        Size = new Size(1100, 760);

        _page.ResumeLayout(false);
        _content.ResumeLayout(false);
        _filterCard.ResumeLayout(false);
        _filterRow.ResumeLayout(false);
        _filterRow.PerformLayout();
        _listCard.ResumeLayout(false);
        _detailCard.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel _page = null!;
    private TableLayoutPanel _content = null!;
    private Card _filterCard = null!;
    private FlowLayoutPanel _filterRow = null!;
    private Label _rulesLabel = null!;
    private StyledButton _refreshButton = null!;
    private StyledButton _dismissButton = null!;
    private StyledButton _editRulesButton = null!;
    private ToolTip _actionToolTip = null!;
    private Card _listCard = null!;
    private ListView _listQueue = null!;
    private ColumnHeader colReminder = null!;
    private ColumnHeader colWhen = null!;
    private Card _detailCard = null!;
    private Panel _detailHost = null!;
    private Label _statusLabel = null!;
    private FlowLayoutPanel _statusHost = null!;
    private LinkLabel _undoLink = null!;
}
