#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Auth
{
    partial class LoginForm
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblTitle;
        private TextBox txtUser;
        private TextBox txtPass;
        private StyledButton btnSignIn;
        private Label lblMessage;
        private LinkLabel lnkRegister;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }
    }
}
