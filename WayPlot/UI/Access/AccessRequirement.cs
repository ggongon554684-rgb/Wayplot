using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;

namespace WayPlot.UI.Access;

/// <summary>
/// The shared tier / role / feature requirement used by modules and by screen-extension
/// contributions. ModuleAccess is still the only place that evaluates it.
/// </summary>
public sealed record AccessRequirement(
    Tier RequiredTier,
    IReadOnlySet<string> AllowedRoles,
    Func<ITenantFeatures, bool>? FeatureEnabled = null)
{
    /// <summary>
    /// A platform screen: Super Admin only, and no tenant tier is required. Every other module
    /// stays hidden for Super Admin.
    /// </summary>
    public bool PlatformOnly { get; init; }

    /// <summary>An empty role set means every role is allowed.</summary>
    public static AccessRequirement Create(
        Tier requiredTier,
        Func<ITenantFeatures, bool>? featureEnabled = null,
        params string[] allowedRoles) =>
        new(requiredTier,
            allowedRoles.Length == 0 ? new HashSet<string>() : new HashSet<string>(allowedRoles),
            featureEnabled);

    public AccessRequirement WithFeature(Func<ITenantFeatures, bool>? featureEnabled) =>
        this with { FeatureEnabled = featureEnabled };
}
