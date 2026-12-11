#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.Actions
{
    partial class ActionRulesDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblInstructions;
        private Label lblVersion;
        private Label lblHelp;
        private Label lblStatus;
        private NumericUpDown nudQuietDays;
        private NumericUpDown nudViewingLeadDays;
        private NumericUpDown nudPaymentLeadDays;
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
