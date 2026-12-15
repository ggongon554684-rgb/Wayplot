using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.Common;

/// <summary>
/// The signed-in account behind the name in the top bar. It explains what the company profile is
/// for and opens it: the profile holds the business name, contact numbers, email and address that
/// documents and exports show, and it belongs to the workspace rather than to one person.
/// </summary>
public sealed class AccountDialog : DialogBase
{
    private readonly Label _status = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        UseMnemonic = false
    };
    private readonly StyledButton? _openProfile;
    private readonly StyledButton _changePassword;
    public AccountDialog(LoginResult account, bool canEditProfile, bool showCompanyProfile = true)
    {
        Heading = "Account";
        Text = "Account";

        var details = new FormSection("Signed in");
        details.AddRows([
            new FieldRow(Value(account.DisplayName)) { LabelText = "Name" },
            new FieldRow(Value(account.Username)) { LabelText = "Username" },
            new FieldRow(Value(account.Role)) { LabelText = "Role" },
            new FieldRow(Value(account.TenantName ?? "Platform")) { LabelText = "Workspace" },
            new FieldRow(Value(account.Tier is { } tier ? $"Tier {tier}" : "No plan")) { LabelText = "Plan" },
            new FieldRow(Value(account.ReadOnly ? "Read-only until the subscription is active" : "Active"))
                { LabelText = "Access" },
            new FieldRow(_passwordStatus) { LabelText = "Security" }
        ]);
        _passwordStatus.MaximumSize = new Size(LogicalToDeviceUnits(560), 0);
        _passwordStatus.Text = "You can change your login password at any time.";
        AddSection(details);

        if (showCompanyProfile)
        {
            var profile = new FormSection("Company profile");
            profile.AddRows([
                new FieldRow(_status) { LabelText = "What it is" }
            ]);
            _status.MaximumSize = new Size(LogicalToDeviceUnits(560), 0);
            _status.Text =
                "Your workspace's letterhead: company name, contact numbers, email and address. Documents and " +
                "CSV exports show these details, so a buyer sees one consistent business identity. It belongs " +
                "to the workspace, not to your login, and every change is versioned.";
            AddSection(profile);

            _openProfile = AddFooterButton(
                canEditProfile ? "Edit company profile" : "View company profile", true, DialogResult.None);
            _openProfile.Click += (_, _) =>
                AsyncUiEvent.Run(this, OpenProfileAsync, "The company profile could not be opened.");
        }

        _changePassword = AddFooterButton("Change password", false, DialogResult.None);
        _changePassword.Click += (_, _) => OpenChangePassword();

        var close = AddFooterButton("Close", !showCompanyProfile, DialogResult.Cancel);
        AcceptButton = _openProfile ?? close;
        CancelButton = close;
        FitToContent();
    }

    private readonly Label _passwordStatus = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.TextMuted,
        UseMnemonic = false
    };

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ChangePasswordRequest, Task<ServiceResult<bool>>>? ChangePasswordHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Task<ServiceResult<CompanyProfileSnapshot>>>? LoadProfile { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CompanyProfileRequest, Task<ServiceResult<CompanyProfileSnapshot>>>? SaveProfile { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanEditProfile { get; set; }

    private static Label Value(string value) => new()
    {
        AutoSize = true,
        Text = value,
        UseMnemonic = false
    };

    private async Task OpenProfileAsync()
    {
        if (LoadProfile is null || SaveProfile is null) return;
        var loaded = await LoadProfile();
        if (IsDisposed) return;
        if (!loaded.Ok || loaded.Value is null)
        {
            _status.ForeColor = Theme.ErrorText;
            _status.Text = loaded.Message;
            return;
        }

        using var dialog = new CompanyProfileDialog
        {
            Profile = loaded.Value,
            IsReadOnly = !CanEditProfile,
            SaveHandler = SaveProfile
        };
        var saved = dialog.ShowDialog(this);
        if (saved == DialogResult.OK && dialog.Result is { Ok: true } done)
        {
            _status.ForeColor = Theme.TextMuted;
            _status.Text = done.Message;
        }
        else if (dialog.Result is { Ok: false } failed)
        {
            _status.ForeColor = Theme.ErrorText;
            _status.Text = failed.Message;
        }
    }

    private void OpenChangePassword()
    {
        if (ChangePasswordHandler is null)
        {
            _passwordStatus.ForeColor = Theme.ErrorText;
            _passwordStatus.Text = "Password changes require an active API connection.";
            return;
        }

        using var dialog = new ChangePasswordDialog
        {
            ChangePasswordHandler = ChangePasswordHandler
        };
        var changed = dialog.ShowDialog(this);
        if (changed == DialogResult.OK && dialog.Result is { Ok: true } done)
        {
            _passwordStatus.ForeColor = Theme.TextMuted;
            _passwordStatus.Text = done.Message;
        }
        else if (dialog.Result is { Ok: false } failed)
        {
            _passwordStatus.ForeColor = Theme.ErrorText;
            _passwordStatus.Text = failed.Message;
        }
    }
}
