using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.Tests.UI;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// Decision 1: an Agent reaches the dashboard only through their own staff ID. The navigation hides the
/// full screen, but the service is the check that matters, so these tests call it directly.
/// </summary>
public sealed class BusinessIntelligenceScopeTests
{
    private static readonly Guid AnaId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BenId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid BranchId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task An_agent_without_a_filter_reads_only_their_own_numbers()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.Agent, Tier.B, userId: AnaId));

        var result = await service.LoadAsync();

        Assert.True(result.Ok, result.Message);
        Assert.True(service.IsPersonalScope);
        Assert.Equal(TenantDataScopeKind.Agent, queries.Scope!.Value.Kind);
        Assert.Equal(AnaId, queries.Scope!.Value.StaffId);
        Assert.Equal(AnaId, result.Value!.Filter.AgentStaffId);
        Assert.Equal(AnaId, queries.CaseAgentFilter);
        Assert.Equal(AnaId, queries.ExcludedCaseSubjectStaffId);
    }

    [Fact]
    public async Task An_agent_asking_for_another_agent_is_refused_and_nothing_is_queried()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.Agent, Tier.B, userId: AnaId));

        var result = await service.LoadAsync(new BiFilter(BiPeriod.Last90Days, BenId));

        Assert.False(result.Ok);
        Assert.Equal(BusinessIntelligenceService.OwnPerformanceOnlyMessage, result.Message);
        Assert.Null(queries.Scope);
    }

    [Fact]
    public async Task An_agent_may_ask_for_their_own_staff_id_explicitly()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.Agent, Tier.B, userId: AnaId));

        var result = await service.LoadAsync(new BiFilter(BiPeriod.Last90Days, AnaId));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(AnaId, result.Value!.Filter.AgentStaffId);
    }

    [Fact]
    public async Task A_super_admin_is_refused_before_any_query_runs()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.SuperAdmin, Tier.B, userId: AnaId));

        var result = await service.LoadAsync();

        Assert.False(result.Ok);
        Assert.Contains("Super Admin", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(queries.Scope);
    }

    [Fact]
    public async Task A_branch_manager_without_a_branch_is_refused()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.BranchManager, Tier.C));

        var result = await service.LoadAsync();

        Assert.False(result.Ok);
        Assert.Contains("branch", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(queries.Scope);
    }

    [Fact]
    public async Task A_branch_manager_reads_the_branch_scope_and_keeps_the_agent_ranking()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.BranchManager, Tier.C, branchId: BranchId));

        var result = await service.LoadAsync();

        Assert.True(result.Ok, result.Message);
        Assert.False(service.IsPersonalScope);
        Assert.Equal(TenantDataScopeKind.Branch, queries.Scope!.Value.Kind);
        Assert.Equal(BranchId, queries.Scope!.Value.BranchId);
    }

    [Fact]
    public async Task A_tenant_admin_reads_the_whole_workspace()
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(Roles.TenantAdmin, Tier.B));

        var result = await service.LoadAsync();

        Assert.True(result.Ok, result.Message);
        Assert.Equal(TenantDataScopeKind.Tenant, queries.Scope!.Value.Kind);
        Assert.Null(result.Value!.Filter.AgentStaffId);
    }

    [Theory]
    [InlineData(Roles.TenantAdmin)]
    [InlineData(Roles.Agent)]
    public async Task A_tier_a_workspace_is_refused_before_any_query_runs(string role)
    {
        var queries = new RecordingQueries();
        var service = Service(queries, new FakeCurrentUser(role, Tier.A, userId: AnaId));

        var result = await service.LoadAsync();

        Assert.False(result.Ok);
        Assert.Equal(BusinessIntelligenceService.TierBRequiredMessage, result.Message);
        Assert.Null(queries.Scope);
    }

    private static BusinessIntelligenceService Service(IBusinessIntelligenceQueries queries, FakeCurrentUser user) =>
        new(queries, new TenantAccessPolicy(user), new FixedClock(), new DefaultPipelineStageProvider(), user);

    private sealed class RecordingQueries : IBusinessIntelligenceQueries
    {
        public TenantDataScope? Scope { get; private set; }
        public Guid? CaseAgentFilter { get; private set; }
        public Guid? ExcludedCaseSubjectStaffId { get; private set; }

        public Task<BiRecords> LoadAsync(
            TenantDataScope scope, Guid? caseAgentFilter = null, Guid? excludedCaseSubjectStaffId = null)
        {
            Scope = scope;
            CaseAgentFilter = caseAgentFilter;
            ExcludedCaseSubjectStaffId = excludedCaseSubjectStaffId;
            return Task.FromResult(new BiRecords([], [], [], [], []));
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
    }
}
