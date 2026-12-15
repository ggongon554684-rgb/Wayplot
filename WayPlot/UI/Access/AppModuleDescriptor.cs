using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;

namespace WayPlot.UI.Access;

/// <summary>Navigation groups. A group with no visible modules renders nothing.</summary>
public enum NavSection
{
    Main,
    Intelligence,
    Actions,
    Branches,
    Admin
}

/// <summary>
/// One registered screen. The shell builds its sidebar only from these descriptors, so a new
/// module is added by registering a descriptor and a factory - not by editing shell layout.
/// Factory and key follow the existing Program.cs screen-registration mechanism.
/// </summary>
public sealed record AppModuleDescriptor
{
    public AppModuleDescriptor(
        string Key,
        string Title,
        string? IconGlyph,
        NavSection NavSection,
        int Order,
        Tier RequiredTier,
        IReadOnlySet<string> AllowedRoles,
        Func<Control> Factory,
        Func<ITenantFeatures, bool>? FeatureEnabled = null)
    {
        this.Key = Key;
        this.Title = Title;
        this.IconGlyph = IconGlyph;
        this.NavSection = NavSection;
        this.Order = Order;
        this.RequiredTier = RequiredTier;
        this.AllowedRoles = AllowedRoles;
        this.Factory = Factory;
        this.FeatureEnabled = FeatureEnabled;
    }

    public string Key { get; init; }
    public string Title { get; init; }
    public string? IconGlyph { get; init; }
    public NavSection NavSection { get; init; }
    public int Order { get; init; }
    public Tier RequiredTier { get; init; }
    public IReadOnlySet<string> AllowedRoles { get; init; }
    public Func<Control> Factory { get; init; }
    public Func<ITenantFeatures, bool>? FeatureEnabled { get; init; }

    /// <summary>A platform screen: shown to Super Admin only, and never to a tenant role.</summary>
    public bool PlatformOnly { get; init; }

    /// <summary>The shared requirement shape evaluated by the single gate.</summary>
    public AccessRequirement Requirement =>
        new(RequiredTier, AllowedRoles, FeatureEnabled) { PlatformOnly = PlatformOnly };

    /// <summary>Convenience constructor. An empty role set means every role is allowed.</summary>
    public static AppModuleDescriptor Create(
        string key,
        string title,
        NavSection section,
        int order,
        Tier requiredTier,
        Func<Control> factory,
        params string[] allowedRoles) =>
        new(key, title, null, section, order, requiredTier,
            allowedRoles.Length == 0 ? new HashSet<string>() : new HashSet<string>(allowedRoles), factory);

    public AppModuleDescriptor WithGlyph(string? glyph) => this with { IconGlyph = glyph };

    /// <summary>Marks the module as a Super Admin platform screen.</summary>
    public AppModuleDescriptor WithPlatformOnly() => this with { PlatformOnly = true };

    /// <summary>Adds a plan-feature predicate evaluated by ModuleAccess.Evaluate.</summary>
    public AppModuleDescriptor WithFeature(Func<ITenantFeatures, bool>? featureEnabled) =>
        this with { FeatureEnabled = featureEnabled };
}
