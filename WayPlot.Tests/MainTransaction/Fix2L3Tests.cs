using System.Reflection;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.MainTransaction;

namespace WayPlot.Tests.MainTransaction;

/// <summary>
/// FIX2 L3 proof. Request Closed must be driven by the existing allowed-moves option and the same
/// CreateDealDialog/handler contract used by ContactsView. Reflection keeps these tests compiling
/// before the new members exist, so the first run fails on the missing behaviour (not on a compile
/// error). No visual harness is involved (S16).
/// </summary>
public sealed class Fix2L3Tests
{
    [Fact]
    public async Task Request_closed_button_is_visible_and_enabled_when_allowed_moves_include_closed()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Negotiation, "Negotiation"));
        await ConfigureAsync(dialog, [Option(true)], roleAllowed: true, readOnly: false,
            "This action is unavailable for your role.");

        var button = FindButton(dialog, "Request Closed");
        Assert.True(OwnVisible(button));
        Assert.True(button.Enabled);
        Assert.Null(ToolTipFor(dialog, button));
    }

    [Fact]
    public async Task Request_closed_button_stays_visible_but_muted_when_the_stage_denies_it()
    {
        const string reason = "Closed can only be requested from Negotiation.";
        using var dialog = new LeadFileDialog(File(LeadStage.Viewing, "Viewing"));
        await ConfigureAsync(dialog, [Option(false, reason)], roleAllowed: true, readOnly: false,
            "This action is unavailable for your role.");

        var button = FindButton(dialog, "Request Closed");
        Assert.True(OwnVisible(button));
        Assert.False(button.Enabled);
        Assert.Equal(reason, ToolTipFor(dialog, button));
    }

    [Fact]
    public async Task Request_closed_button_is_hidden_for_a_role_that_cannot_mutate_leads()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Negotiation, "Negotiation"));
        await ConfigureAsync(dialog, [Option(true)], roleAllowed: false, readOnly: false,
            "Branch Managers have read-only access.");

        Assert.False(OwnVisible(FindButton(dialog, "Request Closed")));
    }

    [Fact]
    public async Task Request_closed_button_stays_visible_but_muted_in_a_read_only_workspace()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Negotiation, "Negotiation"));
        await ConfigureAsync(dialog, [Option(true)], roleAllowed: true, readOnly: true,
            "This action is unavailable for your role.");

        var button = FindButton(dialog, "Request Closed");
        Assert.True(OwnVisible(button));
        Assert.False(button.Enabled);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, ToolTipFor(dialog, button));
    }

    [Fact]
    public async Task Request_closed_button_is_hidden_when_closed_is_not_an_allowed_move_option()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.New, "New"));
        await ConfigureAsync(dialog, [Option(false, "Not yet.", opensClosedRequest: false)],
            roleAllowed: true, readOnly: false, "This action is unavailable for your role.");

        Assert.False(OwnVisible(FindButton(dialog, "Request Closed")));
    }

    [Fact]
    public async Task Configure_request_closed_uses_the_allowed_moves_handler_once_for_this_lead()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Negotiation, "Negotiation"));
        var leadId = dialog_Id(dialog);
        var calls = new List<Guid>();
        SetProperty(dialog, "AllowedMovesHandler",
            new Func<Guid, Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>>>(id =>
            {
                calls.Add(id);
                return Task.FromResult(ServiceResult<IReadOnlyList<LeadMoveOptionDto>>.Success([Option(true)]));
            }));

        await InvokeAsync(dialog, "ConfigureRequestClosedButtonAsync", dialogId: leadId,
            roleAllowed: true, readOnly: false, unavailableReason: "unavailable");

        Assert.Equal([leadId], calls);
        Assert.True(FindButton(dialog, "Request Closed").Enabled);
    }

    [Fact]
    public async Task Request_closed_handler_is_called_once_with_the_dialog_lead_and_entered_values()
    {
        using var dialog = new LeadFileDialog(File(LeadStage.Negotiation, "Negotiation"));
        var leadId = dialog_Id(dialog);
        var requests = new List<CreateDealRequest>();
        var loads = new List<Guid>();
        SetProperty(dialog, "RequestClosedHandler",
            new Func<CreateDealRequest, Task<ServiceResult<DealListItem>>>(request =>
            {
                requests.Add(request);
                return Task.FromResult(ServiceResult<DealListItem>.Success(Deal(request.LeadId)));
            }));
        SetProperty(dialog, "LoadHandler",
            new Func<Guid, Task<ServiceResult<LeadFileDto>>>(id =>
            {
                loads.Add(id);
                return Task.FromResult(ServiceResult<LeadFileDto>.Success(
                    File(LeadStage.Negotiation, "Negotiation")));
            }));

        var request = new CreateDealRequest(leadId, 1234.56m, 25m, 150m, 300m, true, 12, 5);
        var result = await InvokeResultAsync<ServiceResult<DealListItem>>(
            dialog, "RequestClosedAsync", request);

        Assert.True(result.Ok, result.Message);
        var call = Assert.Single(requests);
        Assert.Equal(request, call);
        Assert.Equal([leadId], loads);
        Assert.Equal("Closed request submitted.", StatusText(dialog));
    }

    private static Guid dialog_Id(LeadFileDialog dialog) =>
        (Guid)Field(dialog, "_file").GetType().GetProperty("Id")!.GetValue(Field(dialog, "_file"))!;

    private static LeadMoveOptionDto Option(
        bool allowed, string? reason = null, bool opensClosedRequest = true) =>
        new(LeadStage.Closed, allowed, reason, false, opensClosedRequest);

    private static LeadFileDto File(LeadStage stage, string stageName) =>
        new(Guid.NewGuid(), "Ana Client", "09175550123", "ana@example.com", "Blk 1 Lot 2",
            stage, stageName, 1000m,
            [new PipelineStageInfo(stageName, stageName, 1, false)], [], []);

    private static DealListItem Deal(Guid leadId) =>
        new(Guid.NewGuid(), leadId, "Ana Client", "Blk 1 Lot 2", LeadStage.Negotiation,
            true, 1000m, 0m, 300m, 150m, 0m, 550m, DealStatus.Current, false, true,
            DateTime.UtcNow, ParcelStatus.Reserved, false, false);

    private static async Task ConfigureAsync(
        LeadFileDialog dialog,
        IReadOnlyList<LeadMoveOptionDto> options,
        bool roleAllowed,
        bool readOnly,
        string unavailableReason)
    {
        SetProperty(dialog, "AllowedMovesHandler",
            new Func<Guid, Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>>>(_ =>
                Task.FromResult(ServiceResult<IReadOnlyList<LeadMoveOptionDto>>.Success(options))));
        await InvokeAsync(dialog, "ConfigureRequestClosedButtonAsync", dialogId: null,
            roleAllowed, readOnly, unavailableReason);
    }

    private static async Task InvokeAsync(
        LeadFileDialog dialog,
        string methodName,
        Guid? dialogId,
        bool roleAllowed,
        bool readOnly,
        string unavailableReason)
    {
        var method = Method(dialog, methodName);
        var parameters = method.GetParameters();
        var args = parameters.Select(parameter =>
        {
            if (parameter.ParameterType == typeof(Guid)) return dialogId ?? Guid.Empty;
            if (parameter.ParameterType == typeof(bool)) return parameter.Name == "roleAllowed" ? roleAllowed : readOnly;
            if (parameter.ParameterType == typeof(string)) return unavailableReason;
            return parameter.DefaultValue;
        }).ToArray();
        var task = Assert.IsAssignableFrom<Task>(method.Invoke(dialog, args));
        await task;
    }

    private static async Task<T> InvokeResultAsync<T>(
        LeadFileDialog dialog, string methodName, CreateDealRequest request)
    {
        var method = Method(dialog, methodName);
        var task = Assert.IsAssignableFrom<Task<T>>(method.Invoke(dialog, [request]));
        return await task;
    }

    private static void SetProperty(LeadFileDialog dialog, string name, object value)
    {
        var property = dialog.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new Xunit.Sdk.XunitException($"Missing dialog property {name}.");
        property.SetValue(dialog, value);
    }

    private static MethodInfo Method(LeadFileDialog dialog, string name) =>
        dialog.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic)
        ?? throw new Xunit.Sdk.XunitException($"Missing dialog method {name}.");

    private static object Field(LeadFileDialog dialog, string name) =>
        dialog.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(dialog)
        ?? throw new Xunit.Sdk.XunitException($"Missing dialog field {name}.");

    private static string? ToolTipFor(LeadFileDialog dialog, Control button)
    {
        if (button.Parent is not null)
        {
            var trackers = typeof(StyledButton)
                .GetField("DisabledToolTipTrackers", BindingFlags.Static | BindingFlags.NonPublic)!
                .GetValue(null)!;
            object?[] args = [button.Parent, null];
            var found = (bool)trackers.GetType().GetMethod("TryGetValue")!.Invoke(trackers, args)!;
            if (found && args[1] is { } tracker)
            {
                var reasons = (System.Collections.IDictionary)tracker.GetType()
                    .GetField("_reasons", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(tracker)!;
                if (reasons.Contains(button))
                    return reasons[button]?.ToString();
            }
        }

        var toolTip = Field(dialog, "_actionToolTip");
        var method = toolTip.GetType().GetMethod("GetToolTip", [typeof(Control)]);
        var text = (string?)method?.Invoke(toolTip, [button]);
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static string StatusText(LeadFileDialog dialog) => ((Label)Field(dialog, "lblStatus")).Text;

    /// <summary>WinForms Visible also considers the unshown parent form; read the control's own flag.</summary>
    private static bool OwnVisible(Control control)
    {
        var getState = typeof(Control).GetMethod("GetState", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new Xunit.Sdk.XunitException("Control.GetState is unavailable.");
        return (bool)getState.Invoke(control, [2])!;
    }

    private static Button FindButton(Control root, string text) =>
        Descendants(root).OfType<Button>().Single(button => button.Text == text);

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
