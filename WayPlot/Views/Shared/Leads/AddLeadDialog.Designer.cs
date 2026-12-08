#nullable disable
using WayPlot.UI;

namespace WayPlot.Views
{
    partial class AddLeadDialog
    {
        private System.ComponentModel.IContainer components = null;
        private ParcelPickerControl picker;
        private ComboBox cboAgent;
        private TextBox txtNote;
        private FieldRow agentRow;
        private StyledButton btnSave;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }
    }
}
