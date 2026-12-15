using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.UI;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.Presenters.Shell;
using WayPlot.Shell;
using WayPlot.UI.Access;
using WayPlot.UI.Maps;

namespace WayPlot.Tests.UI;

/// <summary>Test-only session. It is never registered in Program.cs or any real DI container.</summary>
internal sealed class FakeCurrentUser(
    string role, Tier? tier, bool readOnly = false, Guid? userId = null, Guid? branchId = null) : ICurrentUser
{
    public Guid? UserId { get; } = userId ?? Guid.NewGuid();
    public string UserName { get; } = "test.user";
    public Guid? TenantId { get; } = Guid.NewGuid();
    public Guid? BranchId { get; } = branchId;
    public string Role { get; } = role;
    public Tier? Tier { get; } = tier;
    public bool IsAuthenticated => true;
    public bool ReadOnly { get; } = readOnly;
    public bool IsSystemOperation => false;
}

/// <summary>Test-only plan flags. Defaults mirror a fully enabled Tier A workspace.</summary>
internal sealed class FakeTenantFeatures : ITenantFeatures
{
    public bool DataCollection { get; set; } = true;
    public bool MainTransaction { get; set; } = true;
    public bool DealsPayments { get; set; } = true;
    public bool BusinessIntelligence { get; set; } = true;
    public bool Actions { get; set; } = true;
    public bool Branching { get; set; } = true;
    public bool Parcels { get; set; } = true;
    public bool Contacts { get; set; } = true;
    public bool Leads { get; set; } = true;
    public bool Pipeline { get; set; } = true;
    public bool Deals { get; set; } = true;
    public bool Commissions { get; set; } = true;
    public bool Campaigns { get; set; } = true;
    public bool ActionInbox { get; set; } = true;
    public bool AdminReview { get; set; } = true;
    public bool Team { get; set; } = true;
    public bool ServiceCases { get; set; } = true;
}

/// <summary>Module factories must not run in gating tests, so no real service is supplied.</summary>
internal sealed class FakeServiceProvider : IServiceProvider
{
    public object? GetService(Type serviceType) =>
        throw new InvalidOperationException("Module factories must not run in shell-gating tests.");
}

internal static class ShellTestData
{
    public static LoginResult Login(string role, Tier? tier, bool readOnly = false) =>
        new(Guid.NewGuid(), "test.user", "Test User", role, Guid.NewGuid(), "Tenant A", tier, null, readOnly);

    public static IReadOnlyList<AppModuleDescriptor> Modules() =>
        AppModules.Build(new FakeServiceProvider(), MapTileOptions.Default);

    public static MainShellPresenter Presenter(
        string role,
        Tier? tier,
        FakeTenantFeatures features,
        bool readOnly = false) =>
        new(Login(role, tier, readOnly), new FakeCurrentUser(role, tier, readOnly), Modules(), features);
}
