#nullable disable
using WayPlot.UI;
namespace WayPlot.Views
{
    partial class TeamAdminView
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel root;
        private WayPlot.UI.Card headerCard;
        private Label lblStatus;
        private FlowLayoutPanel headerButtons;
        private StyledButton btnInvite;
        private StyledButton btnChangeRole;
        private StyledButton btnCompanyProfile;
        private WayPlot.UI.Card staffCard;
        private ListView listStaff;
        private ColumnHeader colName;
        private ColumnHeader colUsername;
        private ColumnHeader colRole;
        private ColumnHeader colState;
        private ColumnHeader colLeads;
        private ColumnHeader colParcels;
        private ColumnHeader colBranch;
        private FlowLayoutPanel staffActions;
        private StyledButton btnDeactivate;
        private StyledButton btnReactivate;
        private Label lblBranch;
        private ComboBox cboBranch;
        private StyledButton btnChangeBranch;
        private WayPlot.UI.Card reassignmentCard;
        private TableLayoutPanel reassignmentLayout;
        private Label lblRecordType;
        private ComboBox cboRecordType;
        private Label lblRecord;
        private ComboBox cboRecord;
        private Label lblTarget;
        private ComboBox cboTarget;
        private CheckBox chkIncludeOpenLeads;
        private StyledButton btnReassign;
        private Label lblSource;
        private ComboBox cboSource;
        private Label lblDestination;
        private ComboBox cboDestination;
        private StyledButton btnReassignAll;
        private ToolTip toolTip;

        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            root = new TableLayoutPanel();
            headerCard = new WayPlot.UI.Card();
            lblStatus = new Label();
            headerButtons = new FlowLayoutPanel();
            btnInvite = new StyledButton();
            btnChangeRole = new StyledButton();
            btnCompanyProfile = new StyledButton();
            staffCard = new WayPlot.UI.Card();
            listStaff = new ListView();
            colName = new ColumnHeader();
            colUsername = new ColumnHeader();
            colRole = new ColumnHeader();
            colState = new ColumnHeader();
            colLeads = new ColumnHeader();
            colParcels = new ColumnHeader();
            colBranch = new ColumnHeader();
            staffActions = new FlowLayoutPanel();
            btnDeactivate = new StyledButton();
            btnReactivate = new StyledButton();
            lblBranch = new Label();
            cboBranch = new ComboBox();
            btnChangeBranch = new StyledButton();
            reassignmentCard = new WayPlot.UI.Card();
            reassignmentLayout = new TableLayoutPanel();
            lblRecordType = new Label();
            cboRecordType = new ComboBox();
            lblRecord = new Label();
            cboRecord = new ComboBox();
            lblTarget = new Label();
            cboTarget = new ComboBox();
            chkIncludeOpenLeads = new CheckBox();
            btnReassign = new StyledButton();
            lblSource = new Label();
            cboSource = new ComboBox();
            lblDestination = new Label();
            cboDestination = new ComboBox();
            btnReassignAll = new StyledButton();
            toolTip = new ToolTip(components);
            root.SuspendLayout();
            headerButtons.SuspendLayout();
            staffActions.SuspendLayout();
            reassignmentLayout.SuspendLayout();
            SuspendLayout();

            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(WayPlot.UI.Theme.SpaceLg);

