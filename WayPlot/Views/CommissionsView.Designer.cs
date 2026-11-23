#nullable disable
namespace WayPlot.Views
{
    partial class CommissionsView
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
            tiles = new TableLayoutPanel();
            tilePending = new WayPlot.UI.SummaryTile();
            tileCurrent = new WayPlot.UI.SummaryTile();
            tilePaid = new WayPlot.UI.SummaryTile();
            recipientGrid = new WayPlot.UI.BentoGrid();
            figuresCard = new WayPlot.UI.Card();
            figuresBody = new TableLayoutPanel();
            detailSection = new WayPlot.UI.DetailSection();
            detailTiles = new TableLayoutPanel();
            tileDetailCurrent = new WayPlot.UI.SummaryTile();
            tileDetailPending = new WayPlot.UI.SummaryTile();
            payoutActions = new FlowLayoutPanel();
            screen = new WayPlot.UI.ListScreenLayout();

            btnRules = new Button();
            btnCompanyProfile = new Button();
            btnApprove = new Button();
            btnMarkPaid = new Button();

            colPayout = new DataGridViewTextBoxColumn();
            colContact = new DataGridViewTextBoxColumn();
            colParcel = new DataGridViewTextBoxColumn();
            colAmount = new DataGridViewTextBoxColumn();
            colStatus = new DataGridViewTextBoxColumn();
            colCreated = new DataGridViewTextBoxColumn();
            colPaid = new DataGridViewTextBoxColumn();

            actionToolTip = new ToolTip(components);

            root.SuspendLayout();
            tiles.SuspendLayout();
            figuresCard.SuspendLayout();
            figuresBody.SuspendLayout();
            detailTiles.SuspendLayout();
            payoutActions.SuspendLayout();
            SuspendLayout();

