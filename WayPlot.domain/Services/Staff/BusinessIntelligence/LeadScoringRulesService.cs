using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Master;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>One save of the scoring table. ExpectedVersion is the version the screen showed.</summary>
public sealed record LeadScoringRulesRequest(
    int Captured,
    int Replied,
    int MultipleParcels,
    int ViewingRequested,
    int ViewingAttended,
    int InactivityPenalty,
    int InactivityDays,
    int WarmAt,
    int HotAt,
    int ExpectedVersion);

/// <summary>The saved scoring table plus the version metadata the editor shows.</summary>
public sealed record LeadScoringRulesSnapshot(
    LeadScoringRules Rules,
    int Version,
    DateTime? ChangedAtUtc,
    string? ChangedBy);

/// <summary>
/// The Tenant Admin editor for the documented scoring table in <see cref="LeadScoringRulesJson"/>. Scores
/// are computed on read (<c>LeadService.ScoreAsync</c>), so a saved change applies to the next board load
/// with no recompute step and no stored score to migrate.
/// </summary>
public sealed class LeadScoringRulesService(
    ITenantUnitOfWorkFactory uowFactory,
    ICurrentUser user,
    TenantAccessPolicy access,
    IClock clock,
    ITenantFeatures features,
    IDomainEventDispatcher events) : ILeadScoringRulesService
{
    public const string NotInPlanMessage = "Lead scoring is not included in your plan.";
    public const string NotTenantAdminMessage = "Only a Tenant Admin can change the lead scoring rules.";
    public const string ConflictMessage = "The lead scoring rules changed at the same time. Refresh and try again.";
    private const string SaveFailed = "The lead scoring rules could not be saved. Try again.";

    /// <summary>Whether this session may open the editor. The service refuses every save regardless.</summary>
    public bool CanEdit => features.BusinessIntelligence && user.Role == Roles.TenantAdmin;

    public string? EditUnavailableReason =>
        !features.BusinessIntelligence ? NotInPlanMessage
        : user.Role != Roles.TenantAdmin ? NotTenantAdminMessage
        : null;

    public async Task<ServiceResult<LeadScoringRulesSnapshot>> GetAsync()
    {
        if (!features.BusinessIntelligence)
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(NotInPlanMessage);

        var scope = access.GetDataReadScope("lead scoring rules");
        if (!scope.Ok)
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(scope.Message);

        await using var uow = uowFactory.Create();
        var setting = await uow.Settings.GetForDisplayAsync(LeadScoringRulesJson.SettingKey);
        var version = LeadScoringRulesJson.ReadVersion(setting?.Value);
        return ServiceResult<LeadScoringRulesSnapshot>.Success(new LeadScoringRulesSnapshot(
            LeadScoringRulesJson.Read(setting?.Value), version.Version, version.ChangedAtUtc, version.ChangedBy));
    }

    public async Task<ServiceResult<LeadScoringRulesSnapshot>> SaveAsync(LeadScoringRulesRequest request)
    {
        if (!features.BusinessIntelligence)
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(NotInPlanMessage);

        var permission = access.RequireDataMutation("save the lead scoring rules");
        if (!permission.Ok)
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(permission.Message);
        if (user.Role != Roles.TenantAdmin)
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(NotTenantAdminMessage);

        var validation = Validate(request);
        if (validation is not null)
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(validation);

        var rules = new LeadScoringRules(
            request.Captured,
            request.Replied,
            request.MultipleParcels,
            request.ViewingRequested,
            request.ViewingAttended,
            request.InactivityPenalty,
            request.InactivityDays,
            request.WarmAt,
            request.HotAt);

        try
        {
            await using var uow = uowFactory.Create();
            var setting = await uow.Settings.GetByKeyAsync(LeadScoringRulesJson.SettingKey);
            var currentVersion = LeadScoringRulesJson.ReadVersion(setting?.Value).Version;
            if (currentVersion != request.ExpectedVersion)
                return ServiceResult<LeadScoringRulesSnapshot>.Fail(ConflictMessage);

            var changedAtUtc = clock.UtcNow;
            var value = LeadScoringRulesJson.Write(rules, currentVersion + 1, changedAtUtc, user.UserName);
            if (setting is null)
                uow.Settings.Add(new Setting { Key = LeadScoringRulesJson.SettingKey, Value = value });
            else
                setting.Value = value;

            await uow.ExecuteInTransactionAsync(async () => await uow.SaveAsync());
            await events.DispatchAsync(new TenantSettingChanged(LeadScoringRulesJson.SettingKey, changedAtUtc));

            return ServiceResult<LeadScoringRulesSnapshot>.Success(
                new LeadScoringRulesSnapshot(rules, currentVersion + 1, changedAtUtc, user.UserName),
                $"Lead scoring rules saved as version {currentVersion + 1}.");
        }
        catch (SettingConcurrencyConflictException)
        {
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(ConflictMessage);
        }
        catch (Exception)
        {
            return ServiceResult<LeadScoringRulesSnapshot>.Fail(SaveFailed);
        }
    }

    /// <summary>
    /// Point values are earned additions, so they run from 0 to 100; the inactivity penalty is a separate
    /// positive magnitude and follows the same range. The two band edges must be positive and ordered.
    /// </summary>
    public static string? Validate(LeadScoringRulesRequest request)
    {
        foreach (var points in new[]
                 {
                     request.Captured, request.Replied, request.MultipleParcels,
                     request.ViewingRequested, request.ViewingAttended, request.InactivityPenalty
                 })
        {
            if (points is < 0 or > 100)
                return "Each point value must be a whole number between 0 and 100.";
        }

        if (request.InactivityDays is < 1 or > 365)
            return "The inactive period must be a whole number of days between 1 and 365.";
        if (request.WarmAt <= 0)
            return "The Warm threshold must be greater than 0.";
        if (request.HotAt <= request.WarmAt)
            return "The Hot threshold must be greater than the Warm threshold.";
        return null;
    }
}
