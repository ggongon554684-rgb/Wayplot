#nullable disable
namespace WayPlot.Views
{
    partial class RecordLandownerPayoutDialog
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
            layout = new TableLayoutPanel();
            lblTitle = new Label();
            lblDeal = new Label();
            lblOwner = new Label();
            lblRemaining = new Label();
            lblPaidDate = new Label();
            dtpPaidDate = new DateTimePicker();
            lblAmount = new Label();
            nudAmount = new NumericUpDown();
            lblReference = new Label();
            txtReference = new TextBox();
            lblError = new Label();
            buttons = new FlowLayoutPanel();
            btnSave = new Button();
            btnCancel = new Button();
            layout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudAmount).BeginInit();
            buttons.SuspendLayout();
            SuspendLayout();
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(lblDeal, 0, 1);
            layout.Controls.Add(lblOwner, 0, 2);
            layout.Controls.Add(lblRemaining, 0, 3);
            layout.Controls.Add(lblPaidDate, 0, 4);
            layout.Controls.Add(dtpPaidDate, 0, 5);
            layout.Controls.Add(lblAmount, 0, 6);
            layout.Controls.Add(nudAmount, 0, 7);
            layout.Controls.Add(lblReference, 0, 8);
            layout.Controls.Add(txtReference, 0, 9);
            layout.Controls.Add(lblError, 0, 10);
            layout.Controls.Add(buttons, 0, 11);
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(24);
            layout.RowCount = 12;
            for (var row = 0; row < 11; row++)
                layout.RowStyles.Add(new RowStyle());
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0, 0, 0, 12);
            lblTitle.Text = "Record landowner payout";
            lblTitle.UseMnemonic = false;
            lblDeal.AutoSize = true;
            lblDeal.Margin = new Padding(0, 0, 0, 4);
            lblDeal.Text = "Selected deal";
            lblDeal.UseMnemonic = false;
            lblOwner.AutoSize = true;
            lblOwner.Margin = new Padding(0, 0, 0, 4);
            lblOwner.Text = "Landowner";
            lblOwner.UseMnemonic = false;
            lblRemaining.AutoSize = true;
            lblRemaining.Margin = new Padding(0, 0, 0, 16);
            lblRemaining.Text = "Remaining payable";
            lblRemaining.UseMnemonic = false;
            lblPaidDate.AutoSize = true;
            lblPaidDate.Margin = new Padding(0, 0, 0, 4);
            lblPaidDate.Text = "Paid date";
            lblPaidDate.UseMnemonic = false;
            dtpPaidDate.Dock = DockStyle.Fill;
            dtpPaidDate.Format = DateTimePickerFormat.Short;
            dtpPaidDate.Margin = new Padding(0, 0, 0, 12);
            dtpPaidDate.Name = "dtpPaidDate";
            lblAmount.AutoSize = true;
            lblAmount.Margin = new Padding(0, 0, 0, 4);
            lblAmount.Text = "Amount";
            lblAmount.UseMnemonic = false;
            nudAmount.DecimalPlaces = 2;
            nudAmount.Dock = DockStyle.Fill;
            nudAmount.Maximum = 9999999999999999.99M;
            nudAmount.Minimum = 0M;
            nudAmount.ThousandsSeparator = true;
            nudAmount.Margin = new Padding(0, 0, 0, 12);
            nudAmount.Name = "nudAmount";
            lblReference.AutoSize = true;
            lblReference.Margin = new Padding(0, 0, 0, 4);
            lblReference.Text = "Reference (required, maximum 100 characters)";
            lblReference.UseMnemonic = false;
            txtReference.Dock = DockStyle.Fill;
            txtReference.MaxLength = 100;
            txtReference.Margin = new Padding(0, 0, 0, 12);
            txtReference.Name = "txtReference";
            lblError.AutoSize = true;
            lblError.Margin = new Padding(0, 0, 0, 8);
            lblError.MaximumSize = new Size(440, 0);
            lblError.Visible = false;
            lblError.UseMnemonic = false;
            buttons.AutoSize = true;
            buttons.Controls.Add(btnSave);
            buttons.Controls.Add(btnCancel);
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Margin = new Padding(0);
            btnSave.AutoSize = true;
            btnSave.Margin = new Padding(8, 0, 0, 0);
            btnSave.Text = "Record payout";
            btnSave.UseVisualStyleBackColor = false;
            btnCancel.AutoSize = true;
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Margin = new Padding(0);
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = false;
            AcceptButton = btnSave;
            CancelButton = btnCancel;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(520, 460);
            Controls.Add(layout);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "RecordLandownerPayoutDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Record landowner payout";
            layout.ResumeLayout(false);
            layout.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudAmount).EndInit();
            buttons.ResumeLayout(false);
            buttons.PerformLayout();
            ResumeLayout(false);
        }

        private TableLayoutPanel layout;
        private Label lblTitle;
        private Label lblDeal;
        private Label lblOwner;
        private Label lblRemaining;
        private Label lblPaidDate;
        private DateTimePicker dtpPaidDate;
        private Label lblAmount;
        private NumericUpDown nudAmount;
        private Label lblReference;
        private TextBox txtReference;
        private Label lblError;
        private FlowLayoutPanel buttons;
        private Button btnSave;
        private Button btnCancel;
    }
}
