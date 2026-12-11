#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.DataCollection
{
    partial class ContactImportDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblHelp;
        private TextBox txtFilePath;
        private StyledButton btnBrowse;
        private ComboBox cboName;
        private ComboBox cboPhone;
        private ComboBox cboEmail;
        private ComboBox cboSource;
        private ComboBox cboConsent;
        private ComboBox cboParcel;
        private ComboBox cboAgent;
        private Label lblSummary;
        private ListView listRows;
        private ColumnHeader colRow;
        private ColumnHeader colStatus;
        private ColumnHeader colName;
        private ColumnHeader colPhone;
        private ColumnHeader colEmail;
        private ColumnHeader colParcel;
        private ColumnHeader colLead;
        private ColumnHeader colReason;
        private ColumnHeader colWarning;
        private ToolTip actionToolTip;
        private StyledButton btnPreview;
        private StyledButton btnConfirm;
        private StyledButton btnDownloadRejected;
        private StyledButton btnClose;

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
