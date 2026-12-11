using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Master;

namespace WayPlot.UI.Access;

public enum ModuleVisibility
{
    Visible,
    Muted,
    Hidden
}

/// <summary>The result of one gating decision. Reason is shown only for Muted items.</summary>
public readonly record struct ModuleAccessResult(ModuleVisibility Visibility, string? Reason)
{
    public static ModuleAccessResult Visible() => new(ModuleVisibility.Visible, null);
    public static ModuleAccessResult Muted(string reason) => new(ModuleVisibility.Muted, reason);
    public static ModuleAccessResult Hidden(string? reason = null) => new(ModuleVisibility.Hidden, reason);
}

/// <summary>
/// The single place that decides whether a registered module is shown, muted or hidden.
/// Tier, role and plan feature come from the existing signed-in session. Read-only subscriptions
/// are handled by the existing banner and permission code, not here.
/// </summary>
public static class ModuleAccess
{
    public const string SuperAdminReason = "Tenant workspace is not available to your role.";
    public const string NullTierReason = "Plan information is unavailable.";
    public const string TierTooLowReason = "Not included in your plan.";
    public const string RoleDeniedReason = "Not available for your role.";
    public const string FeatureDisabledReason = "Not enabled for this workspace.";

    public static ModuleAccessResult Evaluate(
        AppModuleDescriptor descriptor,
        ICurrentUser user,
        ITenantFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return Evaluate(descriptor.Requirement, user, features);
    }

    /// <summary>Evaluates the same rules for a non-navigation contribution.</summary>
    public static ModuleAccessResult Evaluate(
        AccessRequirement requirement,
        ICurrentUser user,
        ITenantFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(requirement);
        ArgumentNullException.ThrowIfNull(user);

        // A platform screen is the one module Super Admin sees. A tenant role never sees it.
        if (requirement.PlatformOnly)
            return user.Role == Roles.SuperAdmin
                ? ModuleAccessResult.Visible()
                : ModuleAccessResult.Hidden(RoleDeniedReason);

        if (user.Role == Roles.SuperAdmin)
            return ModuleAccessResult.Hidden(SuperAdminReason);

        if (user.Tier is not { } tier)
            return ModuleAccessResult.Hidden(NullTierReason);

        if (tier < requirement.RequiredTier)
            return ModuleAccessResult.Hidden(TierTooLowReason);

        if (requirement.AllowedRoles.Count > 0 && !requirement.AllowedRoles.Contains(user.Role))
            return ModuleAccessResult.Hidden(RoleDeniedReason);   // S6: role-denied is Hidden, not Muted

        if (requirement.FeatureEnabled is { } feature && features is not null && !feature(features))
            return ModuleAccessResult.Muted(FeatureDisabledReason);

        return ModuleAccessResult.Visible();
    }
}
