using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.Staff.Actions;

/// <summary>One save of the reminder periods. ExpectedVersion is the version the screen showed.</summary>
public sealed record ActionRulesRequest(
    int QuietDays,
    int ViewingLeadDays,
    int PaymentLeadDays,
    int ExpectedVersion);

/// <summary>The saved rules plus the version metadata the editor and the rules line need.</summary>
public sealed record ActionRulesSnapshot(
    ActionRules Rules,
    int Version,
    DateTime? ChangedAtUtc,
    string? ChangedBy);

/// <summary>
/// The Tenant Admin editor for the reminder periods in <see cref="ActionRulesJson"/>. Reading is open to
/// anyone who can see the Actions screen, because the rules line is part of that screen; saving is a
/// Tenant Admin mutation. The JSON contract is unchanged: the three period fields keep their names, and
/// the version metadata is additive, so a row written before this service still loads with defaults.
/// </summary>
public sealed class ActionRulesService(
    ITenantUnitOfWorkFactory uowFactory,
    ICurrentUser user,
    TenantAccessPolicy access,
    IClock clock,
    ITenantFeatures features,
    IDomainEventDispatcher events) : IActionRulesService
{
    public const string NotInPlanMessage = "The reminder rules are not included in your plan.";
    public const string NotTenantAdminMessage = "Only a Tenant Admin can change the reminder rules.";
    public const string ConflictMessage = "The reminder rules changed at the same time. Refresh and try again.";
    private const string ReadFailed = "The reminder rules could not be read. Try again.";
    private const string SaveFailed = "The reminder rules could not be saved. Try again.";

    /// <summary>Whether this session may open the editor. The service refuses every save regardless.</summary>
    public bool CanEdit => features.Actions && user.Role == Roles.TenantAdmin;

    /// <summary>Why editing is refused here, or null when it is allowed. Shown as the muted tooltip.</summary>
    public string? EditUnavailableReason =>
        !features.Actions ? NotInPlanMessage
        : user.Role != Roles.TenantAdmin ? NotTenantAdminMessage
        : null;

    public async Task<ServiceResult<ActionRulesSnapshot>> GetAsync()
    {
        if (!features.Actions)
            return ServiceResult<ActionRulesSnapshot>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("reminder rules");
        if (!scope.Ok)
            return ServiceResult<ActionRulesSnapshot>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var setting = await uow.Settings.GetForDisplayAsync(ActionRulesJson.SettingKey);
        return ServiceResult<ActionRulesSnapshot>.Success(Snapshot(setting?.Value));
    }

    public async Task<ServiceResult<ActionRulesSnapshot>> SaveAsync(ActionRulesRequest request)
    {
        if (!features.Actions)
            return ServiceResult<ActionRulesSnapshot>.Fail(NotInPlanMessage);

        var permission = access.RequireDataMutation("save the reminder rules");
        if (!permission.Ok)
            return ServiceResult<ActionRulesSnapshot>.Fail(permission.Message);
        if (user.Role != Roles.TenantAdmin)
            return ServiceResult<ActionRulesSnapshot>.Fail(NotTenantAdminMessage);

        var validation = Validate(request);
        if (validation is not null)
            return ServiceResult<ActionRulesSnapshot>.Fail(validation);

        var rules = new ActionRules(request.ViewingLeadDays, request.QuietDays, request.PaymentLeadDays);

        try
        {
            await using var uow = uowFactory.Create();
            var setting = await uow.Settings.GetByKeyAsync(ActionRulesJson.SettingKey);
            var currentVersion = ActionRulesJson.ReadVersion(setting?.Value).Version;
            if (currentVersion != request.ExpectedVersion)
                return ServiceResult<ActionRulesSnapshot>.Fail(ConflictMessage);

            var changedAtUtc = clock.UtcNow;
            var value = ActionRulesJson.Write(rules, currentVersion + 1, changedAtUtc, user.UserName);
            if (setting is null)
                uow.Settings.Add(new Setting { Key = ActionRulesJson.SettingKey, Value = value });
            else
                setting.Value = value;

            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
            await events.DispatchAsync(new TenantSettingChanged(ActionRulesJson.SettingKey, changedAtUtc));

            return ServiceResult<ActionRulesSnapshot>.Success(
                new ActionRulesSnapshot(rules, currentVersion + 1, changedAtUtc, user.UserName),
                $"Reminder rules saved as version {currentVersion + 1}.");
        }
        catch (SettingConcurrencyConflictException)
        {
            return ServiceResult<ActionRulesSnapshot>.Fail(ConflictMessage);
        }
        catch (Exception)
        {
            return ServiceResult<ActionRulesSnapshot>.Fail(SaveFailed);
        }
    }

    /// <summary>
    /// Ranges from the run: a quiet lead is flagged after 1 to 90 days, and a viewing or a payment can be
    /// flagged from the obligation's own day (0) up to 60 days ahead. Whole numbers only, by type.
    /// </summary>
    public static string? Validate(ActionRulesRequest request)
    {
        if (request.QuietDays is < 1 or > 90)
            return "Quiet-lead days must be a whole number between 1 and 90.";
        if (request.ViewingLeadDays is < 0 or > 60)
            return "Viewing lead days must be a whole number between 0 and 60.";
        if (request.PaymentLeadDays is < 0 or > 60)
            return "Payment lead days must be a whole number between 0 and 60.";
        return null;
    }

    private static ActionRulesSnapshot Snapshot(string? json)
    {
        var version = ActionRulesJson.ReadVersion(json);
        return new ActionRulesSnapshot(ActionRulesJson.Read(json), version.Version,
            version.ChangedAtUtc, version.ChangedBy);
    }
}