            headerCard.Dock = DockStyle.Fill;
            headerCard.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceMd);
            lblStatus.AutoSize = true;
            lblStatus.Text = "Loading staff...";
            lblStatus.UseMnemonic = false;
            lblStatus.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            headerButtons.AutoSize = true;
            headerButtons.FlowDirection = FlowDirection.RightToLeft;
            headerButtons.WrapContents = false;
            headerButtons.Controls.Add(btnInvite);
            headerButtons.Controls.Add(btnChangeRole);
            headerButtons.Controls.Add(btnCompanyProfile);
            btnInvite.Text = "Invite";
            btnChangeRole.Text = "Change role";
            btnCompanyProfile.Text = "Company profile";
            btnCompanyProfile.Primary = true;
            var headerRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                BackColor = WayPlot.UI.Theme.Surface
            };
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            headerRow.Controls.Add(lblStatus, 0, 0);
            headerRow.Controls.Add(headerButtons, 1, 0);
            headerCard.Content.Controls.Add(headerRow);

            staffCard.Title = "Staff";
            staffCard.Dock = DockStyle.Fill;
            staffCard.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceMd);
            listStaff.BorderStyle = BorderStyle.None;
            listStaff.Columns.AddRange(new[] { colName, colUsername, colRole, colState, colLeads, colParcels, colBranch });
            listStaff.Dock = DockStyle.Fill;
            listStaff.FullRowSelect = true;
            listStaff.HideSelection = false;
            listStaff.MultiSelect = false;
            listStaff.View = View.Details;
            colName.Text = "Name";
            colName.Width = 180;
            colUsername.Text = "Username";
            colUsername.Width = 150;
            colRole.Text = "Role (read-only)";
            colRole.Width = 130;
            colState.Text = "Account";
            colState.Width = 90;
            colLeads.Text = "Open leads";
            colLeads.Width = 90;
            colParcels.Text = "Available parcels";
            colParcels.Width = 120;
            colBranch.Text = "Branch";
            colBranch.Width = 150;
            var staffBody = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = WayPlot.UI.Theme.Surface
            };
            staffBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            staffBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            staffBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            staffActions.AutoSize = true;
            staffActions.FlowDirection = FlowDirection.LeftToRight;
            staffActions.WrapContents = false;
            staffActions.Controls.Add(btnDeactivate);
            staffActions.Controls.Add(btnReactivate);
            staffActions.Controls.Add(lblBranch);
            staffActions.Controls.Add(cboBranch);
            staffActions.Controls.Add(btnChangeBranch);
            btnDeactivate.Text = "Deactivate";
            btnReactivate.Text = "Reactivate";
            lblBranch.AutoSize = true;
            lblBranch.Text = "Branch";
            lblBranch.Margin = new Padding(WayPlot.UI.Theme.SpaceMd, WayPlot.UI.Theme.SpaceXs, WayPlot.UI.Theme.SpaceXs, WayPlot.UI.Theme.SpaceXs);
            cboBranch.DropDownStyle = ComboBoxStyle.DropDownList;
            cboBranch.Dock = DockStyle.Left;
            btnChangeBranch.Text = "Change branch";
            staffBody.Controls.Add(listStaff, 0, 0);
            staffBody.Controls.Add(staffActions, 0, 1);
            staffCard.Content.Controls.Add(staffBody);

            reassignmentCard.Title = "Reassign records";
            reassignmentCard.Dock = DockStyle.Fill;
            reassignmentLayout.ColumnCount = 4;
            reassignmentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            reassignmentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            reassignmentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            reassignmentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            reassignmentLayout.RowCount = 5;
            for (var i = 0; i < 5; i++) reassignmentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            reassignmentLayout.Controls.Add(lblRecordType, 0, 0);
            reassignmentLayout.Controls.Add(cboRecordType, 1, 0);
            reassignmentLayout.Controls.Add(lblRecord, 2, 0);
            reassignmentLayout.Controls.Add(cboRecord, 3, 0);
            reassignmentLayout.Controls.Add(lblTarget, 0, 1);
            reassignmentLayout.Controls.Add(cboTarget, 1, 1);
            reassignmentLayout.Controls.Add(chkIncludeOpenLeads, 2, 1);
            reassignmentLayout.SetColumnSpan(chkIncludeOpenLeads, 2);
            reassignmentLayout.Controls.Add(btnReassign, 3, 2);
            reassignmentLayout.Controls.Add(lblSource, 0, 3);
            reassignmentLayout.Controls.Add(cboSource, 1, 3);
            reassignmentLayout.Controls.Add(lblDestination, 2, 3);
            reassignmentLayout.Controls.Add(cboDestination, 3, 3);
            reassignmentLayout.Controls.Add(btnReassignAll, 3, 4);
            reassignmentLayout.Dock = DockStyle.Fill;
            foreach (var label in new[] { lblRecordType, lblRecord, lblTarget, lblSource, lblDestination })
            {
                label.AutoSize = true;
                label.Margin = new Padding(0, WayPlot.UI.Theme.SpaceXs, WayPlot.UI.Theme.SpaceSm, WayPlot.UI.Theme.SpaceXs);
                label.UseMnemonic = false;
            }
            lblRecordType.Text = "Record type";
            lblRecord.Text = "Lead/contact/parcel";
            lblTarget.Text = "Assign to Agent";
            lblSource.Text = "Reassign all from";
            lblDestination.Text = "To Agent";
            foreach (var combo in new[] { cboRecordType, cboRecord, cboTarget, cboSource, cboDestination })
            {
                combo.Dock = DockStyle.Fill;
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
            }
            chkIncludeOpenLeads.AutoSize = true;
            chkIncludeOpenLeads.UseMnemonic = false;
            btnReassign.Text = "Reassign selected record";
            btnReassignAll.Text = "Reassign all from Agent";
            btnReassignAll.Primary = true;
            reassignmentCard.Content.Controls.Add(reassignmentLayout);

            root.Controls.Add(headerCard, 0, 0);
            root.Controls.Add(staffCard, 0, 1);
            root.Controls.Add(reassignmentCard, 0, 2);
            Controls.Add(root);
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Name = "TeamAdminView";
            Size = new System.Drawing.Size(1100, 700);
            root.ResumeLayout(false);
            headerButtons.ResumeLayout(false);
            staffActions.ResumeLayout(false);
            reassignmentLayout.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}
