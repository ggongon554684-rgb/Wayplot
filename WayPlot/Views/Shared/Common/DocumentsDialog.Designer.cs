#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.Common
{
    partial class DocumentsDialog
    {
        private System.ComponentModel.IContainer components = null;
        private ComboBox cboType;
        private ListView listDocuments;
        private ColumnHeader colType;
        private ColumnHeader colFileName;
        private ColumnHeader colSize;
        private ColumnHeader colUploader;
        private ColumnHeader colUploaded;
        private Label lblStatus;
        private StyledButton btnAdd;
        private StyledButton btnOpen;
        private StyledButton btnSaveAs;
        private StyledButton btnRemove;
        private StyledButton btnClose;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
