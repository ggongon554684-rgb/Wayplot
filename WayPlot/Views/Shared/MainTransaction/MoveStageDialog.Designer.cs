#nullable disable

using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.MainTransaction
{
    partial class MoveStageDialog
    {
        private System.ComponentModel.IContainer components = null;
        private ComboBox cboStage;
        private TextBox txtNote;
        private Label lblHelp;
        private StyledButton btnCancel;
        private StyledButton btnSave;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }
    }
}
