#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.Branching
{
    partial class BranchesView
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel root;
        private Card headerCard;
        private TableLayoutPanel headerBody;
        private FlowLayoutPanel headerActions;
        private StyledButton btnNewBranch;
        private StyledButton btnRename;
        private StyledButton btnDeactivate;
        private StyledButton btnTransferParcel;
        private StyledButton btnRefresh;
        private Label lblSplitNote;
        private FlowLayoutPanel searchRow;
        private Label lblSearch;
        private TextBox txtSearch;
        private TableLayoutPanel workspace;
        private Card listCard;
        private DataGridView gridBranches;
        private Panel detailScroll;
        private TableLayoutPanel detailStack;
        private Card splitCard;
        private TableLayoutPanel splitLayout;
        private DetailSection summarySection;
        private TableLayoutPanel splitInputs;
        private Label lblCompany;
        private NumericUpDown nudCompany;
        private Label lblBranchShare;
        private NumericUpDown nudBranchShare;
        private Label lblAgentShare;
        private NumericUpDown nudAgentShare;
        private Label lblSplitTotal;
        private StyledButton btnSaveSplit;
        private Card agentsCard;
        private DataGridView gridAgents;
        private Card parcelsCard;
        private DataGridView gridParcels;
        private Label lblStatus;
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
            headerBody = new TableLayoutPanel();
            headerActions = new FlowLayoutPanel();
            btnNewBranch = new StyledButton();
            btnRename = new StyledButton();
            btnDeactivate = new StyledButton();
            btnTransferParcel = new StyledButton();
            btnRefresh = new StyledButton();
            lblSplitNote = new Label();
            searchRow = new FlowLayoutPanel();
            lblSearch = new Label();
            txtSearch = new TextBox();
            workspace = new TableLayoutPanel();
            listCard = new Card();
            gridBranches = new DataGridView();
            detailScroll = new Panel();
            detailStack = new TableLayoutPanel();
            splitCard = new Card();
            splitLayout = new TableLayoutPanel();
            summarySection = new DetailSection();
            splitInputs = new TableLayoutPanel();
            lblCompany = new Label();
            nudCompany = new NumericUpDown();
            lblBranchShare = new Label();
            nudBranchShare = new NumericUpDown();
            lblAgentShare = new Label();
            nudAgentShare = new NumericUpDown();
            lblSplitTotal = new Label();
            btnSaveSplit = new StyledButton();
            agentsCard = new Card();
            gridAgents = new DataGridView();
            parcelsCard = new Card();
            gridParcels = new DataGridView();
            lblStatus = new Label();
            actionToolTip = new ToolTip(components);

            root.SuspendLayout();
            headerBody.SuspendLayout();
            headerActions.SuspendLayout();
            searchRow.SuspendLayout();
            workspace.SuspendLayout();
            detailScroll.SuspendLayout();
            detailStack.SuspendLayout();
            splitLayout.SuspendLayout();
            splitInputs.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridBranches).BeginInit();
            ((System.ComponentModel.ISupportInitialize)gridAgents).BeginInit();
            ((System.ComponentModel.ISupportInitialize)gridParcels).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudCompany).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudBranchShare).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudAgentShare).BeginInit();
            SuspendLayout();

            // root
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.Padding = new Padding(Theme.SpaceLg);
            root.BackColor = Theme.Canvas;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));

            // headerCard
            headerCard.Dock = DockStyle.Top;
            headerCard.AutoSize = true;
            headerCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerCard.Title = string.Empty;
            headerCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            headerCard.Content.Dock = DockStyle.Top;
            headerCard.Content.AutoSize = true;
            headerCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerCard.Content.Margin = Padding.Empty;

            headerBody.Dock = DockStyle.Top;
            headerBody.AutoSize = true;
            headerBody.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerBody.ColumnCount = 2;
            headerBody.RowCount = 1;
            headerBody.BackColor = Theme.Surface;
            headerBody.Margin = Padding.Empty;
            headerBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            headerBody.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            headerActions.Dock = DockStyle.Fill;
            headerActions.AutoSize = true;
            headerActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            headerActions.WrapContents = true;
            headerActions.BackColor = Theme.Surface;
            headerActions.Margin = Padding.Empty;

            btnNewBranch.Text = "New branch";
            btnNewBranch.Kind = ButtonKind.Primary;
            btnNewBranch.Width = 112;
            btnNewBranch.Margin = new Padding(0, 0, Theme.SpaceSm, Theme.SpaceXs);
            btnNewBranch.Name = "btnNewBranch";

            btnRename.Text = "Rename";
            btnRename.Kind = ButtonKind.Secondary;
            btnRename.Width = 96;
            btnRename.Margin = new Padding(0, 0, Theme.SpaceSm, Theme.SpaceXs);
            btnRename.Name = "btnRename";

            btnDeactivate.Text = "Deactivate";
            btnDeactivate.Kind = ButtonKind.Danger;
            btnDeactivate.Width = 104;
            btnDeactivate.Margin = new Padding(0, 0, Theme.SpaceSm, Theme.SpaceXs);
            btnDeactivate.Name = "btnDeactivate";

            btnTransferParcel.Text = "Transfer parcel...";
            btnTransferParcel.Kind = ButtonKind.Secondary;
            btnTransferParcel.Width = 136;
            btnTransferParcel.Margin = new Padding(0, 0, Theme.SpaceSm, Theme.SpaceXs);
            btnTransferParcel.Name = "btnTransferParcel";
            btnTransferParcel.AccessibleName = "Transfer the selected parcel to another branch";

            btnRefresh.Text = "Refresh";
            btnRefresh.Kind = ButtonKind.Secondary;
            btnRefresh.Width = 92;
            btnRefresh.Margin = new Padding(0, 0, 0, Theme.SpaceXs);
            btnRefresh.Name = "btnRefresh";

            headerActions.Controls.Add(btnNewBranch);
            headerActions.Controls.Add(btnRename);
            headerActions.Controls.Add(btnDeactivate);
            headerActions.Controls.Add(btnTransferParcel);
            headerActions.Controls.Add(btnRefresh);

            searchRow.Dock = DockStyle.Fill;
            searchRow.AutoSize = true;
            searchRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            searchRow.WrapContents = false;
            searchRow.BackColor = Theme.Surface;
            searchRow.Margin = Padding.Empty;

            lblSearch.AutoSize = true;
            lblSearch.Text = "Search";
            lblSearch.Font = Theme.SmallBold;
            lblSearch.ForeColor = Theme.TextMuted;
            lblSearch.Margin = new Padding(Theme.SpaceMd, 8, Theme.SpaceSm, 0);
            lblSearch.UseMnemonic = false;

            txtSearch.Width = 200;
            txtSearch.Font = Theme.Body;
            txtSearch.PlaceholderText = "Filter branches...";
            txtSearch.Margin = new Padding(0, 4, 0, 0);
            txtSearch.Name = "txtSearch";
            txtSearch.AccessibleName = "Search branches";

            searchRow.Controls.Add(lblSearch);
            searchRow.Controls.Add(txtSearch);

            headerBody.Controls.Add(headerActions, 0, 0);
            headerBody.Controls.Add(searchRow, 1, 0);
            headerCard.Content.Controls.Add(headerBody);

            // workspace: left branch list (40%), right branch detail (60%)
            workspace.Dock = DockStyle.Fill;
            workspace.ColumnCount = 2;
            workspace.RowCount = 1;
            workspace.BackColor = Theme.Canvas;
            workspace.Margin = Padding.Empty;
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            listCard.Dock = DockStyle.Fill;
            listCard.Title = "Branches";
            listCard.Margin = new Padding(0, 0, Theme.SpaceMd, 0);
            listCard.Content.Padding = new Padding(0, Theme.SpaceSm, 0, 0);

            ConfigureGrid(gridBranches, "gridBranches", "Branches list");
            listCard.Content.Controls.Add(gridBranches);

            detailScroll.Dock = DockStyle.Fill;
            detailScroll.AutoScroll = true;
            detailScroll.BackColor = Theme.Canvas;
            detailScroll.Margin = Padding.Empty;

            detailStack.Dock = DockStyle.Top;
            detailStack.AutoSize = true;
            detailStack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            detailStack.ColumnCount = 1;
            detailStack.RowCount = 4;
            detailStack.BackColor = Theme.Canvas;
            detailStack.Margin = Padding.Empty;
            detailStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 240F));
            detailStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 240F));

            summarySection.Heading = "Branch overview";
            summarySection.Dock = DockStyle.Top;
            summarySection.Margin = new Padding(0, 0, 0, Theme.SpaceMd);

            // splitCard
            splitCard.Dock = DockStyle.Top;
            splitCard.AutoSize = true;
            splitCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            splitCard.Title = "Commission split";
            splitCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            splitCard.Content.Dock = DockStyle.Top;
            splitCard.Content.AutoSize = true;
            splitCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            splitCard.Content.Margin = Padding.Empty;
            splitCard.Content.Padding = new Padding(0, Theme.SpaceSm, 0, 0);

            splitLayout.Dock = DockStyle.Top;
            splitLayout.AutoSize = true;
            splitLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            splitLayout.ColumnCount = 1;
            splitLayout.RowCount = 3;
            splitLayout.BackColor = Theme.Surface;
            splitLayout.Margin = Padding.Empty;
            splitLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            splitLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splitLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            splitLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            lblSplitNote.AutoSize = true;
            lblSplitNote.Dock = DockStyle.Top;
            lblSplitNote.Font = Theme.Small;
            lblSplitNote.ForeColor = Theme.TextMuted;
            lblSplitNote.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
            lblSplitNote.MaximumSize = new Size(560, 0);
            lblSplitNote.UseMnemonic = false;
            lblSplitNote.Name = "lblSplitNote";
            lblSplitNote.Text = "A saved branch split overrides the recipient shares in Commission rules for deals in this branch. "
                + "Without one, the branch uses the workspace default.";

            splitInputs.Dock = DockStyle.Top;
            splitInputs.AutoSize = true;
            splitInputs.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            splitInputs.ColumnCount = 6;
            splitInputs.RowCount = 1;
            splitInputs.BackColor = Theme.Surface;
            splitInputs.Margin = new Padding(0, 0, 0, Theme.SpaceSm);
            splitInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            splitInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            splitInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            splitInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            splitInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            splitInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));
            splitInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            lblCompany.AutoSize = true;
            lblCompany.Text = "Company %";
            lblCompany.Font = Theme.SmallBold;
            lblCompany.ForeColor = Theme.TextMuted;
            lblCompany.Margin = new Padding(0, 6, Theme.SpaceXs, 0);
            lblCompany.UseMnemonic = false;

            ConfigurePercent(nudCompany, "nudCompany", "Company share percent");

            lblBranchShare.AutoSize = true;
            lblBranchShare.Text = "Branch %";
            lblBranchShare.Font = Theme.SmallBold;
            lblBranchShare.ForeColor = Theme.TextMuted;
            lblBranchShare.Margin = new Padding(Theme.SpaceMd, 6, Theme.SpaceXs, 0);
            lblBranchShare.UseMnemonic = false;

            ConfigurePercent(nudBranchShare, "nudBranchShare", "Branch Manager share percent");

            lblAgentShare.AutoSize = true;
            lblAgentShare.Text = "Agent %";
            lblAgentShare.Font = Theme.SmallBold;
            lblAgentShare.ForeColor = Theme.TextMuted;
            lblAgentShare.Margin = new Padding(Theme.SpaceMd, 6, Theme.SpaceXs, 0);
            lblAgentShare.UseMnemonic = false;

            ConfigurePercent(nudAgentShare, "nudAgentShare", "Agent share percent");

            splitInputs.Controls.Add(lblCompany, 0, 0);
            splitInputs.Controls.Add(nudCompany, 1, 0);
            splitInputs.Controls.Add(lblBranchShare, 2, 0);
            splitInputs.Controls.Add(nudBranchShare, 3, 0);
            splitInputs.Controls.Add(lblAgentShare, 4, 0);
            splitInputs.Controls.Add(nudAgentShare, 5, 0);

            var splitFooter = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                BackColor = Theme.Surface,
                Margin = Padding.Empty
            };

            btnSaveSplit.Text = "Save split";
            btnSaveSplit.Kind = ButtonKind.Primary;
            btnSaveSplit.Width = 104;
            btnSaveSplit.Margin = new Padding(0, 0, Theme.SpaceMd, 0);
            btnSaveSplit.Name = "btnSaveSplit";

            lblSplitTotal.AutoSize = true;
            lblSplitTotal.Font = Theme.SmallBold;
            lblSplitTotal.ForeColor = Theme.TextMuted;
            lblSplitTotal.Margin = new Padding(0, 7, 0, 0);
            lblSplitTotal.Text = "Total: 100%";
            lblSplitTotal.UseMnemonic = false;

            splitFooter.Controls.Add(btnSaveSplit);
            splitFooter.Controls.Add(lblSplitTotal);

            splitLayout.Controls.Add(lblSplitNote, 0, 0);
            splitLayout.Controls.Add(splitInputs, 0, 1);
            splitLayout.Controls.Add(splitFooter, 0, 2);
            splitCard.Content.Controls.Add(splitLayout);

            // agentsCard
            agentsCard.Dock = DockStyle.Fill;
            agentsCard.Title = "Branch agents & manager";
            agentsCard.Margin = new Padding(0, 0, 0, Theme.SpaceMd);
            agentsCard.Content.Padding = new Padding(0, Theme.SpaceSm, 0, 0);
            ConfigureGrid(gridAgents, "gridAgents", "Branch agents and manager");
            agentsCard.Content.Controls.Add(gridAgents);

            // parcelsCard
            parcelsCard.Dock = DockStyle.Fill;
            parcelsCard.Title = "Branch parcels";
            parcelsCard.Margin = Padding.Empty;
            parcelsCard.Content.Padding = new Padding(0, Theme.SpaceSm, 0, 0);
            ConfigureGrid(gridParcels, "gridParcels", "Branch parcels");
            parcelsCard.Content.Controls.Add(gridParcels);

            detailStack.Controls.Add(summarySection, 0, 0);
            detailStack.Controls.Add(splitCard, 0, 1);
            detailStack.Controls.Add(agentsCard, 0, 2);
            detailStack.Controls.Add(parcelsCard, 0, 3);
            detailScroll.Controls.Add(detailStack);

            workspace.Controls.Add(listCard, 0, 0);
            workspace.Controls.Add(detailScroll, 1, 0);

            lblStatus.Dock = DockStyle.Fill;
            lblStatus.Font = Theme.Small;
            lblStatus.ForeColor = Theme.TextMuted;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.UseMnemonic = false;
            lblStatus.Text = string.Empty;

            root.Controls.Add(headerCard, 0, 0);
            root.Controls.Add(workspace, 0, 1);
            root.Controls.Add(lblStatus, 0, 2);

            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            BackColor = Theme.Canvas;
            Controls.Add(root);
            Name = "BranchesView";
            Size = new Size(1100, 700);

            ((System.ComponentModel.ISupportInitialize)gridBranches).EndInit();
            ((System.ComponentModel.ISupportInitialize)gridAgents).EndInit();
            ((System.ComponentModel.ISupportInitialize)gridParcels).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudCompany).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudBranchShare).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudAgentShare).EndInit();
            splitInputs.ResumeLayout(false);
            splitLayout.ResumeLayout(false);
            detailStack.ResumeLayout(false);
            detailScroll.ResumeLayout(false);
            workspace.ResumeLayout(false);
            searchRow.ResumeLayout(false);
            headerActions.ResumeLayout(false);
            headerBody.ResumeLayout(false);
            root.ResumeLayout(false);
            ResumeLayout(false);
        }

        private static void ConfigureGrid(DataGridView grid, string name, string accessibleName)
        {
            grid.Name = name;
            grid.AccessibleName = accessibleName;
            grid.Dock = DockStyle.Fill;
            Theme.StyleGrid(grid);
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private static void ConfigurePercent(NumericUpDown input, string name, string accessibleName)
        {
            input.Name = name;
            input.AccessibleName = accessibleName;
            input.Dock = DockStyle.Fill;
            input.DecimalPlaces = 2;
            input.Minimum = 0;
            input.Maximum = 100;
            input.Increment = 5;
            input.Font = Theme.Body;
            input.Margin = new Padding(0, 2, 0, 0);
        }
    }
}
