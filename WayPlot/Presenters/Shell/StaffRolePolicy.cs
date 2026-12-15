using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.Admin;

namespace WayPlot.Presenters.Shell;

/// <summary>
/// The single place that interprets staff role strings for the assignable-Agent and last-active
/// Tenant Admin presentation rules. It mirrors existing permissions; it does not create new ones.
/// </summary>
public static class StaffRolePolicy
{
    /// <summary>
    /// The roles a Tenant Admin can assign when adding a user. Super Admin is platform-only and is
    /// never offered inside a workspace.
    /// </summary>
    public static readonly string[] AssignableRoles = [Roles.Agent, Roles.TenantAdmin, Roles.BranchManager];

    /// <summary>Only Agents can receive leads, imported contacts or pipeline filter choices.</summary>
    public static bool IsAssignableAgentRole(string role) => role == Roles.Agent;

    /// <summary>True for the Tenant Admin role string.</summary>
    public static bool IsTenantAdminRole(string role) => role == Roles.TenantAdmin;

    /// <summary>Tier C: a Branch Manager runs one branch, so the add-user branch choice is required.</summary>
    public static bool RequiresBranch(string? role) => role == Roles.BranchManager;

    /// <summary>
    /// Mirrors the existing StaffService guard: the last active Tenant Admin cannot be deactivated.
    /// The member must be in <paramref name="allStaff"/> for the count to include them.
    /// </summary>
    public static bool IsLastActiveTenantAdmin(StaffListItem member, IReadOnlyList<StaffListItem> allStaff)
    {
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(allStaff);
        if (!member.IsActive || !IsTenantAdminRole(member.Role)) return false;

        var activeAdmins = allStaff.Count(item => item.IsActive && IsTenantAdminRole(item.Role));
        return activeAdmins <= 1;
    }
}