            // ------------------------------------------------------------------ root
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(tiles, 0, 0);
            root.Controls.Add(recipientGrid, 0, 1);
            root.Controls.Add(figuresCard, 0, 2);
            root.Controls.Add(screen, 0, 3);
            root.Dock = DockStyle.Fill;
            root.Name = "root";
            root.Padding = new Padding(WayPlot.UI.Theme.SpaceMd);
            root.RowCount = 4;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            // ----------------------------------------------------------------- tiles
            tiles.ColumnCount = 3;
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tiles.Controls.Add(tilePending, 0, 0);
            tiles.Controls.Add(tileCurrent, 1, 0);
            tiles.Controls.Add(tilePaid, 2, 0);
            tiles.Dock = DockStyle.Top;
            tiles.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceSm);
            tiles.Name = "tiles";
            tiles.RowCount = 1;
            tiles.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            tilePending.Dock = DockStyle.Fill;
            tilePending.Label = "Pending";
            tilePending.Name = "tilePending";
            tilePending.Value = "₱0.00";
            tilePending.Secondary = "0 payouts";
            tilePending.MaximumSize = new Size(0, LogicalToDeviceUnits(96));
            tileCurrent.Dock = DockStyle.Fill;
            tileCurrent.Label = "Current";
            tileCurrent.Name = "tileCurrent";
            tileCurrent.Value = "₱0.00";
            tileCurrent.Secondary = "Approved + Paid";
            tileCurrent.MaximumSize = new Size(0, LogicalToDeviceUnits(96));
            tilePaid.Dock = DockStyle.Fill;
            tilePaid.Label = "Paid";
            tilePaid.Name = "tilePaid";
            tilePaid.Value = "₱0.00";
            tilePaid.Secondary = "Paid payouts";
            tilePaid.MaximumSize = new Size(0, LogicalToDeviceUnits(96));

            // -------------------------------------------------------- recipient cards
            recipientGrid.AutoSize = true;
            recipientGrid.Dock = DockStyle.Top;
            recipientGrid.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceSm);
            recipientGrid.Name = "recipientGrid";

            // ----------------------------------------------------------- figures card
            figuresCard.Controls.Add(figuresBody);
            figuresCard.Dock = DockStyle.Top;
            figuresCard.Name = "figuresCard";
            figuresCard.Title = "Selected recipient";

            figuresBody.ColumnCount = 1;
            figuresBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            figuresBody.Controls.Add(detailSection, 0, 0);
            figuresBody.Controls.Add(detailTiles, 0, 1);
            figuresBody.Controls.Add(payoutActions, 0, 2);
            figuresBody.Dock = DockStyle.Fill;
            figuresBody.Name = "figuresBody";
            figuresBody.RowCount = 3;
            figuresBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            figuresBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            figuresBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            detailSection.AutoSize = true;
            detailSection.Dock = DockStyle.Top;
            detailSection.Heading = "Summary";
            detailSection.Name = "detailSection";

            detailTiles.ColumnCount = 2;
            detailTiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            detailTiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            detailTiles.Controls.Add(tileDetailCurrent, 0, 0);
            detailTiles.Controls.Add(tileDetailPending, 1, 0);
            detailTiles.Dock = DockStyle.Top;
            detailTiles.Margin = new Padding(0, WayPlot.UI.Theme.SpaceSm, 0, 0);
            detailTiles.Name = "detailTiles";
            detailTiles.RowCount = 1;
            detailTiles.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            tileDetailCurrent.Dock = DockStyle.Fill;
            tileDetailCurrent.Label = "Current commission";
            tileDetailCurrent.Name = "tileDetailCurrent";
            tileDetailCurrent.Value = "₱0.00";
            tileDetailCurrent.MaximumSize = new Size(0, LogicalToDeviceUnits(96));
            tileDetailPending.Dock = DockStyle.Fill;
            tileDetailPending.Label = "Pending commission";
            tileDetailPending.Name = "tileDetailPending";
            tileDetailPending.Value = "₱0.00";
            tileDetailPending.MaximumSize = new Size(0, LogicalToDeviceUnits(96));

            payoutActions.AutoSize = true;
            payoutActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            payoutActions.Controls.Add(btnApprove);
            payoutActions.Controls.Add(btnMarkPaid);
            payoutActions.Dock = DockStyle.Top;
            payoutActions.FlowDirection = FlowDirection.RightToLeft;
            payoutActions.Margin = new Padding(0, WayPlot.UI.Theme.SpaceSm, 0, 0);
            payoutActions.Name = "payoutActions";
            payoutActions.WrapContents = true;

            // --------------------------------------------------------------- the list
            screen.Dock = DockStyle.Fill;
            screen.Name = "screen";
            screen.ErrorRetry = null;

            screen.ActionsPanel.Controls.Add(btnRules);
            screen.ActionsPanel.Controls.Add(btnCompanyProfile);

            btnRules.Name = "btnRules";
            btnRules.Text = "Commission rules";
            btnRules.UseMnemonic = false;
            btnCompanyProfile.Name = "btnCompanyProfile";
            btnCompanyProfile.Text = "Company profile";
            btnCompanyProfile.UseMnemonic = false;
            btnApprove.Name = "btnApprove";
            btnApprove.Text = "Approve";
            btnApprove.UseMnemonic = false;
            btnMarkPaid.Name = "btnMarkPaid";
            btnMarkPaid.Text = "Mark Paid";
            btnMarkPaid.UseMnemonic = false;

            screen.Grid.AllowUserToAddRows = false;
            screen.Grid.AllowUserToDeleteRows = false;
            screen.Grid.AutoGenerateColumns = false;
            screen.Grid.Columns.AddRange(new DataGridViewColumn[]
            {
                colPayout, colContact, colParcel, colAmount, colStatus, colCreated, colPaid
            });
            colPayout.DataPropertyName = "Kind";
            colPayout.HeaderText = "Payout";
            colPayout.Name = "colPayout";
            colContact.DataPropertyName = "ContactName";
            colContact.HeaderText = "Contact";
            colContact.Name = "colContact";
            colParcel.DataPropertyName = "ParcelLabel";
            colParcel.HeaderText = "Parcel";
            colParcel.Name = "colParcel";
            colAmount.DataPropertyName = "Amount";
            colAmount.HeaderText = "Amount";
            colAmount.Name = "colAmount";
            colStatus.DataPropertyName = "Status";
            colStatus.HeaderText = "Status";
            colStatus.Name = "colStatus";
            colCreated.DataPropertyName = "CreatedAtUtc";
            colCreated.HeaderText = "Created";
            colCreated.Name = "colCreated";
            colPaid.DataPropertyName = "PaidAtUtc";
            colPaid.HeaderText = "Paid date";
            colPaid.Name = "colPaid";

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = WayPlot.UI.Theme.Canvas;
            Name = "CommissionsView";
            Size = new Size(1375, 700);

            root.ResumeLayout(false);
            tiles.ResumeLayout(false);
            figuresCard.ResumeLayout(false);
            figuresBody.ResumeLayout(false);
            detailTiles.ResumeLayout(false);
            payoutActions.ResumeLayout(false);
            ResumeLayout(false);
        }

        private TableLayoutPanel root;
        private TableLayoutPanel tiles;
        private WayPlot.UI.SummaryTile tilePending;
        private WayPlot.UI.SummaryTile tileCurrent;
        private WayPlot.UI.SummaryTile tilePaid;
        private WayPlot.UI.BentoGrid recipientGrid;
        private WayPlot.UI.Card figuresCard;
        private TableLayoutPanel figuresBody;
        private WayPlot.UI.DetailSection detailSection;
        private TableLayoutPanel detailTiles;
        private WayPlot.UI.SummaryTile tileDetailCurrent;
        private WayPlot.UI.SummaryTile tileDetailPending;
        private FlowLayoutPanel payoutActions;
        private WayPlot.UI.ListScreenLayout screen;
        private Button btnRules;
        private Button btnCompanyProfile;
        private Button btnApprove;
        private Button btnMarkPaid;
        private DataGridViewTextBoxColumn colPayout;
        private DataGridViewTextBoxColumn colContact;
        private DataGridViewTextBoxColumn colParcel;
        private DataGridViewTextBoxColumn colAmount;
        private DataGridViewTextBoxColumn colStatus;
        private DataGridViewTextBoxColumn colCreated;
        private DataGridViewTextBoxColumn colPaid;
        private ToolTip actionToolTip;
    }
}
