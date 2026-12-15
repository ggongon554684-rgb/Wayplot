using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Common;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.Common;

/// <summary>
/// Self-service password change dialog reachable from <see cref="AccountDialog"/>. Calls the
/// API's Identity password change endpoint so one-time Super Admin passwords can be rotated.
/// </summary>
public sealed class ChangePasswordDialog : DialogBase
{
    private const int MinimumPasswordLength = 8;

    private readonly TextBox _currentPassword = new()
    {
        Dock = DockStyle.Fill,
        UseSystemPasswordChar = true,
        AccessibleName = "Current password"
    };
    private readonly TextBox _newPassword = new()
    {
        Dock = DockStyle.Fill,
        UseSystemPasswordChar = true,
        AccessibleName = "New password"
    };
    private readonly TextBox _confirmPassword = new()
    {
        Dock = DockStyle.Fill,
        UseSystemPasswordChar = true,
        AccessibleName = "Confirm new password"
    };
    private readonly FieldRow _errorRow = new(new Label { AutoSize = true }) { LabelText = "Message" };
    private readonly StyledButton _save;
    private readonly StyledButton _cancel;

    public ChangePasswordDialog()
    {
        Heading = "Change password";
        Text = "Change password";

        var section = new FormSection("Password");
        section.AddRows([
            new FieldRow(_currentPassword) { LabelText = "Current password", Required = true },
            new FieldRow(_newPassword) { LabelText = "New password (at least 8 characters)", Required = true },
            new FieldRow(_confirmPassword) { LabelText = "Confirm new password", Required = true },
            _errorRow
        ]);
        AddSection(section);

        _cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _save = AddFooterButton("Change password", true, DialogResult.None);
        AcceptButton = _save;
        CancelButton = _cancel;
        _save.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsync, "Could not change your password. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ChangePasswordRequest, Task<ServiceResult<bool>>>? ChangePasswordHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ServiceResult<bool>? Result { get; private set; }

    private async Task SaveAsync()
    {
        _errorRow.ClearError();

        var validationError = ValidateInputs();
        if (validationError is not null)
        {
            _errorRow.SetError(validationError);
            return;
        }

        if (ChangePasswordHandler is null)
        {
            _errorRow.SetError("Password changes require an active API connection.");
            return;
        }

        _save.Enabled = false;
        try
        {
            var result = await ChangePasswordHandler(new ChangePasswordRequest(
                _currentPassword.Text,
                _newPassword.Text));
            if (IsDisposed) return;

            if (!result.Ok)
            {
                _errorRow.SetError(result.Message);
                return;
            }

            Result = result;
            DialogResult = DialogResult.OK;
        }
        finally
        {
            if (!IsDisposed) _save.Enabled = true;
        }
    }

    internal string? ValidateInputs()
    {
        if (string.IsNullOrWhiteSpace(_currentPassword.Text))
            return "Enter your current password.";
        if (_newPassword.Text.Length < MinimumPasswordLength)
            return $"Use at least {MinimumPasswordLength} characters for the new password.";
        if (string.Equals(_currentPassword.Text, _newPassword.Text, StringComparison.Ordinal))
            return "Choose a new password that differs from your current password.";
        if (!string.Equals(_newPassword.Text, _confirmPassword.Text, StringComparison.Ordinal))
            return "The new password and confirmation do not match.";
        return null;
    }
}
