using System.ComponentModel;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Forms;

namespace WayPlot.UI.Dialogs;

/// <summary>
/// A dialog with a multiline reason. When RequireReason is true the Confirm button stays muted
/// with a reason tooltip until text is entered; Enter confirms only while it is enabled.
/// </summary>
public sealed class ReasonDialog : DialogBase
{
    private readonly Label _message = new()
    {
        AutoSize = true,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary
    };
    private readonly TextBox _reason = new()
    {
        Multiline = true,
        AcceptsReturn = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary,
        BackColor = Theme.Surface
    };
    private readonly StyledButton _confirm;
    private readonly StyledButton _cancel;
    private readonly ToolTip _tip = new();
    private bool _requireReason;

    public ReasonDialog(
        string title,
        string message,
        bool requireReason,
        string confirmText,
        string cancelText)
    {
        Heading = title;
        _message.Text = message ?? string.Empty;
        _message.MaximumSize = new Size(LogicalToDeviceUnits(460), 0);

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Surface
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        host.Controls.Add(_message, 0, 0);
        host.Controls.Add(_reason, 0, 1);
        ContentPanel.Controls.Add(host);

        _cancel = AddFooterButton(cancelText, false, DialogResult.Cancel);
        _confirm = AddFooterButton(confirmText, true, DialogResult.OK);
        _reason.TextChanged += (_, _) => UpdateAvailability();
        RequireReason = requireReason;
    }

    /// <summary>Whether a non-empty reason is required before Confirm can be used.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool RequireReason
    {
        get => _requireReason;
        set
        {
            _requireReason = value;
            UpdateAvailability();
        }
    }

    /// <summary>The reason text as entered by the user.</summary>
    public string Reason => _reason.Text;

    /// <summary>Shows the dialog and returns both the result and the entered reason.</summary>
    public static (DialogResult Result, string Reason) Show(
        IWin32Window? owner,
        string title,
        string message,
        bool requireReason,
        string confirmText,
        string cancelText)
    {
        using var dialog = new ReasonDialog(title, message, requireReason, confirmText, cancelText);
        var result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return (result, dialog.Reason);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }

    private void UpdateAvailability()
    {
        var canConfirm = ValidationRules.IsSatisfied(_requireReason, _reason.Text);
        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(_confirm, true, canConfirm, "Enter a reason before confirming.", true),
            new ButtonAvailability(_cancel, true, true, null, false)
        ], _tip);
        AcceptButton = canConfirm ? _confirm : null;
        CancelButton = _cancel;
    }
}
