#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.DealsPayments
{
    partial class RecordLandownerPayoutDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblDeal;
        private Label lblOwner;
        private Label lblRemaining;
        private DateTimePicker dtpPaidDate;
        private NumericUpDown nudAmount;
        private TextBox txtReference;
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
