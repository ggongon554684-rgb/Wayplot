#nullable disable
using WayPlot.UI;

namespace WayPlot.Views
{
    partial class RecordPaymentDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblDeal;
        private Label lblBalance;
        private DateTimePicker dtpPaidAt;
        private TextBox txtReceipt;
        private NumericUpDown nudAmount;
        private ComboBox cboMethod;
        private StyledButton btnSave;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
