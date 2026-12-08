#nullable disable

using WayPlot.UI;

namespace WayPlot.Views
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
