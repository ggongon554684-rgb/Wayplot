#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.MainTransaction
{
    partial class PipelineStagesDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblInstructions;
        private Label lblVersion;
        private Label lblNewFixed;
        private TableLayoutPanel columnHeaders;
        private Label lblSlotHeader;
        private Label lblActiveHeader;
        private Label lblNameHeader;
        private Label lblCountHeader;
        private Label lblOrderHeader;
        private FlowLayoutPanel flowStages;
        private Label lblClosedFixed;
        private Label lblLostFixed;
        private Label lblStatus;
        private StyledButton btnSave;
        private StyledButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }
    }
}
