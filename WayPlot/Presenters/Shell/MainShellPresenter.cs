using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.UI;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;

namespace WayPlot.Presenters.Shell;

/// <summary>
/// Supplies shell data only. Visibility, muting and hiding are decided by ModuleAccess over the
/// registered descriptors; this presenter no longer owns role/tier rules.
/// </summary>
public sealed class MainShellPresenter(
    LoginResult login,
    ICurrentUser user,
    IReadOnlyList<AppModuleDescriptor> modules,
    ITenantFeatures features)
{
    public const string NullTierWorkspaceMessage =
        "Plan information is unavailable. Please sign in again or contact support.";
    public const string SuperAdminWorkspaceMessage = "No tenant workspace modules for this role.";

    public string AppName => "WayPlot";
    public string Workspace => login.TenantName ?? "Platform";
    public string DisplayName => login.DisplayName;
    public string RoleName => login.Role;
    public string UserLine => $"{login.DisplayName} ({login.Role}) · Tier {login.Tier?.ToString() ?? "-"}";
    public bool ReadOnly => login.ReadOnly;

    /// <summary>One shell item per registered descriptor, already gated and ordered.</summary>
    public IReadOnlyList<NavItem> BuildShellItems() =>
        modules
            .Select(module =>
            {
                var access = ModuleAccess.Evaluate(module, user, features);
                return new NavItem(
                    module.Key, module.Title, module.IconGlyph, module.NavSection, module.Order,
                    access.Visibility, access.Reason);
            })
            .OrderBy(item => item.Section)
            .ThenBy(item => item.Order)
            .ToArray();

    public string TitleFor(string key) =>
        modules.FirstOrDefault(module => module.Key == key)?.Title ?? key;

    /// <summary>
    /// Returns the Empty-state text when no module can be shown; otherwise null.
    /// Null tier is an explicit parity exception and uses the plan-support message.
    /// </summary>
    public string? AllHiddenMessage(IReadOnlyList<NavItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Any(item => item.State != ModuleVisibility.Hidden)) return null;
        return user.Role == Roles.SuperAdmin ? SuperAdminWorkspaceMessage : NullTierWorkspaceMessage;
    }
}
