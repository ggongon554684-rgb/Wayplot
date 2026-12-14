using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Interfaces;
using Xunit;

namespace WayPlot.Tests.Security;

/// <summary>
/// Run SA2: the strict split. Operational writes are Agent-only, oversight writes are Tenant
/// Admin-only, and no role may do both halves of the same workflow.
/// </summary>
public sealed class StrictRoleSeparationTests
{
    private static readonly Guid StaffId = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly Guid OtherStaffId = Guid.Parse("11111111-0000-0000-0000-000000000002");
    private static readonly Guid BranchId = Guid.Parse("22222222-0000-0000-0000-000000000001");

    private static TenantAccessPolicy Policy(
        string role,
        Guid? userId = null,
        bool readOnly = false,
        bool system = false) =>
        new(new TestUser(role, userId ?? StaffId, BranchId, readOnly, system));

    [Theory]
    [InlineData(Roles.Agent, true)]
    [InlineData(Roles.TenantAdmin, false)]
    [InlineData(Roles.BranchManager, false)]
    [InlineData(Roles.SuperAdmin, false)]
    public void Operational_work_belongs_to_the_agent_alone(string role, bool allowed)
    {
        var policy = Policy(role);
        foreach (var action in new[]
                 {
                     "plot a parcel", "edit this parcel", "capture contacts", "import contacts",
                     "attach contacts to parcels as leads", "move lead stages", "request Closed",
                     "record a payment", "add deal documents", "prepare a message"
                 })
        {
            Assert.Equal(allowed, policy.RequireOperationalMutation(action).Ok);
        }
    }

    [Theory]
    [InlineData(Roles.Agent, false)]
    [InlineData(Roles.TenantAdmin, true)]
    [InlineData(Roles.BranchManager, false)]
    [InlineData(Roles.SuperAdmin, false)]
    public void Oversight_work_belongs_to_the_tenant_admin_alone(string role, bool allowed)
    {
        var policy = Policy(role);
        foreach (var action in new[]
                 {
                     "confirm Closed", "confirm a payment", "return a payment", "reassign parcels",
                     "change parcel prices", "archive parcels", "approve a commission", "resolve a complaint"
                 })
        {
            Assert.Equal(allowed, policy.RequireTenantAdmin(action).Ok);
        }
    }

    [Theory]
    [InlineData(Roles.Agent, false)]
    [InlineData(Roles.TenantAdmin, true)]
    [InlineData(Roles.BranchManager, true)]
    [InlineData(Roles.SuperAdmin, false)]
    public void Assigning_work_belongs_to_the_tenant_admin_and_the_branch_manager(string role, bool allowed)
    {
        var policy = Policy(role);
        foreach (var action in new[] { "reassign leads", "reassign contacts", "reassign parcels" })
            Assert.Equal(allowed, policy.RequireBranchAssignment(action).Ok);
    }

    [Fact]
    public void A_branch_manager_without_a_branch_cannot_assign_work()
    {
        var policy = new TenantAccessPolicy(new TestUser(Roles.BranchManager, StaffId, null, false, false));

        var refusal = policy.RequireBranchAssignment("reassign leads");

        Assert.False(refusal.Ok);
        Assert.Contains("no assigned branch", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_branch_manager_assigns_parcels_but_does_not_change_prices()
    {
        var policy = Policy(Roles.BranchManager);

        Assert.True(policy.CanReassignParcel().Ok);
        Assert.False(policy.CanChangeParcelPrice().Ok);
        Assert.False(policy.CanArchiveParcel().Ok);
    }

    [Fact]
    public void Tenant_admin_is_refused_a_parcel_and_told_why()
    {
        var refusal = Policy(Roles.TenantAdmin).CanPlotParcel();

        Assert.False(refusal.Ok);
        Assert.Contains("only an Agent does this work", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Agent_may_edit_only_their_own_parcel_and_contact()
    {
        var policy = Policy(Roles.Agent);

        Assert.True(policy.CanEditParcel(StaffId).Ok);
        Assert.False(policy.CanEditParcel(OtherStaffId).Ok);
        Assert.True(policy.CanEditContact(StaffId).Ok);
        Assert.False(policy.CanEditContact(OtherStaffId).Ok);
    }

    [Fact]
    public void Tenant_admin_may_not_edit_a_parcel_or_contact_by_hand()
    {
        var policy = Policy(Roles.TenantAdmin);

        Assert.False(policy.CanEditParcel(StaffId).Ok);
        Assert.False(policy.CanEditContact(StaffId).Ok);
    }

    [Fact]
    public void A_read_only_agent_is_muted_with_the_subscription_message()
    {
        var refusal = Policy(Roles.Agent, readOnly: true).RequireOperationalMutation("record a payment");

        Assert.False(refusal.Ok);
        Assert.Equal(TenantAccessPolicy.ReadOnlyWorkspaceMessage, refusal.Message);
    }

    [Fact]
    public void A_system_operation_passes_both_gates_so_seeding_still_writes()
    {
        var policy = Policy(Roles.TenantAdmin, system: true);

        Assert.True(policy.RequireOperationalMutation("plot a parcel").Ok);
        Assert.True(policy.RequireTenantAdmin("confirm a payment").Ok);
        Assert.True(policy.CanOperationalWork);
    }

    [Theory]
    [InlineData(Roles.Agent, true)]
    [InlineData(Roles.TenantAdmin, false)]
    [InlineData(Roles.BranchManager, false)]
    [InlineData(Roles.SuperAdmin, false)]
    public void The_screen_flag_matches_the_service_rule(string role, bool expected)
    {
        Assert.Equal(expected, Policy(role).CanOperationalWork);
    }

    [Fact]
    public void The_mute_reason_names_agent_work_for_a_tenant_admin()
    {
        var reason = Policy(Roles.TenantAdmin).OperationalUnavailableReason;

        Assert.Contains("Agent work", reason, StringComparison.Ordinal);
    }

    private sealed class TestUser(
        string role,
        Guid userId,
        Guid? branchId,
        bool readOnly,
        bool system) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string UserName => "tester";
        public Guid? TenantId => Guid.Parse("33333333-0000-0000-0000-000000000001");
        public Guid? BranchId => branchId;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.C;
        public bool IsAuthenticated => true;
        public bool ReadOnly => readOnly;
        public bool IsSystemOperation => system;
    }
}
