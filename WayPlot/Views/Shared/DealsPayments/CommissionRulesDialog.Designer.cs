#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.DealsPayments
{
    partial class CommissionRulesDialog
    {
        private System.ComponentModel.IContainer components = null;
        private ComboBox cboCommissionType;
        private ComboBox cboReferralType;
        private ComboBox cboPayableTiming;
        private NumericUpDown nudCommissionAmount;
        private NumericUpDown nudReferralAmount;
        private NumericUpDown nudAgentShare;
        private NumericUpDown nudCompanyShare;
        private NumericUpDown nudBranchManagerShare;
        private Label lblCurrentVersion;
        private Label lblShareHelp;
        private DataGridView dgvAgentOverrides;
        private DataGridViewComboBoxColumn colAgentTarget;
        private DataGridViewComboBoxColumn colAgentType;
        private DataGridViewTextBoxColumn colAgentAmount;
        private DataGridView dgvParcelOverrides;
        private DataGridViewComboBoxColumn colParcelTarget;
        private DataGridViewComboBoxColumn colParcelType;
        private DataGridViewTextBoxColumn colParcelAmount;
        private ListBox listHistory;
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
