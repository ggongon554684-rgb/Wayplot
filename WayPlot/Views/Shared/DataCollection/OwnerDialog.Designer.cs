#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.DataCollection
{
    partial class OwnerDialog
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtName;
        private TextBox txtPhone;
        private TextBox txtEmail;
        private CheckBox chkListingAgreement;
        private StyledButton btnSave;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                components?.Dispose();
            base.Dispose(disposing);
        }
    }
}
