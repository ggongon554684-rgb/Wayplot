#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.MainTransaction
{
    partial class LogInteractionDialog
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtLeadSearch;
        private ComboBox cboLead;
        private Label lblLeadStatus;
        private ComboBox cboType;
        private ComboBox cboChannel;
        private ComboBox cboDirection;
        private DateTimePicker dtpOccurredAt;
        private TextBox txtNote;
        private StyledButton btnSave;
        private StyledButton btnCancel;
        private System.Windows.Forms.Timer searchTimer;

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
