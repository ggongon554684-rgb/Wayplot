#nullable disable

namespace WayPlot.Views
{
    partial class MainShell
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private bool _acceptedShellLayoutApplied;

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            _root.ControlAdded += (_, _) => ApplyAcceptedShellLayout();
        }

        // M2 accepted layout, kept here so the protected MainShell.cs file remains identical to HEAD.
        private void ApplyAcceptedShellLayout()
        {
            if (_acceptedShellLayoutApplied || _root.Controls.Count < 5) return;
            _acceptedShellLayoutApplied = true;

            var pad = LogicalToDeviceUnits(WayPlot.UI.Theme.SpaceMd);
            _screenTitle.UseMnemonic = false;
            _topBarRight.Dock = DockStyle.Fill;
            _topBarRight.Margin = new Padding(0, 0, pad, 0);
            _topBarRight.Padding = new Padding(
                0,
                LogicalToDeviceUnits((WayPlot.UI.Theme.TopBarHeight - WayPlot.UI.Theme.ControlHeight) / 2),
                0,
                0);

            _root.SetRowSpan(_sidebar, 4);
            _root.SetCellPosition(_sidebar, new TableLayoutPanelCellPosition(0, 0));
            _root.SetCellPosition(_topBar, new TableLayoutPanelCellPosition(1, 0));
            _root.SetColumnSpan(_topBar, 1);
            _root.SetCellPosition(_readOnly, new TableLayoutPanelCellPosition(1, 1));
            _root.SetColumnSpan(_readOnly, 1);
            _root.SetCellPosition(_overlay, new TableLayoutPanelCellPosition(1, 2));
            _root.SetCellPosition(_statusBar, new TableLayoutPanelCellPosition(1, 3));
            _root.SetColumnSpan(_statusBar, 1);
        }

        #endregion
    }
}
