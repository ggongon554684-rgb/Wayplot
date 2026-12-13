using WayPlot.domain.Entities;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Layout;

#nullable disable
namespace WayPlot.Views.Shared.DealsPayments
{
    partial class DealsView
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
            leftPane = new TableLayoutPanel();
            tiles = new TableLayoutPanel();
            tileOpen = new WayPlot.UI.Controls.SummaryTile();
            tileOverdue = new WayPlot.UI.Controls.SummaryTile();
            tilePaid = new WayPlot.UI.Controls.SummaryTile();
            screen = new WayPlot.UI.Layout.ListScreenLayout();
            detailCard = new WayPlot.UI.Controls.Card();
            detailBody = new TableLayoutPanel();
            detailSection = new WayPlot.UI.Controls.DetailSection();
            detailTiles = new TableLayoutPanel();
            tileBalance = new WayPlot.UI.Controls.SummaryTile();
            tileNext = new WayPlot.UI.Controls.SummaryTile();
            paymentHeader = new TableLayoutPanel();
            lblPayments = new Label();
            paymentActions = new FlowLayoutPanel();
            paymentGrid = new DataGridView();
            lblPaymentSummary = new Label();
            detailHost = new Panel();

            btnRequestClosed = new Button();
            btnConfirmClosed = new Button();
            btnReturnRequest = new Button();
            btnCancelDeal = new Button();
            btnDefaultDeal = new Button();
            btnRecordPayment = new Button();
            btnLandownerPayouts = new Button();
            btnDocuments = new Button();
            btnStatementOfAccount = new Button();
            btnConfirmPayment = new Button();
            btnReturnPayment = new Button();

            colContact = new DataGridViewTextBoxColumn();
            colParcel = new DataGridViewTextBoxColumn();
            colPrice = new DataGridViewTextBoxColumn();
            colDownPayment = new DataGridViewTextBoxColumn();
            colReservationDue = new DataGridViewTextBoxColumn();
            colRemaining = new DataGridViewTextBoxColumn();
            colStatus = new DataGridViewTextBoxColumn();
            colCreated = new DataGridViewTextBoxColumn();
            colPaymentDate = new DataGridViewTextBoxColumn();
            colReceipt = new DataGridViewTextBoxColumn();
            colAmount = new DataGridViewTextBoxColumn();
            colMethod = new DataGridViewTextBoxColumn();
            colPaymentStatus = new DataGridViewTextBoxColumn();
            colReviewNote = new DataGridViewTextBoxColumn();

            actionToolTip = new ToolTip(components);

