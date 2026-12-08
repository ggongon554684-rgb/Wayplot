#nullable disable
using WayPlot.UI;
namespace WayPlot.Views
{
    partial class ParcelDialog
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtLabel;
        private TextBox txtDescription;
        private NumericUpDown numPrice;
        private NumericUpDown numReservationFee;
        private NumericUpDown numArea;
        private TextBox txtZoning;
        private TextBox txtUtilities;
        private TextBox txtRoadAccess;
        private TextBox txtTaxDeclaration;
        private TextBox txtTitleNo;
        private ComboBox cboOwner;
        private StyledButton btnNewOwner;
        private ComboBox cboAgent;
        private StyledButton btnSave;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();
            base.Dispose(disposing);
        }
    }
}
