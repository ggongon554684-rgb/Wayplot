#nullable enable
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.Campaigns;

partial class CampaignsView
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
        _toolbarCard = new Card();
        _toolbar = new FlowLayoutPanel();
        _newButton = new StyledButton();
        _editButton = new StyledButton();
        _submitButton = new StyledButton();
        _audienceButton = new StyledButton();
        _approveButton = new StyledButton();
        _rejectButton = new StyledButton();
        _exportButton = new StyledButton();
        _markSentButton = new StyledButton();
        _cancelButton = new StyledButton();
        _deleteButton = new StyledButton();
        _archiveButton = new StyledButton();
        _refreshButton = new StyledButton();
        _filterLabel = new Label();
        _filterCombo = new ComboBox();
        _noteLabel = new Label();
        _noteBox = new TextBox();
        _listCard = new Card();
        _body = new TableLayoutPanel();
        _list = new ListView();
        _detailCard = new Card();
        _detailBody = new TableLayoutPanel();
        colName = new ColumnHeader();
        colParcel = new ColumnHeader();
        colChannel = new ColumnHeader();
        colStatus = new ColumnHeader();
        colRecipients = new ColumnHeader();
        colValid = new ColumnHeader();
        colNote = new ColumnHeader();
        _statusLabel = new Label();
        components = new System.ComponentModel.Container();
        _toolTip = new ToolTip(components);
        _page.SuspendLayout();
        _content.SuspendLayout();
        _toolbarCard.SuspendLayout();
        _toolbar.SuspendLayout();
        _listCard.SuspendLayout();
        _body.SuspendLayout();
        _detailCard.SuspendLayout();
        _detailBody.SuspendLayout();
        SuspendLayout();

        // _page
        _page.Dock = DockStyle.Fill;
        _page.BackColor = Theme.Canvas;
        _page.Padding = new Padding(Theme.SpaceLg);
        _page.Name = "_page";

        // _content
        _content.Dock = DockStyle.Fill;
        _content.ColumnCount = 1;
        _content.RowCount = 3;
        _content.BackColor = Theme.Canvas;
        _content.Margin = Padding.Empty;
        _content.Name = "_content";
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
        _content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));

        // _toolbarCard
        _toolbarCard.Dock = DockStyle.Fill;
        _toolbarCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
        _toolbarCard.Name = "_toolbarCard";
        _toolbarCard.Title = string.Empty;

        // _toolbar
        _toolbar.Dock = DockStyle.Fill;
        _toolbar.FlowDirection = FlowDirection.LeftToRight;
        _toolbar.WrapContents = true;
        _toolbar.AutoScroll = false;
        _toolbar.BackColor = Theme.Surface;
        _toolbar.Name = "_toolbar";
        _toolbar.Padding = new Padding(Theme.SpaceMd);

        foreach (var button in new[]
                 {
                     _newButton, _editButton, _submitButton, _audienceButton, _approveButton, _rejectButton,
                     _exportButton, _markSentButton, _cancelButton, _deleteButton, _archiveButton,
                     _refreshButton
                 })
        {
            button.AutoSize = true;
            button.Height = 32;
            button.Kind = ButtonKind.Secondary;
            button.Margin = new Padding(0, 0, Theme.SpaceSm, 0);
            _toolbar.Controls.Add(button);
        }

        _newButton.Text = "New campaign";
        _editButton.Text = "Edit";
        _submitButton.Text = "Submit";
        _audienceButton.Text = "Audience";
        _approveButton.Text = "Approve";
        _rejectButton.Text = "Reject";
        _exportButton.Text = "Export audience (CSV)";
        _markSentButton.Text = "Mark as sent";
        _cancelButton.Text = "Cancel campaign";
        _deleteButton.Text = "Delete";
        _deleteButton.Kind = ButtonKind.Danger;
        _archiveButton.Text = "Archive";
        _refreshButton.Text = "Refresh";

        _filterLabel.AutoSize = true;
        _filterLabel.Text = "Show";
        _filterLabel.ForeColor = Theme.TextMuted;
        _filterLabel.Margin = new Padding(Theme.SpaceMd, 9, Theme.SpaceSm, 0);
        _filterLabel.Name = "_filterLabel";
        _filterCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _filterCombo.Font = Theme.Body;
        _filterCombo.Width = 150;
        _filterCombo.Margin = new Padding(0, 4, Theme.SpaceSm, 0);
        _filterCombo.Name = "_filterCombo";

        // _noteLabel and _noteBox
        _noteLabel.AutoSize = true;
        _noteLabel.Text = "Review note";
        _noteLabel.ForeColor = Theme.TextMuted;
        _noteLabel.Margin = new Padding(Theme.SpaceMd, 9, Theme.SpaceSm, 0);
        _noteBox.Width = 220;
        _noteBox.PlaceholderText = "Why a rejection was sent back";
        _noteBox.Margin = new Padding(0, 5, 0, 0);
        _toolbar.Controls.Add(_noteLabel);
        _toolbar.Controls.Add(_noteBox);
        _toolbar.Controls.Add(_filterLabel);
        _toolbar.Controls.Add(_filterCombo);

        // Card hosts its children in Content; adding to the card itself puts them behind that panel.
        _toolbarCard.Content.Controls.Add(_toolbar);

        // _listCard
        _listCard.Dock = DockStyle.Fill;
        _listCard.Margin = Padding.Empty;
        _listCard.Name = "_listCard";
        _listCard.Title = "Campaigns";

        // _list
        _list.Dock = DockStyle.Fill;
        _list.View = View.Details;
        _list.FullRowSelect = true;
        _list.MultiSelect = false;
        _list.HideSelection = false;
        _list.BorderStyle = BorderStyle.None;
        _list.BackColor = Theme.Surface;
        _list.Columns.AddRange([colName, colParcel, colChannel, colStatus, colRecipients, colValid, colNote]);
        colName.Text = "Campaign";
        colName.Width = 220;
        colParcel.Text = "Parcel";
        colParcel.Width = 120;
        colChannel.Text = "Channel";
        colChannel.Width = 80;
        colStatus.Text = "Status";
        colStatus.Width = 150;
        colRecipients.Text = "Recipients";
        colRecipients.TextAlign = HorizontalAlignment.Right;
        colRecipients.Width = 90;
        colValid.Text = "Valid until";
        colValid.Width = 110;
        colNote.Text = "Review note";
        colNote.Width = 240;

        // _body — the campaign table and its detail pane share the card, table first.
        _body.ColumnCount = 2;
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340F));
        _body.Dock = DockStyle.Fill;
        _body.Margin = Padding.Empty;
        _body.Name = "_body";
        _body.RowCount = 1;
        _body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _body.Controls.Add(_list, 0, 0);
        _body.Controls.Add(_detailCard, 1, 0);

        // _detailCard — the selected campaign, filled in code like the contact detail pane.
        _detailCard.Dock = DockStyle.Fill;
        _detailCard.Margin = new Padding(Theme.SpaceMd, 0, 0, 0);
        _detailCard.Name = "_detailCard";
        _detailCard.Title = "Campaign details";
        _detailCard.Content.AutoScroll = true;
        _detailCard.Content.BackColor = Theme.Canvas;
        _detailCard.Content.Controls.Add(_detailBody);

        // _detailBody
        _detailBody.AutoSize = true;
        _detailBody.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _detailBody.BackColor = Theme.Canvas;
        _detailBody.ColumnCount = 1;
        _detailBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _detailBody.Dock = DockStyle.Top;
        _detailBody.Margin = Padding.Empty;
        _detailBody.Name = "_detailBody";
        _detailBody.Padding = new Padding(0, 0, 0, Theme.SpaceLg);

        _listCard.Content.Controls.Add(_body);

        // _statusLabel
        _statusLabel.AutoSize = true;
        _statusLabel.ForeColor = Theme.TextMuted;
        _statusLabel.Name = "_statusLabel";

        _content.Controls.Add(_toolbarCard, 0, 0);
        _content.Controls.Add(_listCard, 0, 1);
        _content.Controls.Add(_statusLabel, 0, 2);

        _page.Controls.Add(_content);
        Controls.Add(_page);

        _page.ResumeLayout(false);
        _content.ResumeLayout(false);
        _content.PerformLayout();
        _toolbarCard.ResumeLayout(false);
        _toolbar.ResumeLayout(false);
        _toolbar.PerformLayout();
        _listCard.ResumeLayout(false);
        _body.ResumeLayout(false);
        _detailCard.ResumeLayout(false);
        _detailBody.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel _page = null!;
    private TableLayoutPanel _content = null!;
    private Card _toolbarCard = null!;
    private FlowLayoutPanel _toolbar = null!;
    private StyledButton _newButton = null!;
    private StyledButton _editButton = null!;
    private StyledButton _submitButton = null!;
    private StyledButton _audienceButton = null!;
    private StyledButton _approveButton = null!;
    private StyledButton _rejectButton = null!;
    private StyledButton _exportButton = null!;
    private StyledButton _markSentButton = null!;
    private StyledButton _cancelButton = null!;
    private StyledButton _deleteButton = null!;
    private StyledButton _archiveButton = null!;
    private StyledButton _refreshButton = null!;
    private Label _filterLabel = null!;
    private ComboBox _filterCombo = null!;
    private Label _noteLabel = null!;
    private TextBox _noteBox = null!;
    private Card _listCard = null!;
    private TableLayoutPanel _body = null!;
    private ListView _list = null!;
    private Card _detailCard = null!;
    private TableLayoutPanel _detailBody = null!;
    private ColumnHeader colName = null!;
    private ColumnHeader colParcel = null!;
    private ColumnHeader colChannel = null!;
    private ColumnHeader colStatus = null!;
    private ColumnHeader colRecipients = null!;
    private ColumnHeader colValid = null!;
    private ColumnHeader colNote = null!;
    private Label _statusLabel = null!;
    private ToolTip _toolTip = null!;
}