            // ---------------------------------------------------------------- root
            root.ColumnCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(380)));
            root.Controls.Add(leftPane, 0, 0);
            root.Controls.Add(detailCard, 1, 0);
            root.Dock = DockStyle.Fill;
            root.Name = "root";
            root.Padding = new Padding(WayPlot.UI.Theme.SpaceMd);
            root.RowCount = 1;
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            // ------------------------------------------------------------- left pane
            leftPane.ColumnCount = 1;
            leftPane.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            leftPane.Controls.Add(tiles, 0, 0);
            leftPane.Controls.Add(screen, 0, 1);
            leftPane.Dock = DockStyle.Fill;
            leftPane.Name = "leftPane";
            leftPane.RowCount = 2;
            leftPane.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftPane.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            tiles.ColumnCount = 3;
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tiles.Controls.Add(tileOpen, 0, 0);
            tiles.Controls.Add(tileOverdue, 1, 0);
            tiles.Controls.Add(tilePaid, 2, 0);
            tiles.Dock = DockStyle.Top;
            tiles.Margin = new Padding(0, 0, 0, WayPlot.UI.Theme.SpaceSm);
            tiles.Name = "tiles";
            tiles.RowCount = 1;
            tiles.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            tileOpen.Dock = DockStyle.Fill;
            tileOpen.Label = "Open";
            tileOpen.Name = "tileOpen";
            tileOpen.Value = "0";
            tileOverdue.Dock = DockStyle.Fill;
            tileOverdue.Label = "Overdue";
            tileOverdue.Name = "tileOverdue";
            tileOverdue.Value = "0";
            tilePaid.Dock = DockStyle.Fill;
            tilePaid.Label = "Fully paid";
            tilePaid.Name = "tilePaid";
            tilePaid.Value = "0";

            screen.Dock = DockStyle.Fill;
            screen.Name = "screen";
            screen.ErrorRetry = null;

            // ------------------------------------------------------------ detail card
            // The Card's own Content panel is docked over anything added to the Card directly, so
            // the detail body belongs inside Content or the whole right-hand pane stays hidden.
            detailCard.Content.Controls.Add(detailBody);
            detailCard.Dock = DockStyle.Fill;
            detailCard.Name = "detailCard";
            detailCard.Title = "Deal details";

            detailBody.ColumnCount = 1;
            detailBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailBody.Controls.Add(detailSection, 0, 0);
            detailBody.Controls.Add(detailTiles, 0, 1);
            detailBody.Controls.Add(paymentHeader, 0, 2);
            detailBody.Controls.Add(paymentGrid, 0, 3);
            detailBody.Controls.Add(lblPaymentSummary, 0, 4);
            detailBody.Controls.Add(detailHost, 0, 5);
            detailBody.Dock = DockStyle.Fill;
            detailBody.Name = "detailBody";
            detailBody.RowCount = 6;
            detailBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            detailBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            detailSection.AutoSize = true;
            detailSection.Dock = DockStyle.Top;
            detailSection.Heading = "Summary";
            detailSection.Name = "detailSection";

            // One column: the detail pane is 380 px wide, so two 180 px tiles wrap the balance.
            detailTiles.ColumnCount = 1;
            detailTiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            detailTiles.Controls.Add(tileBalance, 0, 0);
            detailTiles.Controls.Add(tileNext, 0, 1);
            // AutoSize is required: a Dock=Top panel inside an AutoSize row keeps its default
            // 100 px height otherwise, so the second tile drew underneath the Payments block.
            detailTiles.AutoSize = true;
            detailTiles.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            detailTiles.Dock = DockStyle.Top;
            detailTiles.Name = "detailTiles";
            detailTiles.RowCount = 2;
            detailTiles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailTiles.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            tileBalance.Dock = DockStyle.Fill;
            tileBalance.Label = "Balance";
            tileBalance.Name = "tileBalance";
            // The detail pane is 380 px wide: a 24 pt amount wraps here, 20 pt fits.
            tileBalance.ValueFont = WayPlot.UI.Theme.Title;
            tileBalance.Value = "₱0.00";
            tileNext.Dock = DockStyle.Fill;
            tileNext.Label = "Next due";
            tileNext.Name = "tileNext";
            tileNext.ValueFont = WayPlot.UI.Theme.Title;
            tileNext.Value = "None";

            paymentHeader.ColumnCount = 2;
            paymentHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            paymentHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            paymentHeader.Controls.Add(lblPayments, 0, 0);
            paymentHeader.Controls.Add(paymentActions, 1, 0);
            paymentHeader.AutoSize = true;
            paymentHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            paymentHeader.Dock = DockStyle.Top;
            paymentHeader.Name = "paymentHeader";
            paymentHeader.RowCount = 1;
            paymentHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            lblPayments.AutoSize = true;
            lblPayments.Dock = DockStyle.Fill;
            lblPayments.Name = "lblPayments";
            lblPayments.Text = "Payments";
            lblPayments.UseMnemonic = false;

            paymentActions.AutoSize = true;
            paymentActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            paymentActions.Controls.Add(btnConfirmPayment);
            paymentActions.Controls.Add(btnReturnPayment);
            paymentActions.Dock = DockStyle.Fill;
            paymentActions.FlowDirection = FlowDirection.RightToLeft;
            paymentActions.Name = "paymentActions";
            paymentActions.WrapContents = true;

            paymentGrid.AllowUserToAddRows = false;
            paymentGrid.AllowUserToDeleteRows = false;
            paymentGrid.AutoGenerateColumns = false;
            paymentGrid.Columns.AddRange(new DataGridViewColumn[]
            {
                colPaymentDate, colReceipt, colAmount, colMethod, colPaymentStatus, colReviewNote
            });
            paymentGrid.Dock = DockStyle.Fill;
            paymentGrid.Name = "paymentGrid";
            paymentGrid.ReadOnly = true;
            colPaymentDate.DataPropertyName = "PaidAtUtc";
            colPaymentDate.HeaderText = "Date";
            colPaymentDate.Name = "colPaymentDate";
            colReceipt.DataPropertyName = "ReceiptNo";
            colReceipt.HeaderText = "Receipt";
            colReceipt.Name = "colReceipt";
            colAmount.DataPropertyName = "Amount";
            colAmount.HeaderText = "Amount";
            colAmount.Name = "colAmount";
            colMethod.DataPropertyName = "Method";
            colMethod.HeaderText = "Method";
            colMethod.Name = "colMethod";
            colPaymentStatus.DataPropertyName = "Status";
            colPaymentStatus.HeaderText = "Status";
            colPaymentStatus.Name = "colPaymentStatus";
            colReviewNote.DataPropertyName = "ReviewNote";
            colReviewNote.HeaderText = "Review note";
            colReviewNote.Name = "colReviewNote";

            lblPaymentSummary.AutoSize = true;
            lblPaymentSummary.Dock = DockStyle.Top;
            lblPaymentSummary.Name = "lblPaymentSummary";
            lblPaymentSummary.Text = "Select a deal to see its payments.";
            lblPaymentSummary.UseMnemonic = false;

            detailHost.AutoSize = true;
            detailHost.Dock = DockStyle.Top;
            detailHost.Name = "detailHost";

            // --------------------------------------------------------------- buttons
            screen.ActionsPanel.Controls.Add(btnRequestClosed);
            screen.ActionsPanel.Controls.Add(btnConfirmClosed);
            screen.ActionsPanel.Controls.Add(btnReturnRequest);
            screen.ActionsPanel.Controls.Add(btnCancelDeal);
            screen.ActionsPanel.Controls.Add(btnDefaultDeal);
            screen.ActionsPanel.Controls.Add(btnRecordPayment);
            screen.ActionsPanel.Controls.Add(btnLandownerPayouts);
            screen.ActionsPanel.Controls.Add(btnDocuments);
            screen.ActionsPanel.Controls.Add(btnStatementOfAccount);

            btnRequestClosed.Name = "btnRequestClosed";
            btnRequestClosed.Text = "Request Closed";
            btnRequestClosed.UseMnemonic = false;
            btnConfirmClosed.Name = "btnConfirmClosed";
            btnConfirmClosed.Text = "Confirm Closed";
            btnConfirmClosed.UseMnemonic = false;
            btnReturnRequest.Name = "btnReturnRequest";
            btnReturnRequest.Text = "Return request";
            btnReturnRequest.UseMnemonic = false;
            btnCancelDeal.Name = "btnCancelDeal";
            btnCancelDeal.Text = "Cancel deal";
            btnCancelDeal.UseMnemonic = false;
            btnDefaultDeal.Name = "btnDefaultDeal";
            btnDefaultDeal.Text = "Default deal";
            btnDefaultDeal.UseMnemonic = false;
            btnRecordPayment.Name = "btnRecordPayment";
            btnRecordPayment.Text = "Record payment";
            btnRecordPayment.UseMnemonic = false;
            btnLandownerPayouts.Name = "btnLandownerPayouts";
            btnLandownerPayouts.Text = "Landowner payouts";
            btnLandownerPayouts.UseMnemonic = false;
            btnDocuments.Name = "btnDocuments";
            btnDocuments.Text = "Documents";
            btnDocuments.UseMnemonic = false;
            btnStatementOfAccount.Name = "btnStatementOfAccount";
            btnStatementOfAccount.Text = "Statement of account";
            btnStatementOfAccount.UseMnemonic = false;
            btnConfirmPayment.Name = "btnConfirmPayment";
            btnConfirmPayment.Text = "Confirm payment";
            btnConfirmPayment.UseMnemonic = false;
            btnReturnPayment.Name = "btnReturnPayment";
            btnReturnPayment.Text = "Return payment";
            btnReturnPayment.UseMnemonic = false;

            // ------------------------------------------------------------ deals grid
            screen.Grid.AllowUserToAddRows = false;
            screen.Grid.AllowUserToDeleteRows = false;
            screen.Grid.AutoGenerateColumns = false;
            screen.Grid.Columns.AddRange(new DataGridViewColumn[]
            {
                colContact, colParcel, colPrice, colDownPayment, colReservationDue,
                colRemaining, colStatus, colCreated
            });
            colContact.DataPropertyName = "ContactName";
            colContact.HeaderText = "Contact";
            colContact.Name = "colContact";
            colParcel.DataPropertyName = "ParcelLabel";
            colParcel.HeaderText = "Parcel";
            colParcel.Name = "colParcel";
            colPrice.DataPropertyName = "Price";
            colPrice.HeaderText = "Deal price";
            colPrice.Name = "colPrice";
            colDownPayment.DataPropertyName = "DownPayment";
            colDownPayment.HeaderText = "Down payment";
            colDownPayment.Name = "colDownPayment";
            colReservationDue.DataPropertyName = "ReservationFeeDue";
            colReservationDue.HeaderText = "Reservation due";
            colReservationDue.Name = "colReservationDue";
            colRemaining.DataPropertyName = "RemainingBalance";
            colRemaining.HeaderText = "Remaining balance";
            colRemaining.Name = "colRemaining";
            colStatus.DataPropertyName = "Status";
            colStatus.HeaderText = "Status";
            colStatus.Name = "colStatus";
            colCreated.DataPropertyName = "CreatedAtUtc";
            colCreated.HeaderText = "Created";
            colCreated.Name = "colCreated";

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = WayPlot.UI.Theme.Canvas;
            Name = "DealsView";
            Size = new Size(1100, 560);
        }

        private TableLayoutPanel root;
        private TableLayoutPanel leftPane;
        private TableLayoutPanel tiles;
        private WayPlot.UI.Controls.SummaryTile tileOpen;
        private WayPlot.UI.Controls.SummaryTile tileOverdue;
        private WayPlot.UI.Controls.SummaryTile tilePaid;
        private WayPlot.UI.Layout.ListScreenLayout screen;
        private WayPlot.UI.Controls.Card detailCard;
        private TableLayoutPanel detailBody;
        private WayPlot.UI.Controls.DetailSection detailSection;
        private TableLayoutPanel detailTiles;
        private WayPlot.UI.Controls.SummaryTile tileBalance;
        private WayPlot.UI.Controls.SummaryTile tileNext;
        private TableLayoutPanel paymentHeader;
        private Label lblPayments;
        private FlowLayoutPanel paymentActions;
        private DataGridView paymentGrid;
        private Label lblPaymentSummary;
        private Panel detailHost;
        private Button btnRequestClosed;
        private Button btnConfirmClosed;
        private Button btnReturnRequest;
        private Button btnCancelDeal;
        private Button btnDefaultDeal;
        private Button btnRecordPayment;
        private Button btnLandownerPayouts;
        private Button btnDocuments;
        private Button btnStatementOfAccount;
        private Button btnConfirmPayment;
        private Button btnReturnPayment;
        private DataGridViewTextBoxColumn colContact;
        private DataGridViewTextBoxColumn colParcel;
        private DataGridViewTextBoxColumn colPrice;
        private DataGridViewTextBoxColumn colDownPayment;
        private DataGridViewTextBoxColumn colReservationDue;
        private DataGridViewTextBoxColumn colRemaining;
        private DataGridViewTextBoxColumn colStatus;
        private DataGridViewTextBoxColumn colCreated;
        private DataGridViewTextBoxColumn colPaymentDate;
        private DataGridViewTextBoxColumn colReceipt;
        private DataGridViewTextBoxColumn colAmount;
        private DataGridViewTextBoxColumn colMethod;
        private DataGridViewTextBoxColumn colPaymentStatus;
        private DataGridViewTextBoxColumn colReviewNote;
        private ToolTip actionToolTip;
    }
}
