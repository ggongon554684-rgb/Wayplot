using WayPlot.domain.Common;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.Presenters.Admin.Admin;
using WayPlot.Presenters.Shell;
using WayPlot.Views.Shared.MainTransaction;

namespace WayPlot.Tests.Admin;

/// <summary>
/// Headless checks for the single staff-role policy and the presenter members that mirror the
/// existing last-active Tenant Admin guard. No permission rule is changed here.
/// </summary>
public sealed class StaffRolePolicyTests
{
    [Theory]
    [InlineData(Roles.Agent, true)]
    [InlineData(Roles.TenantAdmin, false)]
    [InlineData(Roles.BranchManager, false)]
    [InlineData(Roles.SuperAdmin, false)]
    [InlineData("unknown", false)]
    [InlineData(null, false)]
    public void AssignableAgentRoleHasIdenticalBehavior(string? role, bool expected) =>
        Assert.Equal(expected, StaffRolePolicy.IsAssignableAgentRole(role!));

    [Theory]
    [InlineData(Roles.TenantAdmin, true)]
    [InlineData(Roles.Agent, false)]
    [InlineData(Roles.BranchManager, false)]
    [InlineData(Roles.SuperAdmin, false)]
    [InlineData(null, false)]
    public void TenantAdminRoleHasIdenticalBehavior(string? role, bool expected) =>
        Assert.Equal(expected, StaffRolePolicy.IsTenantAdminRole(role!));

    [Fact]
    public void TheTeamScreenKeepsStaffAndBulkWorkWithTheTenantAdmin()
    {
        var admin = new TeamAdminPresenter(null!, null!, null!, null!, null!, true, Guid.NewGuid(),
            isTenantAdmin: true);
        var branchManager = new TeamAdminPresenter(null!, null!, null!, null!, null!, true, Guid.NewGuid(),
            isTenantAdmin: false);

        Assert.True(admin.CanManageStaff);
        Assert.True(admin.CanBulkReassign);
        Assert.False(branchManager.CanManageStaff);
        Assert.False(branchManager.CanBulkReassign);
    }

    [Fact]
    public void LastActiveTenantAdminUsesTheExistingServiceRule()
    {
        var onlyAdmin = Staff("admin.a", Roles.TenantAdmin, true);
        var secondAdmin = Staff("admin.b", Roles.TenantAdmin, true);
        var inactiveAdmin = Staff("admin.c", Roles.TenantAdmin, false);
        var agent = Staff("agent.a", Roles.Agent, true);

        Assert.True(StaffRolePolicy.IsLastActiveTenantAdmin(onlyAdmin, [onlyAdmin]));
        Assert.False(StaffRolePolicy.IsLastActiveTenantAdmin(onlyAdmin, [onlyAdmin, secondAdmin]));
        Assert.False(StaffRolePolicy.IsLastActiveTenantAdmin(inactiveAdmin, [inactiveAdmin]));
        Assert.False(StaffRolePolicy.IsLastActiveTenantAdmin(agent, [agent]));
    }

    [Fact]
    public void TeamAdminPresenterCanDeactivateMirrorsTheStateDenial()
    {
        var selfId = Guid.NewGuid();
        var presenter = new TeamAdminPresenter(null!, null!, null!, null!, null!, false, selfId);
        var admin = Staff("admin.a", Roles.TenantAdmin, true);
        var secondAdmin = Staff("admin.b", Roles.TenantAdmin, true);
        var self = Staff("admin.self", Roles.TenantAdmin, true, selfId);

        var last = presenter.CanDeactivate(admin, [admin]);
        Assert.False(last.Ok);
        Assert.Equal("The last active Tenant Admin cannot be deactivated.", last.Message);

        Assert.True(presenter.CanDeactivate(admin, [admin, secondAdmin]).Ok);
        Assert.Equal("You cannot deactivate your own account.", presenter.CanDeactivate(self, [self, admin]).Message);
        Assert.Equal("Select a staff member first.", presenter.CanDeactivate(null).Message);
    }

    [Fact]
    public void ViewsFolderHasNoRoleLiteralsExceptLegacyPipelineView()
    {
        var root = FindRepoRoot();
        var views = Path.Combine(root, "WayPlot", "Views");
        var offenders = Directory.GetFiles(views, "*.cs", SearchOption.AllDirectories)
            .Where(path => !string.Equals(Path.GetFileName(path), "PipelineView.cs", StringComparison.Ordinal)
                && !string.Equals(Path.GetFileName(path), "LoginForm.cs", StringComparison.Ordinal))
            .Where(path => File.ReadAllText(path).Contains("Roles.", StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(root, path))
            .ToArray();

        Assert.Empty(offenders);

        var legacy = Path.Combine(views, "Shared", "MainTransaction", "PipelineView.cs");
        Assert.True(File.Exists(legacy), "Legacy PipelineView.cs was not found; report this instead of skipping.");
        Assert.Contains("Roles.", File.ReadAllText(legacy), StringComparison.Ordinal);
    }

    private static StaffListItem Staff(string username, string role, bool active, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), username, username, role, null, active, 0, 0);

    private static string FindRepoRoot()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Environment.GetEnvironmentVariable("WAYPLOT_REPO_ROOT") })
        {
            if (string.IsNullOrWhiteSpace(start)) continue;
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "WayPlot.slnx"))
                    || Directory.Exists(Path.Combine(directory.FullName, ".git")))
                    return directory.FullName;
                directory = directory.Parent;
            }
        }
        throw new Xunit.Sdk.XunitException(
            $"Could not locate the repository root from {AppContext.BaseDirectory}; do not skip this check.");
    }
}
