#nullable disable
using WayPlot.UI;
using WayPlot.UI.Controls;
namespace WayPlot.Views.Shared.MainTransaction
{
    partial class LeadFileDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblContactName;
        private Label lblContactInfo;
        private Label lblParcel;
        private Label lblStage;
        private Label lblOffer;
        private Label lblScore;
        private Label lblScoreWhy;
        private Label lblHistory;
        private ListView listHistory;
        private ColumnHeader colHistoryStage;
        private ColumnHeader colHistoryDate;
        private ColumnHeader colHistoryNote;
        private Label lblInteractions;
        private ListView listInteractions;
        private ColumnHeader colInteractionType;
        private ColumnHeader colInteractionChannel;
        private ColumnHeader colInteractionDirection;
        private ColumnHeader colInteractionDate;
        private ColumnHeader colInteractionNote;
        private Label lblMove;
        private StyledButton btnMoveStage;
        private StyledButton btnRequestClosed;
        private StyledButton btnLogInteraction;
        private StyledButton btnQuickReplied;
        private StyledButton btnQuickContacted;
        private StyledButton btnQuickViewingAttended;
        private StyledButton btnQuickViewingRequested;
        private ComboBox cboQuickChannel;
        private TextBox txtQuickNote;
        private Label lblStatus;
        private StyledButton btnClose;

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
