using WayPlot.domain.Interfaces;

namespace WayPlot.UI.Access;

/// <summary>A contribution after the single gate has run. Hidden contributions never appear.</summary>
public sealed record ResolvedScreenExtension(
    string SlotKey,
    int Order,
    ModuleVisibility Visibility,
    string? Reason,
    Func<ScreenExtensionContribution> Factory);

internal sealed record ScreenExtensionRegistration(
    string SlotKey,
    AccessRequirement Requirement,
    int Order,
    Func<ScreenExtensionContribution> Factory);

/// <summary>
/// The one registry for contributions placed inside existing Tier A screens. Program.cs calls the
/// registration method once at start-up; tests use Reset so no fake is ever in the real app.
/// </summary>
public static class ScreenExtensions
{
    private static readonly object Sync = new();
    private static readonly List<ScreenExtensionRegistration> Registrations = [];

    public static void Register<T>(
        string slotKey,
        AccessRequirement requirement,
        int order,
        Func<T> factory) where T : ScreenExtensionContribution
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (!IsKnownSlot(slotKey))
            throw new ArgumentException($"Unknown screen extension slot '{slotKey}'.", nameof(slotKey));

        lock (Sync)
        {
            Registrations.Add(new ScreenExtensionRegistration(
                slotKey,
                requirement ?? throw new ArgumentNullException(nameof(requirement)),
                order,
                () => factory()));
        }
    }

    public static IReadOnlyList<ResolvedScreenExtension> Resolve(
        string slotKey,
        ICurrentUser user,
        ITenantFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(user);

        lock (Sync)
        {
            return Registrations
                .Where(item => item.SlotKey == slotKey)
                .Select(item => (Registration: item, Gate: ModuleAccess.Evaluate(item.Requirement, user, features)))
                .Where(item => item.Gate.Visibility is ModuleVisibility.Visible or ModuleVisibility.Muted)
                .OrderBy(item => item.Registration.Order)
                .Select(item => new ResolvedScreenExtension(
                    item.Registration.SlotKey,
                    item.Registration.Order,
                    item.Gate.Visibility,
                    item.Gate.Reason,
                    item.Registration.Factory))
                .ToList();
        }
    }

    /// <summary>Test-only reset; the application never calls this after start-up.</summary>
    public static void Reset()
    {
        lock (Sync)
        {
            Registrations.Clear();
        }
    }

    private static bool IsKnownSlot(string? slotKey) => slotKey is
        SlotKeys.ContactsFilters or
        SlotKeys.ContactsActions or
        SlotKeys.ContactsColumns or
        SlotKeys.ContactDetailSections or
        SlotKeys.ContactDetailActions or
        SlotKeys.PipelineFilters or
        SlotKeys.PipelineCardBadges or
        SlotKeys.DealsActions or
        SlotKeys.DealDetailSections or
        SlotKeys.PipelineTiles or
        SlotKeys.ParcelMapToolbar or
        SlotKeys.ParcelDetailSections or
        SlotKeys.DealsFilters or
        SlotKeys.CommissionsFilters or
        SlotKeys.CommissionsTiles;
}
