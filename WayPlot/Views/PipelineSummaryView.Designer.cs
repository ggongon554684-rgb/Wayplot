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

        #region Component Designer generated code

        private void InitializeComponent()
        {
            pnlHeader = new Panel();
            lblTitle = new Label();
            lblSubtitle = new Label();
            pnlFilters = new Panel();
            lblSearch = new Label();
            txtSearch = new TextBox();
            lblParcel = new Label();
            cboParcel = new ComboBox();
            lblAgent = new Label();
            cboAgent = new ComboBox();
            chkClosed = new CheckBox();
            btnRefresh = new Button();
            btnConfigureStages = new Button();
            pnlSummary = new Panel();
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
            pnlHeader.SuspendLayout();
            pnlFilters.SuspendLayout();
            pnlSummary.SuspendLayout();
            SuspendLayout();
            //
            // pnlHeader
            //
            pnlHeader.BackColor = Color.White;
            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubtitle);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 66;
            pnlHeader.Name = "pnlHeader";
            //
            // lblTitle
            //
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblTitle.Location = new Point(18, 10);
            lblTitle.Name = "lblTitle";
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Pipeline summary";
            //
            // lblSubtitle
            //
            lblSubtitle.AutoSize = true;
            lblSubtitle.Font = new Font("Segoe UI", 9F);
            lblSubtitle.Location = new Point(19, 40);
            lblSubtitle.Name = "lblSubtitle";
            lblSubtitle.TabIndex = 1;
            lblSubtitle.Text = "Where every lead stands. Select a lead and press Enter to open its contact.";
            //
            // pnlFilters
            //
            pnlFilters.BackColor = Color.White;
            pnlFilters.Controls.Add(lblSearch);
            pnlFilters.Controls.Add(txtSearch);
            pnlFilters.Controls.Add(lblParcel);
            pnlFilters.Controls.Add(cboParcel);
            pnlFilters.Controls.Add(lblAgent);
            pnlFilters.Controls.Add(cboAgent);
            pnlFilters.Controls.Add(chkClosed);
            pnlFilters.Controls.Add(btnRefresh);
            pnlFilters.Controls.Add(btnConfigureStages);
            pnlFilters.Dock = DockStyle.Top;
            pnlFilters.Height = 54;
            pnlFilters.Name = "pnlFilters";
            //
            // lblSearch
            //
            lblSearch.AutoSize = true;
            lblSearch.Location = new Point(18, 18);
            lblSearch.Name = "lblSearch";
            lblSearch.Size = new Size(45, 17);
            lblSearch.TabIndex = 0;
            lblSearch.Text = "Search";
            //
            // txtSearch
            //
            txtSearch.Location = new Point(68, 14);
            txtSearch.Name = "txtSearch";
            txtSearch.Size = new Size(170, 25);
            txtSearch.TabIndex = 1;
            txtSearch.AccessibleName = "Search leads by name, phone or parcel";
            //
            // lblParcel
            //
            lblParcel.AutoSize = true;
            lblParcel.Location = new Point(252, 18);
            lblParcel.Name = "lblParcel";
            lblParcel.Size = new Size(45, 17);
            lblParcel.TabIndex = 2;
            lblParcel.Text = "Parcel";
            //
            // cboParcel
            //
            cboParcel.DropDownStyle = ComboBoxStyle.DropDownList;
            cboParcel.Location = new Point(302, 14);
            cboParcel.Name = "cboParcel";
            cboParcel.Size = new Size(180, 25);
            cboParcel.TabIndex = 3;
            cboParcel.AccessibleName = "Filter by parcel";
            //
            // lblAgent
            //
            lblAgent.AutoSize = true;
            lblAgent.Location = new Point(496, 18);
            lblAgent.Name = "lblAgent";
            lblAgent.Size = new Size(38, 17);
            lblAgent.TabIndex = 4;
            lblAgent.Text = "Agent";
            //
            // cboAgent
            //
            cboAgent.DropDownStyle = ComboBoxStyle.DropDownList;
            cboAgent.Location = new Point(540, 14);
            cboAgent.Name = "cboAgent";
            cboAgent.Size = new Size(160, 25);
            cboAgent.TabIndex = 5;
            cboAgent.AccessibleName = "Filter by agent";
            //
            // chkClosed
            //
            chkClosed.AutoSize = true;
            chkClosed.Checked = true;
            chkClosed.CheckState = CheckState.Checked;
            chkClosed.Location = new Point(712, 16);
            chkClosed.Name = "chkClosed";
            chkClosed.Size = new Size(150, 21);
            chkClosed.TabIndex = 6;
            chkClosed.Text = "Include closed and lost";
            chkClosed.AccessibleName = "Include closed and lost leads";
            //
            // btnRefresh
            //
            btnRefresh.Location = new Point(872, 13);
            btnRefresh.Name = "btnRefresh";
            btnRefresh.Size = new Size(90, 28);
            btnRefresh.TabIndex = 7;
            btnRefresh.Text = "Refresh";
            btnRefresh.AccessibleName = "Refresh pipeline summary";
            //
            // btnConfigureStages
            //
            btnConfigureStages.Location = new Point(970, 13);
            btnConfigureStages.Name = "btnConfigureStages";
            btnConfigureStages.Size = new Size(140, 28);
            btnConfigureStages.TabIndex = 8;
            btnConfigureStages.Text = "Configure stages";
            btnConfigureStages.AccessibleName = "Configure pipeline stages";
            //
            // pnlSummary
            //
            pnlSummary.BackColor = Color.White;
            pnlSummary.Controls.Add(lblStageHeading);
            pnlSummary.Controls.Add(flowStages);
            pnlSummary.Dock = DockStyle.Top;
            pnlSummary.Height = 56;
            pnlSummary.Name = "pnlSummary";
            //
            // lblStageHeading
            //
            lblStageHeading.AutoSize = true;
            lblStageHeading.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblStageHeading.Location = new Point(18, 8);
            lblStageHeading.Name = "lblStageHeading";
            lblStageHeading.TabIndex = 0;
            lblStageHeading.Text = "Leads by stage";
            //
            // flowStages
            //
            flowStages.AutoScroll = true;
            flowStages.Dock = DockStyle.Bottom;
            flowStages.FlowDirection = FlowDirection.LeftToRight;
            flowStages.Location = new Point(0, 28);
            flowStages.Name = "flowStages";
            flowStages.Padding = new Padding(14, 0, 8, 4);
            flowStages.Size = new Size(1100, 28);
            flowStages.WrapContents = false;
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
            listLeads.Location = new Point(0, 176);
            listLeads.MultiSelect = false;
            listLeads.Name = "listLeads";
            listLeads.TabIndex = 0;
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
            lblStatus.Dock = DockStyle.Bottom;
            lblStatus.Height = 30;
            lblStatus.Location = new Point(0, 690);
            lblStatus.Name = "lblStatus";
            lblStatus.Padding = new Padding(18, 6, 8, 0);
            lblStatus.TabIndex = 1;
            lblStatus.Text = "";
            //
            // PipelineSummaryView
            //
            AutoScaleDimensions = new SizeF(8F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(245, 247, 251);
            Controls.Add(listLeads);
            Controls.Add(lblStatus);
            Controls.Add(pnlSummary);
            Controls.Add(pnlFilters);
            Controls.Add(pnlHeader);
            Name = "PipelineSummaryView";
            Size = new Size(1120, 720);
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            pnlFilters.ResumeLayout(false);
            pnlFilters.PerformLayout();
            pnlSummary.ResumeLayout(false);
            pnlSummary.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Panel pnlFilters;
        private Label lblSearch;
        private TextBox txtSearch;
        private Label lblParcel;
        private ComboBox cboParcel;
        private Label lblAgent;
        private ComboBox cboAgent;
        private CheckBox chkClosed;
        private Button btnRefresh;
        private Button btnConfigureStages;
        private Panel pnlSummary;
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
