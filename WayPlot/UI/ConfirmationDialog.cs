namespace WayPlot.UI;

/// <summary>
/// A modal confirmation built on DialogBase. The message wraps; Esc cancels and Enter confirms.
/// </summary>
public sealed class ConfirmationDialog : DialogBase
{
    private readonly Label _message = new()
    {
        AutoSize = true,
        Font = Theme.Body,
        ForeColor = Theme.TextPrimary
    };
    private readonly StyledButton _confirm;
    private readonly StyledButton _cancel;

    public ConfirmationDialog(
        string title,
        string message,
        string confirmText,
        string cancelText,
        ButtonKind confirmKind)
    {
        Heading = title;
        _message.Text = message ?? string.Empty;
        _message.MaximumSize = new Size(LogicalToDeviceUnits(460), 0);

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 1,
            BackColor = Theme.Surface
        };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        host.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        host.Controls.Add(_message, 0, 0);
        ContentPanel.Controls.Add(host);

        _cancel = AddFooterButton(cancelText, false, DialogResult.Cancel);
        _confirm = AddFooterButton(confirmText, confirmKind != ButtonKind.Secondary, DialogResult.OK);
        ApplyConfirmKind(confirmKind);
        AcceptButton = _confirm;
        CancelButton = _cancel;
    }

    /// <summary>Shows a confirmation and returns the chosen result.</summary>
    public static DialogResult Show(
        IWin32Window? owner,
        string title,
        string message,
        string confirmText,
        string cancelText,
        ButtonKind confirmKind)
    {
        using var dialog = new ConfirmationDialog(title, message, confirmText, cancelText, confirmKind);
        return owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
    }

    private void ApplyConfirmKind(ButtonKind kind)
    {
        if (kind != ButtonKind.Danger) return;
        _confirm.BackColor = Theme.Negative;
        _confirm.ForeColor = Theme.Surface;
        _confirm.FlatAppearance.BorderColor = Theme.Negative;
        _confirm.FlatAppearance.MouseOverBackColor = Theme.Negative;
        _confirm.FlatAppearance.MouseDownBackColor = Theme.Negative;
    }
}
