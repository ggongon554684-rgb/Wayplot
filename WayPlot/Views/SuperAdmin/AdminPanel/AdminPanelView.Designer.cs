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
        private Card headerCard;
        private Label lblStatus;
        private StyledButton btnRefresh;
        private FlowLayoutPanel sectionBar;
        private StyledButton btnNavOverview;
        private StyledButton btnNavRegistrations;
        private StyledButton btnNavTenants;
        private StyledButton btnNavSubscriptions;
        private StyledButton btnNavPlans;
        private TabControl tabs;
        private TabPage tabOverview;
        private Panel overviewHost;
        private TabPage tabRegistrations;
        private TableLayoutPanel registrationsBody;
        private Label lblRegistrationSearch;
        private TextBox txtRegistrationSearch;
        private Label lblRegistrationStatus;
        private ComboBox cboRegistrationStatus;
        private Label lblRegistrationPlan;
        private ComboBox cboRegistrationPlan;
        private DataGridView gridRegistrations;
        private FlowLayoutPanel registrationActions;
        private StyledButton btnViewRegistration;
        private StyledButton btnApprove;
        private StyledButton btnReject;
        private StyledButton btnRetry;
        private TabPage tabTenants;
        private TableLayoutPanel tenantsBody;
        private Label lblTenantSearch;
        private TextBox txtTenantSearch;
        private Label lblTenantStatus;
        private ComboBox cboTenantStatus;
        private Label lblTenantTier;
        private ComboBox cboTenantTier;
        private Label lblTenantPlan;
        private ComboBox cboTenantPlan;
        private Label lblTenantSchema;
        private ComboBox cboTenantSchema;
        private DataGridView gridTenants;
        private FlowLayoutPanel tenantActions;
        private StyledButton btnRenew;
        private StyledButton btnChangePlan;
        private StyledButton btnSuspend;
        private StyledButton btnReactivate;
        private StyledButton btnResetPassword;
        private TabPage tabSubscriptions;
        private TableLayoutPanel subscriptionsBody;
        private Label lblSubscriptionSearch;
        private TextBox txtSubscriptionSearch;
        private Label lblSubscriptionStatus;
        private ComboBox cboSubscriptionStatus;
        private Label lblSubscriptionTier;
        private ComboBox cboSubscriptionTier;
        private Label lblSubscriptionPlan;
        private ComboBox cboSubscriptionPlan;
        private DataGridView gridSubscriptions;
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
            headerCard = new Card();
            lblStatus = new Label();
            btnRefresh = new StyledButton();
            sectionBar = new FlowLayoutPanel();
            btnNavOverview = new StyledButton();
            btnNavRegistrations = new StyledButton();
            btnNavTenants = new StyledButton();
            btnNavSubscriptions = new StyledButton();
            btnNavPlans = new StyledButton();
            tabs = new TabControl();
            tabOverview = new TabPage();
            overviewHost = new Panel();
            tabRegistrations = new TabPage();
            registrationsBody = new TableLayoutPanel();
            lblRegistrationSearch = new Label();
            txtRegistrationSearch = new TextBox();
            lblRegistrationStatus = new Label();
            cboRegistrationStatus = new ComboBox();
            lblRegistrationPlan = new Label();
            cboRegistrationPlan = new ComboBox();
            gridRegistrations = new DataGridView();
            registrationActions = new FlowLayoutPanel();
            btnViewRegistration = new StyledButton();
            btnApprove = new StyledButton();
            btnReject = new StyledButton();
            btnRetry = new StyledButton();
            tabTenants = new TabPage();
            tenantsBody = new TableLayoutPanel();
            lblTenantSearch = new Label();
            txtTenantSearch = new TextBox();
            lblTenantStatus = new Label();
            cboTenantStatus = new ComboBox();
            lblTenantTier = new Label();
            cboTenantTier = new ComboBox();
            lblTenantPlan = new Label();
            cboTenantPlan = new ComboBox();
            lblTenantSchema = new Label();
            cboTenantSchema = new ComboBox();
            gridTenants = new DataGridView();
            tenantActions = new FlowLayoutPanel();
            btnRenew = new StyledButton();
            btnChangePlan = new StyledButton();
            btnSuspend = new StyledButton();
            btnReactivate = new StyledButton();
            btnResetPassword = new StyledButton();
            tabSubscriptions = new TabPage();
            subscriptionsBody = new TableLayoutPanel();
            lblSubscriptionSearch = new Label();
            txtSubscriptionSearch = new TextBox();
            lblSubscriptionStatus = new Label();
            cboSubscriptionStatus = new ComboBox();
            lblSubscriptionTier = new Label();
            cboSubscriptionTier = new ComboBox();
            lblSubscriptionPlan = new Label();
            cboSubscriptionPlan = new ComboBox();
            gridSubscriptions = new DataGridView();
            tabPlans = new TabPage();
            plansBody = new TableLayoutPanel();
            gridPlans = new DataGridView();
            planActions = new FlowLayoutPanel();
            btnNewPlan = new StyledButton();
            btnEditPlan = new StyledButton();
            btnTogglePlan = new StyledButton();
            actionToolTip = new ToolTip(components);
            root.SuspendLayout();
            headerCard.SuspendLayout();
            sectionBar.SuspendLayout();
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
            tabSubscriptions.SuspendLayout();
            subscriptionsBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridSubscriptions).BeginInit();
            tabPlans.SuspendLayout();
            plansBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridPlans).BeginInit();
            planActions.SuspendLayout();
            SuspendLayout();

            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(Theme.SpaceLg);
            root.BackColor = Theme.Canvas;

            headerCard.Title = "Platform status";
            headerCard.Dock = DockStyle.Fill;
            headerCard.AutoSize = true;
            headerCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerCard.Content.Dock = DockStyle.Top;
            headerCard.Content.AutoSize = true;
            headerCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            var headerRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Theme.Surface
            };
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            lblStatus.AutoSize = true;
            lblStatus.Text = "Loading platform data...";
            lblStatus.UseMnemonic = false;
            lblStatus.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            btnRefresh.Text = "Refresh";
            btnRefresh.Primary = false;
            btnRefresh.Margin = new Padding(Theme.SpaceMd, 0, 0, 0);
            headerRow.Controls.Add(lblStatus, 0, 0);
            headerRow.Controls.Add(btnRefresh, 1, 0);
            headerCard.Content.Controls.Add(headerRow);

            sectionBar.Dock = DockStyle.Fill;
            sectionBar.AutoSize = true;
            sectionBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            sectionBar.WrapContents = true;
            sectionBar.BackColor = Theme.Canvas;
            sectionBar.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            foreach (var button in new[] { btnNavOverview, btnNavRegistrations, btnNavTenants, btnNavSubscriptions, btnNavPlans })
            {
                button.Kind = ButtonKind.Secondary;
                button.Margin = new Padding(0, 0, Theme.SpaceSm, 0);
                sectionBar.Controls.Add(button);
            }
            btnNavOverview.Text = "Overview";
            btnNavRegistrations.Text = "Registrations";
            btnNavTenants.Text = "Tenants";
            btnNavSubscriptions.Text = "Subscriptions";
            btnNavPlans.Text = "Plans";

            tabs.Dock = DockStyle.Fill;
            tabs.Appearance = TabAppearance.FlatButtons;
            tabs.ItemSize = new Size(0, 1);
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.Multiline = false;
            tabs.Margin = Padding.Empty;

            overviewHost.Dock = DockStyle.Fill;
            overviewHost.AutoScroll = true;
            overviewHost.BackColor = Theme.Canvas;
            tabOverview.Text = "Overview";
            tabOverview.BackColor = Theme.Canvas;
            tabOverview.Padding = Padding.Empty;
            tabOverview.Controls.Add(overviewHost);

            BuildFilterBar(registrationsBody, tabRegistrations,
                [lblRegistrationSearch, txtRegistrationSearch, lblRegistrationStatus, cboRegistrationStatus,
                 lblRegistrationPlan, cboRegistrationPlan],
                gridRegistrations, registrationActions);
            lblRegistrationSearch.Text = "Search";
            txtRegistrationSearch.PlaceholderText = "Business, contact, email, reference...";
            txtRegistrationSearch.Width = 260;
            lblRegistrationStatus.Text = "Status";
            lblRegistrationPlan.Text = "Plan";
            foreach (var combo in new[] { cboRegistrationStatus, cboRegistrationPlan })
            {
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
                combo.Width = 170;
            }
            btnViewRegistration.Text = "View details...";
            btnApprove.Text = "Approve...";
            btnReject.Text = "Reject...";
            btnRetry.Text = "Retry provisioning...";
            foreach (var button in new[] { btnViewRegistration, btnApprove, btnReject, btnRetry })
                registrationActions.Controls.Add(button);
            tabRegistrations.Text = "Registrations";

            BuildFilterBar(tenantsBody, tabTenants,
                [lblTenantSearch, txtTenantSearch, lblTenantStatus, cboTenantStatus, lblTenantTier, cboTenantTier,
                 lblTenantPlan, cboTenantPlan, lblTenantSchema, cboTenantSchema],
                gridTenants, tenantActions);
            lblTenantSearch.Text = "Search";
            txtTenantSearch.PlaceholderText = "Tenant, plan, suspended reason...";
            txtTenantSearch.Width = 220;
            lblTenantStatus.Text = "Status";
            lblTenantTier.Text = "Tier";
            lblTenantPlan.Text = "Plan";
            lblTenantSchema.Text = "Schema";
            foreach (var combo in new[] { cboTenantStatus, cboTenantTier, cboTenantPlan, cboTenantSchema })
            {
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
                combo.Width = 155;
            }
            btnRenew.Text = "Renew...";
            btnChangePlan.Text = "Change plan...";
            btnSuspend.Text = "Suspend...";
            btnReactivate.Text = "Reactivate";
            btnResetPassword.Text = "Reset password...";
            foreach (var button in new[] { btnRenew, btnChangePlan, btnSuspend, btnReactivate, btnResetPassword })
                tenantActions.Controls.Add(button);
            tabTenants.Text = "Tenants";

            BuildFilterBar(subscriptionsBody, tabSubscriptions,
                [lblSubscriptionSearch, txtSubscriptionSearch, lblSubscriptionStatus, cboSubscriptionStatus,
                 lblSubscriptionTier, cboSubscriptionTier, lblSubscriptionPlan, cboSubscriptionPlan],
                gridSubscriptions, null);
            lblSubscriptionSearch.Text = "Search";
            txtSubscriptionSearch.PlaceholderText = "Tenant, plan, suspended reason...";
            txtSubscriptionSearch.Width = 240;
            lblSubscriptionStatus.Text = "Subscription";
            lblSubscriptionTier.Text = "Tier";
            lblSubscriptionPlan.Text = "Plan";
            foreach (var combo in new[] { cboSubscriptionStatus, cboSubscriptionTier, cboSubscriptionPlan })
            {
                combo.DropDownStyle = ComboBoxStyle.DropDownList;
                combo.Width = 170;
            }
            tabSubscriptions.Text = "Subscriptions";

            plansBody.ColumnCount = 1;
            plansBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            plansBody.RowCount = 2;
            plansBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            plansBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            plansBody.Dock = DockStyle.Fill;
            plansBody.BackColor = Theme.Canvas;
            StyleGrid(gridPlans);
            var plansCard = new Card { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Theme.SpaceMd) };
            plansCard.Content.Controls.Add(gridPlans);
            planActions.Dock = DockStyle.Fill;
            planActions.FlowDirection = FlowDirection.RightToLeft;
            planActions.WrapContents = true;
            planActions.AutoSize = true;
            planActions.BackColor = Theme.Canvas;
            foreach (var button in new[] { btnNewPlan, btnEditPlan, btnTogglePlan })
            {
                button.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
                planActions.Controls.Add(button);
            }
            btnNewPlan.Text = "New plan...";
            btnEditPlan.Text = "Edit plan...";
            btnTogglePlan.Text = "Deactivate";
            plansBody.Controls.Add(plansCard, 0, 0);
            plansBody.Controls.Add(planActions, 0, 1);
            tabPlans.Text = "Plans";
            tabPlans.BackColor = Theme.Canvas;
            tabPlans.Padding = new Padding(Theme.SpaceSm);
            tabPlans.Controls.Add(plansBody);

            tabs.Controls.Add(tabOverview);
            tabs.Controls.Add(tabRegistrations);
            tabs.Controls.Add(tabTenants);
            tabs.Controls.Add(tabSubscriptions);
            tabs.Controls.Add(tabPlans);

            root.Controls.Add(headerCard, 0, 0);
            root.Controls.Add(sectionBar, 0, 1);
            root.Controls.Add(tabs, 0, 2);
            Controls.Add(root);
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Name = "AdminPanelView";
            Size = new System.Drawing.Size(1100, 700);
            root.ResumeLayout(false);
            headerCard.ResumeLayout(false);
            sectionBar.ResumeLayout(false);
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
            tabSubscriptions.ResumeLayout(false);
            subscriptionsBody.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridSubscriptions).EndInit();
            tabPlans.ResumeLayout(false);
            plansBody.ResumeLayout(false);
            planActions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridPlans).EndInit();
            ResumeLayout(false);
        }

        private void BuildFilterBar(
            TableLayoutPanel body,
            TabPage page,
            Control[] labelsAndInputs,
            DataGridView grid,
            FlowLayoutPanel actions)
        {
            var filterCard = new Card
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, Theme.SpaceMd)
            };
            filterCard.Content.Dock = DockStyle.Top;
            filterCard.Content.AutoSize = true;
            filterCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var filters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                BackColor = Theme.Surface,
                Margin = Padding.Empty
            };
            for (var index = 0; index < labelsAndInputs.Length; index++)
            {
                var control = labelsAndInputs[index];
                if (control is Label label)
                {
                    label.AutoSize = true;
                    label.Font = Theme.Small;
                    label.ForeColor = Theme.TextMuted;
                    label.Margin = new Padding(0, Theme.SpaceSm, Theme.SpaceXs, 0);
                    label.UseMnemonic = false;
                }
                else
                {
                    control.Font = Theme.Body;
                    control.Margin = new Padding(0, 0, Theme.SpaceMd, Theme.SpaceXs);
                }
                filters.Controls.Add(control);
            }
            filterCard.Content.Controls.Add(filters);

            StyleGrid(grid);
            var gridCard = new Card { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Theme.SpaceMd) };
            gridCard.Content.Controls.Add(grid);

            body.ColumnCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            body.RowCount = actions is null ? 2 : 3;
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            if (actions is not null) body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.Dock = DockStyle.Fill;
            body.BackColor = Theme.Canvas;
            body.Controls.Add(filterCard, 0, 0);
            body.Controls.Add(gridCard, 0, 1);
            if (actions is not null)
            {
                actions.Dock = DockStyle.Fill;
                actions.FlowDirection = FlowDirection.RightToLeft;
                actions.WrapContents = true;
                actions.AutoSize = true;
                actions.BackColor = Theme.Canvas;
                foreach (Control child in actions.Controls)
                    child.Margin = new Padding(Theme.SpaceSm, 0, 0, 0);
                body.Controls.Add(actions, 0, 2);
            }
            page.BackColor = Theme.Canvas;
            page.Padding = new Padding(Theme.SpaceSm);
            page.Controls.Add(body);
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
            Theme.StyleGrid(grid);
        }
    }
}
