#nullable disable
using WayPlot.UI;

namespace WayPlot.Views
{
    partial class PipelineSummaryView
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            root = new TableLayoutPanel();
            filterCard = new Card();
            filterBody = new FlowLayoutPanel();
            pnlFilters = new FlowLayoutPanel();
            lblSearch = new Label();
            txtSearch = new TextBox();
            lblParcel = new Label();
            cboParcel = new ComboBox();
            lblAgent = new Label();
            cboAgent = new ComboBox();
            chkClosed = new CheckBox();
            filterSpacer = new Panel();
            headerButtons = new FlowLayoutPanel();
            btnConfigureStages = new Button();
            btnRefresh = new Button();
            tileGrid = new TableLayoutPanel();
            listOverlay = new StateOverlay();
            stageHost = new TableLayoutPanel();
            stageHeader = new TableLayoutPanel();
            stageScroll = new Panel();
            lblSubtitle = new Label();
            root.SuspendLayout();
            filterCard.SuspendLayout();
            filterBody.SuspendLayout();
            pnlFilters.SuspendLayout();
            headerButtons.SuspendLayout();
            tileGrid.SuspendLayout();
            listOverlay.SuspendLayout();
            stageHost.SuspendLayout();
            stageHeader.SuspendLayout();
            stageScroll.SuspendLayout();
            SuspendLayout();
            //
            // root
            //
            root.BackColor = Theme.Canvas;
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(filterCard, 0, 0);
            root.Controls.Add(tileGrid, 0, 1);
            root.Controls.Add(listOverlay, 0, 2);
            root.Dock = DockStyle.Fill;
            root.Margin = Padding.Empty;
            root.Padding = new Padding(Theme.SpaceLg);
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            //
            // filterCard
            //
            filterCard.AutoSize = true;
            filterCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            filterCard.BackColor = Theme.Surface;
            filterCard.Content.Dock = DockStyle.Top;
            filterCard.Dock = DockStyle.Fill;
            filterCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            filterCard.Title = string.Empty;
            //
            // filterBody: one wrapping row (search/filters, flexible space, actions)
            //
            filterBody.AutoSize = true;
            filterBody.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            filterBody.BackColor = Theme.Surface;
            filterBody.Controls.Add(pnlFilters);
            filterBody.Controls.Add(filterSpacer);
            filterBody.Controls.Add(headerButtons);
            filterBody.Dock = DockStyle.Top;
            filterBody.FlowDirection = FlowDirection.LeftToRight;
            filterBody.Margin = Padding.Empty;
            filterBody.WrapContents = true;
            filterCard.Content.Controls.Add(filterBody);
            //
            // pnlFilters
            //
            pnlFilters.AutoSize = true;
            pnlFilters.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlFilters.BackColor = Theme.Surface;
            pnlFilters.Controls.Add(lblSearch);
            pnlFilters.Controls.Add(txtSearch);
            pnlFilters.Controls.Add(lblParcel);
            pnlFilters.Controls.Add(cboParcel);
            pnlFilters.Controls.Add(lblAgent);
            pnlFilters.Controls.Add(cboAgent);
            pnlFilters.Controls.Add(chkClosed);
            pnlFilters.FlowDirection = FlowDirection.LeftToRight;
            pnlFilters.Margin = Padding.Empty;
            pnlFilters.WrapContents = true;
            //
            // lblSearch
            //
            lblSearch.AutoSize = true;
            lblSearch.Margin = new Padding(0, Theme.SpaceXs, Theme.SpaceXs, 0);
            lblSearch.Text = "Search";
            lblSearch.UseMnemonic = false;
            //
            // txtSearch
            //
            txtSearch.Margin = new Padding(0, 0, Theme.SpaceMd, 0);
            txtSearch.AccessibleName = "Search leads by name, phone or parcel";
            //
            // lblParcel
            //
            lblParcel.AutoSize = true;
            lblParcel.Margin = new Padding(0, Theme.SpaceXs, Theme.SpaceXs, 0);
            lblParcel.Text = "Parcel";
            lblParcel.UseMnemonic = false;
            //
            // cboParcel
            //
            cboParcel.DropDownStyle = ComboBoxStyle.DropDownList;
            cboParcel.Margin = new Padding(0, 0, Theme.SpaceMd, 0);
            cboParcel.AccessibleName = "Filter by parcel";
            //
            // lblAgent
            //
            lblAgent.AutoSize = true;
            lblAgent.Margin = new Padding(0, Theme.SpaceXs, Theme.SpaceXs, 0);
            lblAgent.Text = "Agent";
            lblAgent.UseMnemonic = false;
            //
            // cboAgent
            //
            cboAgent.DropDownStyle = ComboBoxStyle.DropDownList;
            cboAgent.Margin = new Padding(0, 0, Theme.SpaceMd, 0);
            cboAgent.AccessibleName = "Filter by agent";
            //
            // chkClosed
            //
            chkClosed.AutoSize = true;
            chkClosed.Checked = true;
            chkClosed.CheckState = CheckState.Checked;
            chkClosed.Margin = new Padding(0, Theme.SpaceXs, 0, 0);
            chkClosed.Text = "Include closed and lost";
            chkClosed.UseMnemonic = false;
            chkClosed.AccessibleName = "Include closed and lost leads";
            //
            // filterSpacer: stretches to push the actions to the right; zero width allows wrap
            //
            filterSpacer.BackColor = Theme.Surface;
            filterSpacer.Height = 1;
            filterSpacer.Margin = Padding.Empty;
            filterSpacer.Width = 0;
            //
            // headerButtons: Configure stages first, Refresh last, left to right
            //
            headerButtons.AutoSize = true;
            headerButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerButtons.BackColor = Theme.Surface;
            headerButtons.Controls.Add(btnConfigureStages);
            headerButtons.Controls.Add(btnRefresh);
            headerButtons.FlowDirection = FlowDirection.LeftToRight;
            headerButtons.Margin = Padding.Empty;
            headerButtons.WrapContents = false;
            //
            // btnConfigureStages
            //
            btnConfigureStages.AutoSize = true;
            btnConfigureStages.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
            btnConfigureStages.Text = "Configure stages";
            btnConfigureStages.UseVisualStyleBackColor = false;
            btnConfigureStages.AccessibleName = "Configure pipeline stages";
            //
            // btnRefresh
            //
            btnRefresh.AutoSize = true;
            btnRefresh.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
            btnRefresh.Text = "Refresh";
            btnRefresh.UseVisualStyleBackColor = false;
            btnRefresh.AccessibleName = "Refresh pipeline summary";
            //
            // tileGrid: four equal-percent columns in one row (2x2 set up in code when narrow)
            //
            tileGrid.AutoSize = true;
            tileGrid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tileGrid.BackColor = Theme.Canvas;
            tileGrid.ColumnCount = 4;
            tileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tileGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tileGrid.Dock = DockStyle.Top;
            tileGrid.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            tileGrid.RowCount = 1;
            tileGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // listOverlay
            //
            listOverlay.BackColor = Theme.Canvas;
            listOverlay.Dock = DockStyle.Fill;
            listOverlay.Margin = Padding.Empty;
            //
            // stageHost: overlay content; caption header then the single stage scroller
            //
            stageHost.BackColor = Theme.Canvas;
            stageHost.ColumnCount = 1;
            stageHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            stageHost.Controls.Add(stageHeader, 0, 0);
            stageHost.Controls.Add(stageScroll, 0, 1);
            stageHost.Dock = DockStyle.Fill;
            stageHost.Margin = Padding.Empty;
            stageHost.RowCount = 2;
            stageHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stageHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            //
            // stageHeader
            //
            stageHeader.AutoSize = true;
            stageHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            stageHeader.BackColor = Theme.Canvas;
            stageHeader.ColumnCount = 1;
            stageHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            stageHeader.Controls.Add(lblSubtitle, 0, 0);
            stageHeader.Dock = DockStyle.Fill;
            stageHeader.Margin = Padding.Empty;
            stageHeader.Padding = new Padding(0, 0, 0, Theme.SpaceSm);
            stageHeader.RowCount = 1;
            stageHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // stageScroll
            //
            stageScroll.AutoScroll = true;
            stageScroll.BackColor = Theme.Canvas;
            stageScroll.Dock = DockStyle.Fill;
            stageScroll.Margin = Padding.Empty;
            //
            // lblSubtitle: muted caption in the stage area, not inside the filter card
            //
            lblSubtitle.AutoSize = true;
            lblSubtitle.BackColor = Theme.Canvas;
            lblSubtitle.Dock = DockStyle.Fill;
            lblSubtitle.Font = Theme.Small;
            lblSubtitle.ForeColor = Theme.TextMuted;
            lblSubtitle.Margin = Padding.Empty;
            lblSubtitle.Text = "Where every lead stands. Select a lead and press Enter to open its contact.";
            lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            lblSubtitle.UseMnemonic = false;
            //
            // PipelineSummaryView
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.Canvas;
            Controls.Add(root);
            root.ResumeLayout(false);
            filterCard.ResumeLayout(false);
            filterBody.ResumeLayout(false);
            pnlFilters.ResumeLayout(false);
            headerButtons.ResumeLayout(false);
            tileGrid.ResumeLayout(false);
            listOverlay.ResumeLayout(false);
            stageHost.ResumeLayout(false);
            stageHeader.ResumeLayout(false);
            stageScroll.ResumeLayout(false);
            ResumeLayout(false);
        }

        private TableLayoutPanel root;
        private Card filterCard;
        private FlowLayoutPanel filterBody;
        private FlowLayoutPanel pnlFilters;
        private Label lblSearch;
        private TextBox txtSearch;
        private Label lblParcel;
        private ComboBox cboParcel;
        private Label lblAgent;
        private ComboBox cboAgent;
        private CheckBox chkClosed;
        private Panel filterSpacer;
        private FlowLayoutPanel headerButtons;
        private Button btnConfigureStages;
        private Button btnRefresh;
        private TableLayoutPanel tileGrid;
        private StateOverlay listOverlay;
        private TableLayoutPanel stageHost;
        private TableLayoutPanel stageHeader;
        private Panel stageScroll;
        private Label lblSubtitle;
    }
}
