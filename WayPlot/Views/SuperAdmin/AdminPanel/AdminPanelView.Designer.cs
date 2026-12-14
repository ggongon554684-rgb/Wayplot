#nullable disable
using WayPlot.UI;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
namespace WayPlot.Views.SuperAdmin.AdminPanel
{
    partial class AdminPanelView
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel root;
        private WayPlot.UI.Controls.Card headerCard;
        private Label lblStatus;
        private StyledButton btnRefresh;
        private TabControl tabs;
        private TabPage tabOverview;
        private Panel overviewHost;
        private TabPage tabRegistrations;
        private TableLayoutPanel registrationsBody;
        private DataGridView gridRegistrations;
        private FlowLayoutPanel registrationActions;
        private StyledButton btnApprove;
        private StyledButton btnReject;
        private StyledButton btnRetry;
        private TabPage tabTenants;
        private TableLayoutPanel tenantsBody;
        private DataGridView gridTenants;
        private FlowLayoutPanel tenantActions;
        private StyledButton btnRenew;
        private StyledButton btnChangePlan;
        private StyledButton btnSuspend;
        private StyledButton btnReactivate;
        private StyledButton btnResetPassword;
        private TabPage tabPlans;
        private TableLayoutPanel plansBody;
        private DataGridView gridPlans;
        private FlowLayoutPanel planActions;
        private StyledButton btnNewPlan;
        private StyledButton btnEditPlan;
        private StyledButton btnTogglePlan;
        private ToolTip actionToolTip;

        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            root = new TableLayoutPanel();
            headerCard = new WayPlot.UI.Controls.Card();
            lblStatus = new Label();
            btnRefresh = new StyledButton();
            tabs = new TabControl();
            tabOverview = new TabPage();
            overviewHost = new Panel();
            tabRegistrations = new TabPage();
            registrationsBody = new TableLayoutPanel();
            gridRegistrations = new DataGridView();
            registrationActions = new FlowLayoutPanel();
            btnApprove = new StyledButton();
            btnReject = new StyledButton();
            btnRetry = new StyledButton();
            tabTenants = new TabPage();
            tenantsBody = new TableLayoutPanel();
            gridTenants = new DataGridView();
            tenantActions = new FlowLayoutPanel();
            btnRenew = new StyledButton();
            btnChangePlan = new StyledButton();
            btnSuspend = new StyledButton();
            btnReactivate = new StyledButton();
            btnResetPassword = new StyledButton();
            tabPlans = new TabPage();
            plansBody = new TableLayoutPanel();
            gridPlans = new DataGridView();
            planActions = new FlowLayoutPanel();
            btnNewPlan = new StyledButton();
            btnEditPlan = new StyledButton();
            btnTogglePlan = new StyledButton();
            actionToolTip = new ToolTip(components);
            root.SuspendLayout();
            tabs.SuspendLayout();
            tabOverview.SuspendLayout();
            tabRegistrations.SuspendLayout();
            registrationsBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridRegistrations).BeginInit();
            registrationActions.SuspendLayout();
            tabTenants.SuspendLayout();
            tenantsBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridTenants).BeginInit();
            tenantActions.SuspendLayout();
            tabPlans.SuspendLayout();
            plansBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridPlans).BeginInit();
            planActions.SuspendLayout();
            SuspendLayout();

            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(WayPlot.UI.Theme.SpaceLg);
            root.BackColor = WayPlot.UI.Theme.Canvas;

            headerCard.Title = "Platform status";
            headerCard.Dock = DockStyle.Fill;
            headerCard.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceMd);
            var headerRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = WayPlot.UI.Theme.Surface
            };
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            lblStatus.AutoSize = true;
            lblStatus.Text = "Loading platform data...";
            lblStatus.UseMnemonic = false;
            lblStatus.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            btnRefresh.Text = "Refresh";
            btnRefresh.Primary = true;
            btnRefresh.Margin = new Padding(WayPlot.UI.Theme.SpaceMd, 0, 0, 0);
            headerRow.Controls.Add(lblStatus, 0, 0);
            headerRow.Controls.Add(btnRefresh, 1, 0);
            headerCard.Content.Controls.Add(headerRow);

            tabs.Dock = DockStyle.Fill;
            tabs.Appearance = TabAppearance.Normal;
            tabs.Margin = Padding.Empty;

            overviewHost.Dock = DockStyle.Fill;
            overviewHost.AutoScroll = true;
            overviewHost.BackColor = WayPlot.UI.Theme.Canvas;
            overviewHost.Padding = new Padding(WayPlot.UI.Theme.SpaceMd);
            tabOverview.Text = "Overview";
            tabOverview.BackColor = WayPlot.UI.Theme.Canvas;
            tabOverview.Padding = new Padding(WayPlot.UI.Theme.SpaceSm);
            tabOverview.Controls.Add(overviewHost);

            registrationsBody.ColumnCount = 1;
            registrationsBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            registrationsBody.RowCount = 2;
            registrationsBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            registrationsBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            registrationsBody.Dock = DockStyle.Fill;
            registrationsBody.BackColor = WayPlot.UI.Theme.Surface;
            StyleGrid(gridRegistrations);
            registrationActions.Dock = DockStyle.Fill;
            registrationActions.FlowDirection = FlowDirection.RightToLeft;
            registrationActions.WrapContents = true;
            registrationActions.AutoSize = true;
            registrationActions.Padding = new Padding(0, WayPlot.UI.Theme.SpaceSm, 0, 0);
            registrationActions.BackColor = WayPlot.UI.Theme.Surface;
            foreach (var button in new[] { btnApprove, btnReject, btnRetry })
            {
                button.Margin = new Padding(WayPlot.UI.Theme.SpaceSm, 0, 0, 0);
                registrationActions.Controls.Add(button);
            }
            btnApprove.Text = "Approve...";
            btnReject.Text = "Reject...";
            btnRetry.Text = "Retry provisioning...";
            registrationsBody.Controls.Add(gridRegistrations, 0, 0);
            registrationsBody.Controls.Add(registrationActions, 0, 1);
            tabRegistrations.Text = "Registrations";
            tabRegistrations.BackColor = WayPlot.UI.Theme.Surface;
            tabRegistrations.Padding = new Padding(WayPlot.UI.Theme.SpaceSm);
            tabRegistrations.Controls.Add(registrationsBody);

            tenantsBody.ColumnCount = 1;
            tenantsBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tenantsBody.RowCount = 2;
            tenantsBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tenantsBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tenantsBody.Dock = DockStyle.Fill;
            tenantsBody.BackColor = WayPlot.UI.Theme.Surface;
            StyleGrid(gridTenants);
            tenantActions.Dock = DockStyle.Fill;
            tenantActions.FlowDirection = FlowDirection.RightToLeft;
            tenantActions.WrapContents = true;
            tenantActions.AutoSize = true;
            tenantActions.Padding = new Padding(0, WayPlot.UI.Theme.SpaceSm, 0, 0);
            tenantActions.BackColor = WayPlot.UI.Theme.Surface;
            foreach (var button in new[] { btnRenew, btnChangePlan, btnSuspend, btnReactivate, btnResetPassword })
            {
                button.Margin = new Padding(WayPlot.UI.Theme.SpaceSm, 0, 0, 0);
                tenantActions.Controls.Add(button);
            }
            btnRenew.Text = "Renew...";
            btnChangePlan.Text = "Change plan...";
            btnSuspend.Text = "Suspend...";
            btnReactivate.Text = "Reactivate";
            btnResetPassword.Text = "Reset password...";
            tenantsBody.Controls.Add(gridTenants, 0, 0);
            tenantsBody.Controls.Add(tenantActions, 0, 1);
            tabTenants.Text = "Tenants and subscriptions";
            tabTenants.BackColor = WayPlot.UI.Theme.Surface;
            tabTenants.Padding = new Padding(WayPlot.UI.Theme.SpaceSm);
            tabTenants.Controls.Add(tenantsBody);

            plansBody.ColumnCount = 1;
            plansBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            plansBody.RowCount = 2;
            plansBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            plansBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            plansBody.Dock = DockStyle.Fill;
            plansBody.BackColor = WayPlot.UI.Theme.Surface;
            StyleGrid(gridPlans);
            planActions.Dock = DockStyle.Fill;
            planActions.FlowDirection = FlowDirection.RightToLeft;
            planActions.WrapContents = true;
            planActions.AutoSize = true;
            planActions.Padding = new Padding(0, WayPlot.UI.Theme.SpaceSm, 0, 0);
            planActions.BackColor = WayPlot.UI.Theme.Surface;
            foreach (var button in new[] { btnNewPlan, btnEditPlan, btnTogglePlan })
            {
                button.Margin = new Padding(WayPlot.UI.Theme.SpaceSm, 0, 0, 0);
                planActions.Controls.Add(button);
            }
            btnNewPlan.Text = "New plan...";
            btnEditPlan.Text = "Edit plan...";
            btnTogglePlan.Text = "Deactivate";
            plansBody.Controls.Add(gridPlans, 0, 0);
            plansBody.Controls.Add(planActions, 0, 1);
            tabPlans.Text = "Plans";
            tabPlans.BackColor = WayPlot.UI.Theme.Surface;
            tabPlans.Padding = new Padding(WayPlot.UI.Theme.SpaceSm);
            tabPlans.Controls.Add(plansBody);

            tabs.Controls.Add(tabOverview);
            tabs.Controls.Add(tabRegistrations);
            tabs.Controls.Add(tabTenants);
            tabs.Controls.Add(tabPlans);

            root.Controls.Add(headerCard, 0, 0);
            root.Controls.Add(tabs, 0, 1);
            Controls.Add(root);
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Name = "AdminPanelView";
            Size = new System.Drawing.Size(1100, 700);
            root.ResumeLayout(false);
            tabs.ResumeLayout(false);
            tabOverview.ResumeLayout(false);
            tabRegistrations.ResumeLayout(false);
            registrationsBody.ResumeLayout(false);
            registrationActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridRegistrations).EndInit();
            tabTenants.ResumeLayout(false);
            tenantsBody.ResumeLayout(false);
            tenantActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridTenants).EndInit();
            tabPlans.ResumeLayout(false);
            plansBody.ResumeLayout(false);
            planActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridPlans).EndInit();
            ResumeLayout(false);
        }

        private static void StyleGrid(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            WayPlot.UI.Theme.StyleGrid(grid);
        }
    }
}
