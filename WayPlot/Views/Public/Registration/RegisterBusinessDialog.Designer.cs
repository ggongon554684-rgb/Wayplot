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
        private Panel pnlPlanDetails;
        private Label lblPlanSummary;
        private Label lblPlanBilling;
        private Label lblPlanFeatures;
        private TextBox txtPaymentReference;
        private Label lblPaymentHint;
        private PictureBox picPaymentProof;
        private Label lblPaymentProof;
        private StyledButton btnUploadPicture;
        private StyledButton btnRemovePicture;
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
            pnlPlanDetails = new Panel();
            lblPlanSummary = new Label();
            lblPlanBilling = new Label();
            lblPlanFeatures = new Label();
            txtPaymentReference = new TextBox();
            lblPaymentHint = new Label();
            picPaymentProof = new PictureBox();
            lblPaymentProof = new Label();
            btnUploadPicture = new StyledButton();
            btnRemovePicture = new StyledButton();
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

            pnlPlanDetails.Name = "pnlPlanDetails";
            pnlPlanDetails.Dock = DockStyle.Fill;
            pnlPlanDetails.AutoSize = true;
            pnlPlanDetails.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlPlanDetails.BackColor = Theme.SurfaceAlt;

            lblPlanSummary.Name = "lblPlanSummary";
            lblPlanSummary.AutoSize = true;
            lblPlanSummary.Font = Theme.BodyBold;
            lblPlanSummary.ForeColor = Theme.TextPrimary;
            lblPlanSummary.Text = "Choose a plan to see pricing and included features.";
            lblPlanSummary.UseMnemonic = false;

            lblPlanBilling.Name = "lblPlanBilling";
            lblPlanBilling.AutoSize = true;
            lblPlanBilling.Font = Theme.Small;
            lblPlanBilling.ForeColor = Theme.PrimaryDark;
            lblPlanBilling.UseMnemonic = false;
            lblPlanBilling.Visible = false;

            lblPlanFeatures.Name = "lblPlanFeatures";
            lblPlanFeatures.AutoSize = true;
            lblPlanFeatures.Font = Theme.Small;
            lblPlanFeatures.ForeColor = Theme.TextPrimary;
            lblPlanFeatures.UseMnemonic = false;
            lblPlanFeatures.Visible = false;

            txtPaymentReference.Name = "txtPaymentReference";
            txtPaymentReference.Dock = DockStyle.Fill;
            txtPaymentReference.Font = Theme.Body;

            lblPaymentHint.Name = "lblPaymentHint";
            lblPaymentHint.AutoSize = true;
            lblPaymentHint.Font = Theme.Small;
            lblPaymentHint.ForeColor = Theme.TextMuted;
            lblPaymentHint.Text = "Enter your payment reference number and upload a clear picture of the payment receipt.";
            lblPaymentHint.UseMnemonic = false;

            picPaymentProof.Name = "picPaymentProof";
            picPaymentProof.Dock = DockStyle.Fill;
            picPaymentProof.SizeMode = PictureBoxSizeMode.Zoom;
            picPaymentProof.BackColor = Theme.SurfaceAlt;
            picPaymentProof.TabStop = false;

            lblPaymentProof.Name = "lblPaymentProof";
            lblPaymentProof.AutoSize = true;
            lblPaymentProof.Font = Theme.Small;
            lblPaymentProof.ForeColor = Theme.TextMuted;
            lblPaymentProof.Text = "PNG or JPEG, up to 2 MB.";
            lblPaymentProof.UseMnemonic = false;

            btnUploadPicture.Name = "btnUploadPicture";
            btnUploadPicture.Text = "Upload picture...";
            btnUploadPicture.Kind = ButtonKind.Secondary;

            btnRemovePicture.Name = "btnRemovePicture";
            btnRemovePicture.Text = "Remove";
            btnRemovePicture.Kind = ButtonKind.Link;
            btnRemovePicture.Visible = false;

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
