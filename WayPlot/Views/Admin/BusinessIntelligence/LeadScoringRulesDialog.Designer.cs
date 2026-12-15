#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Admin.BusinessIntelligence
{
    partial class LeadScoringRulesDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblInstructions;
        private Label lblVersion;
        private Label lblReplyHelp;
        private Label lblStatus;
        private NumericUpDown nudCaptured;
        private NumericUpDown nudReplied;
        private NumericUpDown nudMultipleParcels;
        private NumericUpDown nudViewingRequested;
        private NumericUpDown nudViewingAttended;
        private NumericUpDown nudInactivityPenalty;
        private NumericUpDown nudInactivityDays;
        private NumericUpDown nudWarmAt;
        private NumericUpDown nudHotAt;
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
