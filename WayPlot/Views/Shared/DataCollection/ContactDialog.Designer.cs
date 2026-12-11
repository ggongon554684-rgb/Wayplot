#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.DataCollection
{
    partial class ContactDialog
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtName;
        private TextBox txtPhone;
        private TextBox txtEmail;
        private ComboBox cboSource;
        private ComboBox cboType;
        private ComboBox cboReferrerType;
        private ComboBox cboReferrerChoice;
        private TextBox txtReferrerName;
        private TextBox txtReferrerPhone;
        private CheckBox chkSms;
        private CheckBox chkEmail;
        private TextBox txtNote;
        private StyledButton btnSave;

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
