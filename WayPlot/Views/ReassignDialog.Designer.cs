#nullable disable
using WayPlot.UI;

namespace WayPlot.Views
{
    partial class ReassignDialog
    {
        private System.ComponentModel.IContainer components = null;
        private ComboBox cboAgent;
        private StyledButton btnSave;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();
            base.Dispose(disposing);
        }
    }
}
