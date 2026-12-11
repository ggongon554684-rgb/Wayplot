#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Shared.MainTransaction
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
