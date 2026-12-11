#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.DealsPayments
{
    partial class LandownerPayoutsDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblDeal;
        private Label lblOwner;
        private Label lblSummary;
        private ListView listPayouts;
        private ColumnHeader colOwner;
        private ColumnHeader colDate;
        private ColumnHeader colAmount;
        private ColumnHeader colReference;
        private ColumnHeader colRecordedBy;
        private Label lblStatus;
        private StyledButton btnRecordPayout;
        private StyledButton btnClose;
        private ToolTip actionToolTip;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }
    }
}
