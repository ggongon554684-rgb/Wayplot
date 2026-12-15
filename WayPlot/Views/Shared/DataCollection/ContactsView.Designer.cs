#nullable disable
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;
namespace WayPlot.Views.Shared.DataCollection
{
    partial class ContactsView
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            root = new TableLayoutPanel();
            detailSplitter = new Panel();
            screen = new ListScreenLayout();
            btnKindAll = new StyledButton();
            btnKindCustomers = new StyledButton();
            btnKindClients = new StyledButton();
            btnKindLandowners = new StyledButton();
            cboAgent = new ComboBox();
            btnNew = new StyledButton();
            btnImport = new StyledButton();
            detailPanel = new Card();
            detailLayout = new TableLayoutPanel();
            detailTop = new TableLayoutPanel();
            avatarBadge = new AvatarBadge();
            lblDetailName = new Label();
            clientTagPill = new StatusPill();
            btnCloseDetail = new StyledButton();
            detailScroll = new Panel();
            detailContent = new TableLayoutPanel();
            detailBody = new TableLayoutPanel();
            detailActions = new TableLayoutPanel();
            contactActions = new TableLayoutPanel();
            actionGroups = new TableLayoutPanel();
            statusTimer = new System.Windows.Forms.Timer(components);
            actionToolTip = new ToolTip(components);
            root.SuspendLayout();
            detailPanel.SuspendLayout();
            detailPanel.Content.SuspendLayout();
            detailLayout.SuspendLayout();
            detailTop.SuspendLayout();
            detailScroll.SuspendLayout();
            detailContent.SuspendLayout();
            detailActions.SuspendLayout();
            contactActions.SuspendLayout();
            actionGroups.SuspendLayout();
            SuspendLayout();
            //
            // root — list, explicit 6 px Canvas splitter, detail pane.
            //
            root.ColumnCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0F));
            root.Controls.Add(screen, 0, 0);
            root.Controls.Add(detailSplitter, 1, 0);
            root.Controls.Add(detailPanel, 2, 0);
            root.Dock = DockStyle.Fill;
            root.Margin = new Padding(0);
            root.Name = "root";
            root.BackColor = Theme.Canvas;
            root.RowCount = 1;
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            //
            // detailSplitter
            //
            detailSplitter.BackColor = Theme.Canvas;
            detailSplitter.Dock = DockStyle.Fill;
            detailSplitter.Margin = new Padding(0);
            detailSplitter.Name = "detailSplitter";
            detailSplitter.Visible = false;
            //
            // screen
            //
            screen.Dock = DockStyle.Fill;
            screen.Margin = new Padding(0);
            screen.Name = "screen";
            screen.Subtitle = "Loading people...";
            //
            // filters
            //
            btnKindAll.Name = "btnKindAll";
            btnKindAll.Text = "All";
            btnKindCustomers.Name = "btnKindCustomers";
            btnKindCustomers.Text = "Customers";
            btnKindClients.Name = "btnKindClients";
            btnKindClients.Text = "Clients";
            btnKindLandowners.Name = "btnKindLandowners";
            btnKindLandowners.Text = "Landowners";
            foreach (var kindButton in new[] { btnKindAll, btnKindCustomers, btnKindClients, btnKindLandowners })
            {
                kindButton.Primary = false;
                kindButton.Margin = new Padding(0, 0, 4, 0);
                screen.FiltersPanel.Controls.Add(kindButton);
            }
            cboAgent.DropDownStyle = ComboBoxStyle.DropDownList;
            cboAgent.Name = "cboAgent";
            cboAgent.MinimumSize = new Size(LogicalToDeviceUnits(120), 0);
            cboAgent.Margin = new Padding(4, 0, 0, 0);
            screen.FiltersPanel.Controls.Add(cboAgent);
            //
            // actions
            //
            btnNew.Primary = true;
            btnNew.Name = "btnNew";
            btnNew.Text = "New contact";
            btnImport.Primary = false;
            btnImport.Name = "btnImport";
            btnImport.Text = "Import CSV";
            screen.ActionsPanel.Controls.Add(btnNew);
            screen.ActionsPanel.Controls.Add(btnImport);
            //
            // detailPanel
            //
            detailPanel.Dock = DockStyle.Fill;
            detailPanel.Margin = new Padding(0);
            detailPanel.Name = "detailPanel";
            detailPanel.Visible = false;
            detailPanel.Content.Controls.Add(detailLayout);
            //
            // detailLayout
            //
            detailLayout.ColumnCount = 1;
            detailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailLayout.Controls.Add(detailTop, 0, 0);
            detailLayout.Controls.Add(detailScroll, 0, 1);
            detailLayout.Dock = DockStyle.Fill;
            detailLayout.Margin = new Padding(0);
            detailLayout.Name = "detailLayout";
            detailLayout.RowCount = 2;
            detailLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            //
            // detailTop
            //
            detailTop.AutoSize = true;
            detailTop.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            detailTop.BackColor = Theme.Surface;
            detailTop.ColumnCount = 4;
            detailTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            detailTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            detailTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            detailTop.Controls.Add(avatarBadge, 0, 0);
            detailTop.Controls.Add(lblDetailName, 1, 0);
            detailTop.Controls.Add(clientTagPill, 2, 0);
            detailTop.Controls.Add(btnCloseDetail, 3, 0);
            detailTop.Dock = DockStyle.Fill;
            detailTop.Margin = new Padding(0);
            detailTop.Name = "detailTop";
            detailTop.RowCount = 1;
            detailTop.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // avatarBadge
            //
            avatarBadge.BadgeSize = AvatarSize.Medium;
            avatarBadge.Name = "avatarBadge";
            avatarBadge.PersonName = string.Empty;
            //
            // lblDetailName
            //
            lblDetailName.AutoSize = true;
            lblDetailName.Dock = DockStyle.Fill;
            lblDetailName.Name = "lblDetailName";
            lblDetailName.Font = Theme.Heading;
            lblDetailName.ForeColor = Theme.TextPrimary;
            lblDetailName.Margin = new Padding(LogicalToDeviceUnits(Theme.SpaceSm), 0, 0, 0);
            lblDetailName.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            lblDetailName.UseMnemonic = false;
            //
            // clientTagPill
            //
            clientTagPill.Name = "clientTagPill";
            clientTagPill.Visible = false;
            //
            // btnCloseDetail
            //
            btnCloseDetail.Primary = false;
            btnCloseDetail.Name = "btnCloseDetail";
            btnCloseDetail.Text = "Close";
            //
            // detailScroll
            //
            detailScroll.AutoScroll = true;
            detailScroll.BackColor = Theme.Canvas;
            detailScroll.Controls.Add(detailContent);
            detailScroll.Dock = DockStyle.Fill;
            detailScroll.Margin = new Padding(0);
            detailScroll.Name = "detailScroll";
            detailScroll.Padding = new Padding(0, 4, 0, 0);
            //
            // detailContent
            //
            detailContent.AutoSize = true;
            detailContent.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            detailContent.ColumnCount = 1;
            detailContent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailContent.BackColor = Theme.Canvas;
            detailContent.Controls.Add(detailBody, 0, 0);
            detailContent.Controls.Add(detailActions, 0, 1);
            detailContent.Dock = DockStyle.Top;
            detailContent.Margin = new Padding(0);
            detailContent.Name = "detailContent";
            detailContent.RowCount = 2;
            detailContent.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailContent.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // detailBody
            //
            detailBody.AutoSize = true;
            detailBody.BackColor = Theme.Canvas;
            detailBody.ColumnCount = 1;
            detailBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailBody.Dock = DockStyle.Top;
            detailBody.Margin = new Padding(0);
            detailBody.Name = "detailBody";
            detailBody.Padding = new Padding(0, 0, 0, Theme.SpaceLg);
            //
            // detailActions — one contact-level grid plus dynamically grouped detail actions.
            //
            detailActions.AutoSize = true;
            detailActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            detailActions.BackColor = Theme.Canvas;
            detailActions.ColumnCount = 1;
            detailActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailActions.Controls.Add(contactActions, 0, 0);
            detailActions.Controls.Add(actionGroups, 0, 1);
            detailActions.Dock = DockStyle.Top;
            detailActions.Name = "detailActions";
            detailActions.Margin = new Padding(0);
            detailActions.Padding = new Padding(Theme.SpaceSm, 0, Theme.SpaceSm, Theme.SpaceSm);
            detailActions.RowCount = 2;
            detailActions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailActions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // contactActions — equal-width 2-column wrapping row; Primary is added last.
            //
            contactActions.AutoSize = true;
            contactActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            contactActions.BackColor = Theme.Canvas;
            contactActions.ColumnCount = 2;
            contactActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            contactActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            contactActions.Dock = DockStyle.Top;
            contactActions.Margin = Padding.Empty;
            contactActions.Name = "contactActions";
            contactActions.RowCount = 0;
            //
            // actionGroups — one small-caption group per lead, deal or parcel.
            //
            actionGroups.AutoSize = true;
            actionGroups.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            actionGroups.BackColor = Theme.Canvas;
            actionGroups.ColumnCount = 1;
            actionGroups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            actionGroups.Dock = DockStyle.Top;
            actionGroups.Margin = Padding.Empty;
            actionGroups.Name = "actionGroups";
            actionGroups.RowCount = 0;
            //
            // statusTimer
            //
            statusTimer.Interval = 4000;
            //
            // ContactsView
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Controls.Add(root);
            Name = "ContactsView";
            root.ResumeLayout(false);
            root.PerformLayout();
            detailPanel.Content.ResumeLayout(false);
            detailPanel.ResumeLayout(false);
            detailLayout.ResumeLayout(false);
            detailTop.ResumeLayout(false);
            detailTop.PerformLayout();
            detailScroll.ResumeLayout(false);
            detailContent.ResumeLayout(false);
            detailActions.ResumeLayout(false);
            contactActions.ResumeLayout(false);
            actionGroups.ResumeLayout(false);
            ResumeLayout(false);
        }

        private TableLayoutPanel root;
        private Panel detailSplitter;
        private ListScreenLayout screen;
        private StyledButton btnKindAll;
        private StyledButton btnKindCustomers;
        private StyledButton btnKindClients;
        private StyledButton btnKindLandowners;
        private ComboBox cboAgent;
        private StyledButton btnNew;
        private StyledButton btnImport;
        private Card detailPanel;
        private TableLayoutPanel detailLayout;
        private TableLayoutPanel detailTop;
        private AvatarBadge avatarBadge;
        private Label lblDetailName;
        private StatusPill clientTagPill;
        private StyledButton btnCloseDetail;
        private Panel detailScroll;
        private TableLayoutPanel detailContent;
        private TableLayoutPanel detailBody;
        private TableLayoutPanel detailActions;
        private TableLayoutPanel contactActions;
        private TableLayoutPanel actionGroups;
        private System.Windows.Forms.Timer statusTimer;
        private ToolTip actionToolTip;
    }
}
