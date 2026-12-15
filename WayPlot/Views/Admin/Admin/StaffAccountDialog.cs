using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Common;
using WayPlot.Presenters.Shell;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Admin.Admin;

/// <summary>
/// Creates a login for the signed-in Tenant Admin's own workspace. The login lives in the Master
/// database, so this dialog asks the admin to re-enter their password as the authorisation for the
/// call; the API verifies it and never hands back a token.
/// </summary>
public sealed class StaffAccountDialog : DialogBase
{
    private readonly TextBox _name = new() { Dock = DockStyle.Fill, MaxLength = 150 };
    private readonly TextBox _username = new() { Dock = DockStyle.Fill, MaxLength = 64 };
    private readonly ComboBox _role = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _password = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly TextBox _confirm = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly TextBox _adminPassword = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly Label _status = new()
    {
        AutoSize = true,
        Font = Theme.Small,
        ForeColor = Theme.ErrorText,
        UseMnemonic = false
    };
    private readonly StyledButton _save;
    private readonly string _adminUsername;
    private readonly ComboBox _branch = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly FieldRow? _branchRow;
    private readonly IReadOnlyList<BranchListItem> _branches;

    /// <param name="branches">Tier C only: the active branches. Null or empty hides the branch picker.</param>
    public StaffAccountDialog(string adminUsername, IReadOnlyList<BranchListItem>? branches = null)
    {
        _adminUsername = adminUsername;
        _branches = branches ?? [];
        Heading = "Add a user";
        Text = "Add a user";

        _role.Items.AddRange(StaffRolePolicy.AssignableRoles);
        _role.SelectedIndex = 0;

        if (_branches.Count > 0)
        {
            _branch.AccessibleName = "Branch";
            _branchRow = new FieldRow(_branch) { LabelText = "Branch" };
            _role.SelectedIndexChanged += (_, _) => RefreshBranchChoices();
            RefreshBranchChoices();
        }

        var section = new FormSection("New account");
        var rows = new List<FieldRow>
        {
            new(_name) { LabelText = "Full name", Required = true },
            new(_username) { LabelText = "Username", Required = true },
            new(_role) { LabelText = "Role", Required = true }
        };
        if (_branchRow is not null)
        {
            rows.Add(_branchRow);
            rows.Add(new FieldRow(new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                Text = "A Branch Manager must have a branch. An Agent works the parcels and leads of their branch.",
                UseMnemonic = false
            }));
        }
        rows.AddRange([
            new FieldRow(_password) { LabelText = "Password", Required = true },
            new FieldRow(_confirm) { LabelText = "Repeat password", Required = true },
            new FieldRow(new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                Text = "Use at least 8 characters with an upper-case letter, a lower-case letter and a digit.",
                UseMnemonic = false
            }),
            new FieldRow(_adminPassword) { LabelText = "Your password", Required = true },
            new FieldRow(new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                Text = $"Confirms this change as {adminUsername}.",
                UseMnemonic = false
            }),
            new FieldRow(_status)
        ]);
        section.AddRows(rows);
        AddSection(section);

        var cancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        _save = AddFooterButton("Create user", true, DialogResult.None);
        AcceptButton = _save;
        CancelButton = cancel;
        _save.Click += (_, _) =>
            AsyncUiEvent.Run(this, SaveAsync, "The user could not be created. Try again.");
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<CreateStaffAccountRequest, Task<ServiceResult<CreateStaffAccountResult>>>? CreateHandler { get; set; }

    /// <summary>The sentence shown after a successful create, for the Team screen's status line.</summary>
    public string? ResultMessage { get; private set; }

    private async Task SaveAsync()
    {
        _status.Text = string.Empty;
        if (CreateHandler is null) return;

        var name = _name.Text.Trim();
        var username = _username.Text.Trim();
        if (name.Length == 0) { Fail("Enter the user's full name."); return; }
        if (username.Length == 0) { Fail("Enter a username."); return; }
        if (_password.Text.Length < 8) { Fail("The password must be at least 8 characters."); return; }
        if (_password.Text != _confirm.Text) { Fail("The two passwords do not match."); return; }
        if (_adminPassword.Text.Length == 0) { Fail("Enter your own password to confirm this change."); return; }
        var role = _role.SelectedItem as string ?? StaffRolePolicy.AssignableRoles[0];
        var branch = _branch.SelectedItem as BranchChoice;
        if (_branchRow is not null && StaffRolePolicy.RequiresBranch(role) && branch?.Id is null)
        {
            Fail("Choose the branch this Branch Manager runs.");
            return;
        }

        _save.Enabled = false;
        try
        {
            var result = await CreateHandler(new CreateStaffAccountRequest(
                _adminUsername, _adminPassword.Text, username, name,
                role, _password.Text, _branchRow is null ? null : branch?.Id));
            if (IsDisposed) return;
            if (!result.Ok)
            {
                Fail(result.Message);
                return;
            }
            ResultMessage = branch?.Id is not null
                ? $"{name} ({username}) was added as {role} in {branch.Name}. They can sign in now."
                : $"{name} ({username}) was added as {role}. They can sign in now.";
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            if (!IsDisposed) _save.Enabled = true;
        }
    }

    private void Fail(string message) => _status.Text = message;

    /// <summary>
    /// A Branch Manager must run a branch, so "(No branch)" is offered only for the other roles.
    /// The current choice is kept when it is still valid.
    /// </summary>
    private void RefreshBranchChoices()
    {
        var keep = (_branch.SelectedItem as BranchChoice)?.Id;
        var requireBranch = StaffRolePolicy.RequiresBranch(_role.SelectedItem as string);
        _branch.BeginUpdate();
        _branch.Items.Clear();
        if (!requireBranch) _branch.Items.Add(new BranchChoice(null, "(No branch)"));
        foreach (var branch in _branches) _branch.Items.Add(new BranchChoice(branch.Id, branch.Name));
        _branch.EndUpdate();

        var index = keep is null ? -1
            : _branch.Items.Cast<BranchChoice>().ToList().FindIndex(choice => choice.Id == keep);
        _branch.SelectedIndex = index >= 0 ? index : _branch.Items.Count > 0 ? 0 : -1;
        if (_branchRow is not null) _branchRow.Required = requireBranch;
    }

    private sealed record BranchChoice(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }
}
