#nullable disable
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Admin.Admin
{
    partial class AdminReviewView
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel root;
        private WayPlot.UI.Controls.Card headerCard;
        private Label lblStatus;
        private StyledButton btnRefresh;
        private TableLayoutPanel body;
        private WayPlot.UI.Controls.Card queueCard;
        private ListView listQueue;
        private ColumnHeader colItem;
        private ColumnHeader colStatus;
        private WayPlot.UI.Controls.Card detailCardHost;
        private Panel detailHost;
        private WayPlot.UI.Controls.Card actionsCard;
        private FlowLayoutPanel actions;
        private StyledButton btnConfirmClosed;
        private StyledButton btnReturnClosed;
        private StyledButton btnConfirmPayment;
        private StyledButton btnReturnPayment;
        private StyledButton btnApprove;
        private StyledButton btnMarkPaid;
        private StyledButton btnStartComplaintReview;
        private StyledButton btnAssignComplaint;
        private StyledButton btnResolveComplaint;
        private StyledButton btnViewDocuments;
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
            body = new TableLayoutPanel();
            queueCard = new WayPlot.UI.Controls.Card();
            listQueue = new ListView();
            colItem = new ColumnHeader();
            colStatus = new ColumnHeader();
            detailCardHost = new WayPlot.UI.Controls.Card();
            detailHost = new Panel();
            actionsCard = new WayPlot.UI.Controls.Card();
            actions = new FlowLayoutPanel();
            btnConfirmClosed = new StyledButton();
            btnReturnClosed = new StyledButton();
            btnConfirmPayment = new StyledButton();
            btnReturnPayment = new StyledButton();
            btnApprove = new StyledButton();
            btnMarkPaid = new StyledButton();
            btnStartComplaintReview = new StyledButton();
            btnAssignComplaint = new StyledButton();
            btnResolveComplaint = new StyledButton();
            btnViewDocuments = new StyledButton();
            actionToolTip = new ToolTip(components);
            root.SuspendLayout();
            body.SuspendLayout();
            actions.SuspendLayout();
            SuspendLayout();

            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(WayPlot.UI.Theme.SpaceLg);

            headerCard.Title = "Review queue";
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
            lblStatus.Text = "Loading review queue...";
            lblStatus.UseMnemonic = false;
            lblStatus.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            btnRefresh.Text = "Refresh";
            btnRefresh.Primary = true;
            btnRefresh.Margin = new Padding(WayPlot.UI.Theme.SpaceMd, 0, 0, 0);
            headerRow.Controls.Add(lblStatus, 0, 0);
            headerRow.Controls.Add(btnRefresh, 1, 0);
            headerCard.Content.Controls.Add(headerRow);

            body.ColumnCount = 2;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            body.RowCount = 1;
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            body.Dock = DockStyle.Fill;

            queueCard.Title = "Waiting for review";
            queueCard.Dock = DockStyle.Fill;
            queueCard.Margin = new Padding(0, 0, WayPlot.UI.Theme.SpaceMd, 0);
            listQueue.BorderStyle = BorderStyle.None;
            listQueue.Columns.AddRange(new[] { colItem, colStatus });
            listQueue.Dock = DockStyle.Fill;
            listQueue.FullRowSelect = true;
            listQueue.HideSelection = false;
            listQueue.MultiSelect = false;
            listQueue.ShowGroups = true;
            listQueue.View = View.Details;
            colItem.Text = "Review item";
            colItem.Width = 380;
            colStatus.Text = "Status";
            colStatus.Width = 160;
            queueCard.Content.Controls.Add(listQueue);

            detailCardHost.Title = "Selected item";
            detailCardHost.Dock = DockStyle.Fill;
            detailHost.Dock = DockStyle.Fill;
            detailCardHost.Content.Controls.Add(detailHost);
            body.Controls.Add(queueCard, 0, 0);
            body.Controls.Add(detailCardHost, 1, 0);

            actionsCard.Dock = DockStyle.Fill;
            actionsCard.Margin = new Padding(0, WayPlot.UI.Theme.SpaceMd, 0, 0);
            actions.Dock = DockStyle.Fill;
            actions.AutoSize = true;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = true;
            foreach (var button in new[] { btnConfirmClosed, btnReturnClosed, btnConfirmPayment,
                         btnReturnPayment, btnApprove, btnMarkPaid, btnStartComplaintReview,
                         btnAssignComplaint, btnResolveComplaint, btnViewDocuments })
            {
                button.Margin = new Padding(WayPlot.UI.Theme.SpaceSm, 0, 0, 0);
                actions.Controls.Add(button);
            }
            btnConfirmClosed.Text = "Confirm Closed";
            btnReturnClosed.Text = "Return request";
            btnConfirmPayment.Text = "Confirm payment";
            btnReturnPayment.Text = "Return payment";
            btnApprove.Text = "Approve payout";
            btnMarkPaid.Text = "Mark Paid";
            btnStartComplaintReview.Text = "Start review";
            btnAssignComplaint.Text = "Assign complaint";
            btnResolveComplaint.Text = "Resolve complaint";
            btnViewDocuments.Text = "Documents";
            actionsCard.Content.Controls.Add(actions);

            root.Controls.Add(headerCard, 0, 0);
            root.Controls.Add(body, 0, 1);
            root.Controls.Add(actionsCard, 0, 2);
            Controls.Add(root);
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Name = "AdminReviewView";
            Size = new System.Drawing.Size(1100, 700);
            root.ResumeLayout(false);
            body.ResumeLayout(false);
            actions.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}
