#nullable disable
using WayPlot.UI;

namespace WayPlot.Views
{
    partial class AttachLeadDialog
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtSearch;
        private Button btnSearch;
        private ListView listContacts;
        private ColumnHeader colName;
        private ColumnHeader colPhone;
        private ColumnHeader colEmail;
        private Label lblStatus;
        private StyledButton btnAttach;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                // _searchTimer is not registered in components (no container passed),
                // so dispose it explicitly to avoid a timer leak.
                _searchTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
