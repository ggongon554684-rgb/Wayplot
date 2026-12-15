using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.UI.Forms;
using WayPlot.Views.Shared.Common;
using WayPlot.Views.Shared.MainTransaction;
using WayPlot.Views.Staff.MainTransaction;

namespace WayPlot.Tests.UI;

/// <summary>
/// Headless checks for the M8 dialog rules: required marks, inline Danger validation, role/state
/// availability and FieldRow states. No rendering, images or harness runs (S16).
/// </summary>
public sealed class M8DialogTests
{
    [Fact]
    public void FieldRow_RequiredMarkAndValidityFollowInput()
    {
        using var input = new TextBox();
        using var row = new FieldRow(input) { LabelText = "Company name", Required = true };

        var label = LabelOf(row);
        Assert.Equal("Company name *", label.Text);
        Assert.False(row.IsValid);

        input.Text = "WayPlot";
        Assert.True(row.IsValid);

        row.Required = false;
        Assert.Equal("Company name", label.Text);
    }

    [Fact]
    public void FieldRow_SetErrorUsesDangerColourAndClearErrorHidesIt()
    {
        using var row = new FieldRow(new TextBox()) { LabelText = "Price", Required = true };

        row.SetError("Enter a price.");
        Assert.True(row.HasError);
        Assert.Equal("Enter a price.", row.ErrorText);
        var errorLabel = row.Controls.OfType<Label>().Single(item => item.ForeColor == Theme.Negative);
        Assert.Equal("Enter a price.", errorLabel.Text);

        row.ClearError();
        Assert.False(row.HasError);
        Assert.Equal(string.Empty, row.ErrorText);
        Assert.Equal(string.Empty, errorLabel.Text);
    }

    [Fact]
    public async Task CompanyProfileDialog_ServiceFailureIsShownAsInlineValidation()
    {
        using var dialog = new CompanyProfileDialog
        {
            Profile = new CompanyProfileSnapshot(null),
            SaveHandler = _ => Task.FromResult(
                ServiceResult<CompanyProfileSnapshot>.Fail("Company name is required."))
        };

        await InvokeAsync(dialog, "SaveAsync");

        Assert.NotNull(dialog.Result);
        Assert.False(dialog.Result.Value.Ok);
        Assert.Equal("Company name is required.", FindFieldRow(dialog, "Message").ErrorText);
    }

    [Fact]
    public void CompanyProfileDialog_RequiredFieldHasAsterisk()
    {
        using var dialog = new CompanyProfileDialog();
        var row = FindFieldRow(dialog, "Company name");

        Assert.True(row.Required);
        Assert.EndsWith(" *", LabelOf(row).Text);
        Assert.IsType<TextBox>(row.Input);
    }

    [Fact]
    public void CompanyProfileDialog_ReadOnlyMutesSaveButKeepsItVisible()
    {
        using var dialog = new CompanyProfileDialog();
        var save = FindButton(dialog, "Save profile");
        var nameInput = Assert.IsType<TextBox>(FindFieldRow(dialog, "Company name").Input);

        dialog.IsReadOnly = true;
        Assert.False(save.Enabled);
        Assert.True(nameInput.ReadOnly);

        dialog.IsReadOnly = false;
        Assert.True(save.Enabled);
        Assert.False(nameInput.ReadOnly);
    }

    [Fact]
    public void LeadFileDialog_PermissionFlagsHideRoleDeniedActions()
    {
        using var dialog = new LeadFileDialog(EmptyLeadFile());
        var move = FindButton(dialog, "Move stage...");
        var log = FindButton(dialog, "Log interaction");
        Assert.True(move.Enabled);
        Assert.True(log.Enabled);

        dialog.ConfigureMutationActions(false, false, "This action is unavailable for your role.");
        Assert.False(dialog.CanMoveStage);
        Assert.False(dialog.CanLogInteraction);
        Assert.Equal("This action is unavailable for your role.", dialog.MutationUnavailableReason);
        Assert.False(move.Enabled);
        Assert.False(log.Enabled);
    }

    [Fact]
    public void AddLeadDialog_AgentFilterIsSuppliedByTheCaller()
    {
        using var dialog = new AddLeadDialog();
        var agent = new StaffListItem(Guid.NewGuid(), "agent.a", "Agent A", Roles.Agent, null, true, 0, 0);
        var admin = new StaffListItem(Guid.NewGuid(), "admin.a", "Admin A", Roles.TenantAdmin, null, true, 0, 0);
        var inactive = new StaffListItem(Guid.NewGuid(), "agent.b", "Agent B", Roles.Agent, null, false, 0, 0);

        dialog.ShowAgentPicker = true;
        dialog.AgentFilter = member => member.Role == Roles.Agent && member.IsActive;
        dialog.SetAgents([agent, admin, inactive]);

        var combo = Assert.IsType<ComboBox>(FindFieldRow(dialog, "Assign to agent").Input);
        Assert.Equal(new[] { agent }, combo.Items.Cast<StaffListItem>().ToArray());
        Assert.Equal(agent.Id, dialog.SelectedAgentId);
    }

    private static LeadFileDto EmptyLeadFile() => new(
        Guid.NewGuid(), "Contact", null, null, "Parcel", default, "New", null,
        [], [], []);

    private static async Task InvokeAsync(object instance, string methodName)
    {
        var method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        var result = method.Invoke(instance, null);
        var task = Assert.IsAssignableFrom<Task>(result);
        await task.ConfigureAwait(true);
    }

    private static FieldRow FindFieldRow(Control root, string labelText) =>
        Descendants(root).OfType<FieldRow>().Single(row => row.LabelText == labelText);

    private static Button FindButton(Control root, string text) =>
        Descendants(root).OfType<Button>().Single(button => button.Text == text);

    private static Label LabelOf(FieldRow row) =>
        row.Controls.OfType<Label>().First(label => label.Text == row.LabelText
            || label.Text == $"{row.LabelText} *");

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child))
                yield return nested;
        }
    }
}
