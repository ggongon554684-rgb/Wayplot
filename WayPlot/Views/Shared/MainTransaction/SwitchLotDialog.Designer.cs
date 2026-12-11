#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.MainTransaction
{
    partial class SwitchLotDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblCurrent;
        private Label lblEffect;
        private ParcelPickerControl picker;
        private TextBox txtReason;
        private StyledButton btnSave;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }
    }
}
