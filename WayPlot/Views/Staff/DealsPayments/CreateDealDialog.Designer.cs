#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Staff.DealsPayments
{
    partial class CreateDealDialog
    {
        private System.ComponentModel.IContainer components = null;
        private ComboBox cboLead;
        private NumericUpDown nudPrice;
        private NumericUpDown nudDiscount;
        private NumericUpDown nudReservationFee;
        private NumericUpDown nudDownPayment;
        private NumericUpDown nudLatePenalty;
        private ComboBox cboPaymentPlan;
        private NumericUpDown nudInstallmentCount;
        private NumericUpDown nudDueDay;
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
