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
            filterBody = new TableLayoutPanel();
            lblSubtitle = new Label();
            headerButtons = new FlowLayoutPanel();
            btnConfigureStages = new Button();
            btnRefresh = new Button();
            pnlFilters = new FlowLayoutPanel();
            lblSearch = new Label();
            txtSearch = new TextBox();
            lblParcel = new Label();
            cboParcel = new ComboBox();
            lblAgent = new Label();
            cboAgent = new ComboBox();
            chkClosed = new CheckBox();
            tileGrid = new BentoGrid();
            listOverlay = new StateOverlay();
            root.SuspendLayout();
            filterCard.SuspendLayout();
            filterBody.SuspendLayout();
            headerButtons.SuspendLayout();
            pnlFilters.SuspendLayout();
            SuspendLayout();
            //
            // root
            //
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(filterCard, 0, 0);
            root.Controls.Add(tileGrid, 0, 1);
            root.Controls.Add(listOverlay, 0, 2);
            root.Dock = DockStyle.Fill;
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
            filterCard.Content.Dock = DockStyle.Top;
            filterCard.Dock = DockStyle.Fill;
            filterCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            filterCard.Title = "Filters";
            //
            // filterBody
            //
            filterBody.AutoSize = true;
            filterBody.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            filterBody.ColumnCount = 2;
            filterBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filterBody.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filterBody.Controls.Add(lblSubtitle, 0, 0);
            filterBody.Controls.Add(headerButtons, 0, 1);
            filterBody.Controls.Add(pnlFilters, 0, 2);
            filterBody.Dock = DockStyle.Top;
            filterBody.RowCount = 3;
            filterBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            filterBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            filterBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            filterCard.Content.Controls.Add(filterBody);
            //
            // lblSubtitle
            //
            lblSubtitle.AutoSize = true;
            lblSubtitle.Margin = new Padding(0, 0, Theme.SpaceSm, Theme.SpaceXs);
            lblSubtitle.Text = "Where every lead stands. Select a lead and press Enter to open its contact.";
            lblSubtitle.UseMnemonic = false;
            //
            // headerButtons
            //
            filterBody.SetColumnSpan(headerButtons, 2);
            headerButtons.AutoSize = true;
            headerButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerButtons.Controls.Add(btnConfigureStages);
            headerButtons.Controls.Add(btnRefresh);
            headerButtons.Dock = DockStyle.Top;
            headerButtons.FlowDirection = FlowDirection.RightToLeft;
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
            // pnlFilters
            //
            filterBody.SetColumnSpan(pnlFilters, 2);
            pnlFilters.AutoSize = true;
            pnlFilters.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlFilters.Controls.Add(lblSearch);
            pnlFilters.Controls.Add(txtSearch);
            pnlFilters.Controls.Add(lblParcel);
            pnlFilters.Controls.Add(cboParcel);
            pnlFilters.Controls.Add(lblAgent);
            pnlFilters.Controls.Add(cboAgent);
            pnlFilters.Controls.Add(chkClosed);
            pnlFilters.Dock = DockStyle.Top;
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
            // tileGrid
            //
            tileGrid.Dock = DockStyle.Top;
            tileGrid.Margin = new Padding(0, 0, Theme.SpaceMd, 0);
            //
            // listOverlay
            //
            listOverlay.Dock = DockStyle.Fill;
            listOverlay.Margin = Padding.Empty;
            //
            // PipelineSummaryView
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Theme.SurfaceAlt;
            Controls.Add(root);
            root.ResumeLayout(false);
            filterCard.ResumeLayout(false);
            filterBody.ResumeLayout(false);
            headerButtons.ResumeLayout(false);
            pnlFilters.ResumeLayout(false);
            ResumeLayout(false);
        }

        private TableLayoutPanel root;
        private Card filterCard;
        private TableLayoutPanel filterBody;
        private Label lblSubtitle;
        private FlowLayoutPanel headerButtons;
        private Button btnConfigureStages;
        private Button btnRefresh;
        private FlowLayoutPanel pnlFilters;
        private Label lblSearch;
        private TextBox txtSearch;
        private Label lblParcel;
        private ComboBox cboParcel;
        private Label lblAgent;
        private ComboBox cboAgent;
        private CheckBox chkClosed;
        private BentoGrid tileGrid;
        private StateOverlay listOverlay;
    }
}
