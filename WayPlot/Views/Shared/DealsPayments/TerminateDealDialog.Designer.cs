#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.DealsPayments
{
    partial class TerminateDealDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblPaidTotal;
        private Label lblLandownerPayouts;
        private GroupBox outcomeGroup;
        private FlowLayoutPanel outcomeLayout;
        private RadioButton rdoRefunded;
        private RadioButton rdoPartlyRefunded;
        private RadioButton rdoKept;
        private NumericUpDown nudRefundAmount;
        private TextBox txtReason;
        private Label lblEffects;
        private StyledButton btnSave;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }
    }
}
