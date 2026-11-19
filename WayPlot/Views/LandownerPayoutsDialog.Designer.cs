#nullable disable
namespace WayPlot.Views
{
    partial class LandownerPayoutsDialog
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            layout = new TableLayoutPanel();
            lblTitle = new Label();
            lblDeal = new Label();
            lblOwner = new Label();
            lblSummary = new Label();
            listPayouts = new ListView();
            colOwner = new ColumnHeader();
            colDate = new ColumnHeader();
            colAmount = new ColumnHeader();
            colReference = new ColumnHeader();
            colRecordedBy = new ColumnHeader();
            lblStatus = new Label();
            buttons = new FlowLayoutPanel();
            btnRecordPayout = new Button();
            btnClose = new Button();
            actionToolTip = new ToolTip(components);
            layout.SuspendLayout();
            buttons.SuspendLayout();
            SuspendLayout();
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(lblDeal, 0, 1);
            layout.Controls.Add(lblOwner, 0, 2);
            layout.Controls.Add(lblSummary, 0, 3);
            layout.Controls.Add(listPayouts, 0, 4);
            layout.Controls.Add(lblStatus, 0, 5);
            layout.Controls.Add(buttons, 0, 6);
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(24);
            layout.RowCount = 7;
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle());
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0, 0, 0, 8);
            lblTitle.Text = "Landowner payouts";
            lblTitle.UseMnemonic = false;
            lblDeal.AutoSize = true;
            lblDeal.Margin = new Padding(0, 0, 0, 4);
            lblDeal.Text = "Selected deal";
            lblDeal.UseMnemonic = false;
            lblOwner.AutoSize = true;
            lblOwner.Margin = new Padding(0, 0, 0, 8);
            lblOwner.Text = "Landowner";
            lblOwner.UseMnemonic = false;
            lblSummary.AutoSize = true;
            lblSummary.Margin = new Padding(0, 0, 0, 8);
            lblSummary.Text = "Loading payout totals...";
            lblSummary.UseMnemonic = false;
            listPayouts.BorderStyle = BorderStyle.None;
            listPayouts.Columns.AddRange(new ColumnHeader[] { colOwner, colDate, colAmount, colReference, colRecordedBy });
            listPayouts.Dock = DockStyle.Fill;
            listPayouts.FullRowSelect = true;
            listPayouts.HideSelection = false;
            listPayouts.Margin = new Padding(0);
            listPayouts.Name = "listPayouts";
            listPayouts.UseCompatibleStateImageBehavior = false;
            listPayouts.View = View.Details;
            colOwner.Text = "Landowner";
            colDate.Text = "Paid date";
            colAmount.Text = "Amount";
            colReference.Text = "Reference";
            colRecordedBy.Text = "Recorded by";
            lblStatus.AutoSize = true;
            lblStatus.Margin = new Padding(0, 8, 0, 8);
            lblStatus.Text = " ";
            lblStatus.UseMnemonic = false;
            buttons.AutoSize = true;
            buttons.Controls.Add(btnRecordPayout);
            buttons.Controls.Add(btnClose);
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Margin = new Padding(0);
            btnRecordPayout.AutoSize = true;
            btnRecordPayout.Margin = new Padding(8, 0, 0, 0);
            btnRecordPayout.Text = "Record payout";
            btnRecordPayout.UseVisualStyleBackColor = false;
            btnClose.AutoSize = true;
            btnClose.DialogResult = DialogResult.Cancel;
            btnClose.Margin = new Padding(0);
            btnClose.Text = "Close";
            btnClose.UseVisualStyleBackColor = false;
            AcceptButton = btnRecordPayout;
            CancelButton = btnClose;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(900, 560);
            Controls.Add(layout);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = true;
            Name = "LandownerPayoutsDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Landowner payouts";
            layout.ResumeLayout(false);
            layout.PerformLayout();
            buttons.ResumeLayout(false);
            buttons.PerformLayout();
            ResumeLayout(false);
        }

        private TableLayoutPanel layout;
        private Label lblTitle;
        private Label lblDeal;
        private Label lblOwner;
        private Label lblSummary;
        private ListView listPayouts;
        private ColumnHeader colOwner;
        private ColumnHeader colDate;
        private ColumnHeader colAmount;
        private ColumnHeader colReference;
        private ColumnHeader colRecordedBy;
        private Label lblStatus;
        private FlowLayoutPanel buttons;
        private Button btnRecordPayout;
        private Button btnClose;
        private ToolTip actionToolTip;
    }
}
