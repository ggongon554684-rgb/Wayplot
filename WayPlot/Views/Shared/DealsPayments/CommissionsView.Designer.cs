using WayPlot.domain.Entities;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;

#nullable disable
namespace WayPlot.Views.Shared.DealsPayments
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
            tilePending = new WayPlot.UI.Controls.SummaryTile();
            tilePaid = new WayPlot.UI.Controls.SummaryTile();
            recipientGrid = new WayPlot.UI.Controls.BentoGrid();
            detailSection = new WayPlot.UI.Controls.DetailSection();
            screen = new WayPlot.UI.Layout.ListScreenLayout();

            btnRules = new Button();
            btnCompanyProfile = new Button();

            colPayout = new DataGridViewTextBoxColumn();
            colContact = new DataGridViewTextBoxColumn();
            colParcel = new DataGridViewTextBoxColumn();
            colAmount = new DataGridViewTextBoxColumn();
            colStatus = new DataGridViewTextBoxColumn();
            colCreated = new DataGridViewTextBoxColumn();
            colPaid = new DataGridViewTextBoxColumn();
            colAction = new DataGridViewTextBoxColumn();

            actionToolTip = new ToolTip(components);

            root.SuspendLayout();
            tiles.SuspendLayout();
            SuspendLayout();

            // ------------------------------------------------------------------ root
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.Controls.Add(tiles, 0, 0);
            root.Controls.Add(recipientGrid, 0, 1);
            root.Controls.Add(detailSection, 0, 2);
            root.Controls.Add(screen, 0, 3);
            root.Dock = DockStyle.Fill;
            root.Name = "root";
            root.Padding = new Padding(WayPlot.UI.Theme.SpaceLg);
            root.RowCount = 4;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            // ----------------------------------------------------------------- tiles
            tiles.ColumnCount = 2;
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tiles.Controls.Add(tilePending, 0, 0);
            tiles.Controls.Add(tilePaid, 1, 0);
            tiles.Dock = DockStyle.Top;
            tiles.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceSm);
            tiles.Name = "tiles";
            tiles.RowCount = 1;
            tiles.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            tilePending.Dock = DockStyle.Fill;
            tilePending.Label = "Pending";
            tilePending.Name = "tilePending";
            tilePending.Value = "₱0.00";
            tilePending.Secondary = "0 pending";
            tilePaid.Dock = DockStyle.Fill;
            tilePaid.Label = "Paid";
            tilePaid.Name = "tilePaid";
            tilePaid.Value = "₱0.00";
            tilePaid.Secondary = "0 paid";

            // -------------------------------------------------------- recipient cards
            recipientGrid.AutoSize = true;
            recipientGrid.Dock = DockStyle.Top;
            recipientGrid.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceSm);
            recipientGrid.Name = "recipientGrid";

            // ------------------------------------------------- selected recipient card
            detailSection.AutoSize = true;
            detailSection.Dock = DockStyle.Top;
            detailSection.Heading = "Selected recipient";
            detailSection.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceSm);
            detailSection.Name = "detailSection";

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

            screen.Grid.AllowUserToAddRows = false;
            screen.Grid.AllowUserToDeleteRows = false;
            screen.Grid.AutoGenerateColumns = false;
            screen.Grid.Columns.AddRange(new DataGridViewColumn[]
            {
                colPayout, colContact, colParcel, colAmount, colStatus, colCreated, colPaid, colAction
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
            colAction.HeaderText = "Action";
            colAction.Name = "colAction";
            colAction.SortMode = DataGridViewColumnSortMode.NotSortable;
            colAction.ReadOnly = true;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = WayPlot.UI.Theme.Canvas;
            Name = "CommissionsView";
            Size = new Size(1375, 700);
            // The shell's content panel scrolls instead of clipping this screen at the 700px window:
            // the two fixed-height bands above the grid need their room before the grid gets any.
            MinimumSize = new Size(0, 700);

            root.ResumeLayout(false);
            tiles.ResumeLayout(false);
            ResumeLayout(false);
        }

        private TableLayoutPanel root;
        private TableLayoutPanel tiles;
        private WayPlot.UI.Controls.SummaryTile tilePending;
        private WayPlot.UI.Controls.SummaryTile tilePaid;
        private WayPlot.UI.Controls.BentoGrid recipientGrid;
        private WayPlot.UI.Controls.DetailSection detailSection;
        private WayPlot.UI.Layout.ListScreenLayout screen;
        private Button btnRules;
        private Button btnCompanyProfile;
        private DataGridViewTextBoxColumn colPayout;
        private DataGridViewTextBoxColumn colContact;
        private DataGridViewTextBoxColumn colParcel;
        private DataGridViewTextBoxColumn colAmount;
        private DataGridViewTextBoxColumn colStatus;
        private DataGridViewTextBoxColumn colCreated;
        private DataGridViewTextBoxColumn colPaid;
        private DataGridViewTextBoxColumn colAction;
        private ToolTip actionToolTip;
    }
}
