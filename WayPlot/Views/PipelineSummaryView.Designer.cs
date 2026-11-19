#nullable disable
namespace WayPlot.Views
{
    partial class PipelineSummaryView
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
            pnlHeader = new TableLayoutPanel();
            lblTitle = new Label();
            lblSubtitle = new Label();
            headerButtons = new FlowLayoutPanel();
            btnRefresh = new Button();
            btnConfigureStages = new Button();
            pnlFilters = new FlowLayoutPanel();
            lblSearch = new Label();
            txtSearch = new TextBox();
            lblParcel = new Label();
            cboParcel = new ComboBox();
            lblAgent = new Label();
            cboAgent = new ComboBox();
            chkClosed = new CheckBox();
            pnlSummary = new TableLayoutPanel();
            lblStageHeading = new Label();
            flowStages = new FlowLayoutPanel();
            listLeads = new ListView();
            colStage = new ColumnHeader();
            colContact = new ColumnHeader();
            colParcel = new ColumnHeader();
            colAgent = new ColumnHeader();
            colDays = new ColumnHeader();
            colActivity = new ColumnHeader();
            colRequest = new ColumnHeader();
            colDeal = new ColumnHeader();
            lblStatus = new Label();
            root.SuspendLayout();
            pnlHeader.SuspendLayout();
            pnlFilters.SuspendLayout();
            pnlSummary.SuspendLayout();
            SuspendLayout();
            //
            // root
            //
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(pnlHeader, 0, 0);
            root.Controls.Add(pnlFilters, 0, 1);
            root.Controls.Add(pnlSummary, 0, 2);
            root.Controls.Add(lblStatus, 0, 3);
            root.Controls.Add(listLeads, 0, 4);
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(18);
            root.RowCount = 5;
            // Every band sizes to its own content; only the list claims the leftover height.
            root.RowStyles.Add(new RowStyle());
            root.RowStyles.Add(new RowStyle());
            // The stage chips wrap; this band keeps a fixed height and scrolls when there are many,
            // so extra stages can never push the chips over the status line or the lead list.
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120F));
            root.RowStyles.Add(new RowStyle());
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            //
            // pnlHeader
            //
            pnlHeader.ColumnCount = 2;
            pnlHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pnlHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pnlHeader.Controls.Add(lblTitle, 0, 0);
            pnlHeader.Controls.Add(lblSubtitle, 0, 1);
            pnlHeader.Controls.Add(headerButtons, 1, 0);
            pnlHeader.SetRowSpan(headerButtons, 2);
            pnlHeader.Dock = DockStyle.Fill;
            pnlHeader.Margin = new Padding(0, 0, 0, 8);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.RowCount = 2;
            pnlHeader.RowStyles.Add(new RowStyle());
            pnlHeader.RowStyles.Add(new RowStyle());
            //
            // lblTitle
            //
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0);
            lblTitle.Name = "lblTitle";
            lblTitle.Text = "Pipeline summary";
            lblTitle.UseMnemonic = false;
            //
            // lblSubtitle
            //
            lblSubtitle.AutoSize = true;
            lblSubtitle.Margin = new Padding(0, 2, 0, 0);
            lblSubtitle.Name = "lblSubtitle";
            lblSubtitle.Text = "Where every lead stands. Select a lead and press Enter to open its contact.";
            lblSubtitle.UseMnemonic = false;
            //
            // headerButtons
            //
            headerButtons.AutoSize = true;
            headerButtons.Controls.Add(btnRefresh);
            headerButtons.Controls.Add(btnConfigureStages);
            headerButtons.Dock = DockStyle.Fill;
            headerButtons.FlowDirection = FlowDirection.RightToLeft;
            headerButtons.Margin = new Padding(0);
            headerButtons.Name = "headerButtons";
            headerButtons.WrapContents = false;
            //
            // btnRefresh
            //
            btnRefresh.AutoSize = true;
            btnRefresh.Margin = new Padding(8, 0, 0, 0);
            btnRefresh.Name = "btnRefresh";
            btnRefresh.TabIndex = 5;
            btnRefresh.Text = "Refresh";
            btnRefresh.UseVisualStyleBackColor = false;
            btnRefresh.AccessibleName = "Refresh pipeline summary";
            //
            // btnConfigureStages
            //
            btnConfigureStages.AutoSize = true;
            btnConfigureStages.Margin = new Padding(8, 0, 0, 0);
            btnConfigureStages.Name = "btnConfigureStages";
            btnConfigureStages.TabIndex = 6;
            btnConfigureStages.Text = "Configure stages";
            btnConfigureStages.UseVisualStyleBackColor = false;
            btnConfigureStages.AccessibleName = "Configure pipeline stages";
            //
            // pnlFilters
            //
            pnlFilters.AutoSize = true;
            pnlFilters.Controls.Add(lblSearch);
            pnlFilters.Controls.Add(txtSearch);
            pnlFilters.Controls.Add(lblParcel);
            pnlFilters.Controls.Add(cboParcel);
            pnlFilters.Controls.Add(lblAgent);
            pnlFilters.Controls.Add(cboAgent);
            pnlFilters.Controls.Add(chkClosed);
            pnlFilters.Dock = DockStyle.Fill;
            pnlFilters.FlowDirection = FlowDirection.LeftToRight;
            pnlFilters.Margin = new Padding(0, 0, 0, 8);
            pnlFilters.Name = "pnlFilters";
            pnlFilters.WrapContents = true;
            //
            // lblSearch
            //
            lblSearch.AutoSize = true;
            lblSearch.Margin = new Padding(0, 5, 6, 0);
            lblSearch.Name = "lblSearch";
            lblSearch.Text = "Search";
            lblSearch.UseMnemonic = false;
            //
            // txtSearch
            //
            txtSearch.Margin = new Padding(0, 0, 12, 0);
            txtSearch.Name = "txtSearch";
            txtSearch.Size = new Size(200, 25);
            txtSearch.TabIndex = 1;
            txtSearch.AccessibleName = "Search leads by name, phone or parcel";
            //
            // lblParcel
            //
            lblParcel.AutoSize = true;
            lblParcel.Margin = new Padding(0, 5, 6, 0);
            lblParcel.Name = "lblParcel";
            lblParcel.Text = "Parcel";
            lblParcel.UseMnemonic = false;
            //
            // cboParcel
            //
            cboParcel.DropDownStyle = ComboBoxStyle.DropDownList;
            cboParcel.Margin = new Padding(0, 0, 12, 0);
            cboParcel.Name = "cboParcel";
            cboParcel.Size = new Size(180, 25);
            cboParcel.TabIndex = 2;
            cboParcel.AccessibleName = "Filter by parcel";
            //
            // lblAgent
            //
            lblAgent.AutoSize = true;
            lblAgent.Margin = new Padding(0, 5, 6, 0);
            lblAgent.Name = "lblAgent";
            lblAgent.Text = "Agent";
            lblAgent.UseMnemonic = false;
            //
            // cboAgent
            //
            cboAgent.DropDownStyle = ComboBoxStyle.DropDownList;
            cboAgent.Margin = new Padding(0, 0, 12, 0);
            cboAgent.Name = "cboAgent";
            cboAgent.Size = new Size(160, 25);
            cboAgent.TabIndex = 3;
            cboAgent.AccessibleName = "Filter by agent";
            //
            // chkClosed
            //
            chkClosed.AutoSize = true;
            chkClosed.Checked = true;
            chkClosed.CheckState = CheckState.Checked;
            chkClosed.Margin = new Padding(0, 2, 0, 0);
            chkClosed.Name = "chkClosed";
            chkClosed.Text = "Include closed and lost";
            chkClosed.UseMnemonic = false;
            chkClosed.TabIndex = 4;
            chkClosed.AccessibleName = "Include closed and lost leads";
            //
            // pnlSummary
            //
            pnlSummary.ColumnCount = 1;
            pnlSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pnlSummary.Controls.Add(lblStageHeading, 0, 0);
            pnlSummary.Controls.Add(flowStages, 0, 1);
            pnlSummary.Dock = DockStyle.Fill;
            pnlSummary.Margin = new Padding(0, 0, 0, 8);
            pnlSummary.Name = "pnlSummary";
            pnlSummary.RowCount = 2;
            pnlSummary.RowStyles.Add(new RowStyle());
            pnlSummary.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // lblStageHeading
            //
            lblStageHeading.AutoSize = true;
            lblStageHeading.Margin = new Padding(0, 0, 0, 4);
            lblStageHeading.Name = "lblStageHeading";
            lblStageHeading.Text = "Leads by stage";
            lblStageHeading.UseMnemonic = false;
            //
            // flowStages
            //
            flowStages.AutoScroll = true;
            flowStages.Dock = DockStyle.Fill;
            flowStages.FlowDirection = FlowDirection.LeftToRight;
            flowStages.Margin = new Padding(0);
            flowStages.Name = "flowStages";
            flowStages.Padding = new Padding(0, 0, 0, 4);
            flowStages.WrapContents = true;
            //
            // listLeads
            //
            listLeads.AllowColumnReorder = false;
            listLeads.BorderStyle = BorderStyle.None;
            listLeads.Columns.AddRange(new ColumnHeader[]
            {
                colStage, colContact, colParcel, colAgent, colDays, colActivity, colRequest, colDeal
            });
            listLeads.Dock = DockStyle.Fill;
            listLeads.FullRowSelect = true;
            listLeads.HideSelection = false;
            listLeads.Margin = new Padding(0);
            listLeads.MultiSelect = false;
            listLeads.Name = "listLeads";
            listLeads.TabIndex = 7;
            listLeads.View = View.Details;
            listLeads.AccessibleName = "Leads grouped by pipeline stage";
            //
            // colStage
            //
            colStage.Text = "Stage";
            colStage.Width = 120;
            //
            // colContact
            //
            colContact.Text = "Contact";
            colContact.Width = 190;
            //
            // colParcel
            //
            colParcel.Text = "Parcel";
            colParcel.Width = 140;
            //
            // colAgent
            //
            colAgent.Text = "Agent";
            colAgent.Width = 150;
            //
            // colDays
            //
            colDays.Text = "Days in stage";
            colDays.Width = 95;
            //
            // colActivity
            //
            colActivity.Text = "Last activity";
            colActivity.Width = 140;
            //
            // colRequest
            //
            colRequest.Text = "Closed request";
            colRequest.Width = 110;
            //
            // colDeal
            //
            colDeal.Text = "Deal";
            colDeal.Width = 110;
            //
            // lblStatus
            //
            lblStatus.AutoSize = true;
            lblStatus.Margin = new Padding(0, 0, 0, 8);
            lblStatus.Name = "lblStatus";
            lblStatus.Text = "";
            lblStatus.UseMnemonic = false;
            //
            // PipelineSummaryView
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(245, 247, 251);
            Controls.Add(root);
            Name = "PipelineSummaryView";
            Size = new Size(1100, 700);
            root.ResumeLayout(false);
            root.PerformLayout();
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            pnlFilters.ResumeLayout(false);
            pnlSummary.ResumeLayout(false);
            pnlSummary.PerformLayout();
            ResumeLayout(false);
        }

        private TableLayoutPanel root;
        private TableLayoutPanel pnlHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private FlowLayoutPanel headerButtons;
        private Button btnRefresh;
        private Button btnConfigureStages;
        private FlowLayoutPanel pnlFilters;
        private Label lblSearch;
        private TextBox txtSearch;
        private Label lblParcel;
        private ComboBox cboParcel;
        private Label lblAgent;
        private ComboBox cboAgent;
        private CheckBox chkClosed;
        private TableLayoutPanel pnlSummary;
        private Label lblStageHeading;
        private FlowLayoutPanel flowStages;
        private ListView listLeads;
        private ColumnHeader colStage;
        private ColumnHeader colContact;
        private ColumnHeader colParcel;
        private ColumnHeader colAgent;
        private ColumnHeader colDays;
        private ColumnHeader colActivity;
        private ColumnHeader colRequest;
        private ColumnHeader colDeal;
        private Label lblStatus;
    }
}
