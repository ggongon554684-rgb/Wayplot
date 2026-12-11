#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.Common
{
    partial class CompanyProfileDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblVersion;
        private TextBox txtName;
        private TextBox txtContactNumbers;
        private TextBox txtEmail;
        private TextBox txtAddress;
        private StyledButton btnSave;
        private StyledButton btnCancel;
        private ToolTip toolTip;

        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }
    }
}
