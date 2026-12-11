#nullable disable
using WayPlot.UI;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Public.Registration
{
    partial class RegisterBusinessDialog
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtBusinessName;
        private TextBox txtContactName;
        private TextBox txtEmail;
        private TextBox txtPhone;
        private ComboBox cboPlan;
        private TextBox txtPaymentReference;
        private Label lblPaymentHint;
        private Label lblStatus;
        private StyledButton btnReloadPlans;
        private StyledButton btnSubmit;
        private StyledButton btnCancel;
        private ToolTip toolTip;

        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            txtBusinessName = new TextBox();
            txtContactName = new TextBox();
            txtEmail = new TextBox();
            txtPhone = new TextBox();
            cboPlan = new ComboBox();
            txtPaymentReference = new TextBox();
            lblPaymentHint = new Label();
            lblStatus = new Label();
            btnReloadPlans = new StyledButton();
            toolTip = new ToolTip(components);
            SuspendLayout();

            txtBusinessName.Name = "txtBusinessName";
            txtBusinessName.Dock = DockStyle.Fill;
            txtBusinessName.Font = Theme.Body;

            txtContactName.Name = "txtContactName";
            txtContactName.Dock = DockStyle.Fill;
            txtContactName.Font = Theme.Body;

            txtEmail.Name = "txtEmail";
            txtEmail.Dock = DockStyle.Fill;
            txtEmail.Font = Theme.Body;

            txtPhone.Name = "txtPhone";
            txtPhone.Dock = DockStyle.Fill;
            txtPhone.Font = Theme.Body;

            cboPlan.Name = "cboPlan";
            cboPlan.Dock = DockStyle.Fill;
            cboPlan.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPlan.Font = Theme.Body;

            txtPaymentReference.Name = "txtPaymentReference";
            txtPaymentReference.Dock = DockStyle.Fill;
            txtPaymentReference.Font = Theme.Body;

            lblPaymentHint.Name = "lblPaymentHint";
            lblPaymentHint.AutoSize = true;
            lblPaymentHint.Font = Theme.Small;
            lblPaymentHint.ForeColor = Theme.TextMuted;
            lblPaymentHint.Text = "Enter your payment reference number. Image upload for payment proof is not available yet.";
            lblPaymentHint.UseMnemonic = false;

            lblStatus.Name = "lblStatus";
            lblStatus.AutoSize = true;
            lblStatus.Font = Theme.Small;
            lblStatus.ForeColor = Theme.TextMuted;
            lblStatus.Text = "Enter your business details and choose a plan.";
            lblStatus.UseMnemonic = false;

            btnReloadPlans.Name = "btnReloadPlans";
            btnReloadPlans.Text = "Reload plans";
            btnReloadPlans.Kind = ButtonKind.Secondary;
            btnReloadPlans.Visible = false;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Name = "RegisterBusinessDialog";
            Text = "Register your business";
            ResumeLayout(false);
        }
    }
}
