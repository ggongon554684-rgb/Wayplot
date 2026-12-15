using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;

namespace WayPlot.domain.Services.Staff.BusinessIntelligence;

/// <summary>
/// Read-only load of the Tier B dashboard. The scope comes from the same TenantAccessPolicy every
/// other service uses, so a Tenant Admin sees the workspace and a Branch Manager sees only its branch.
/// An Agent reaches the same numbers only through their own staff ID: the agent filter is forced to the
/// caller, and asking for anybody else is refused here rather than hidden by the navigation.
/// Stage names and order come from IPipelineStageProvider. Nothing is written.
/// </summary>
public sealed class BusinessIntelligenceService(
    IBusinessIntelligenceQueries queries,
    TenantAccessPolicy access,
    IClock clock,
    IPipelineStageProvider pipelineStages,
    ICurrentUser user,
    ITenantFeatures? features = null) : IBusinessIntelligenceService
{
    public const string OwnPerformanceOnlyMessage = "Agents can only view their own performance.";
    public const string OwnBranchOnlyMessage = "Branch Managers can view only their own branch.";
    public const string BranchFilterTierCOnlyMessage = "Branch filtering is available only in Tier C.";
    public const string TierBRequiredMessage = "Business intelligence is available only in Tier B and above.";

    /// <summary>True when this session is limited to one person's numbers.</summary>
    public bool IsPersonalScope => user.Role == Roles.Agent;

    public async Task<ServiceResult<BiSnapshot>> LoadAsync(BiFilter? filter = null)
    {
        var scope = access.GetDataReadScope("business intelligence");
        if (!scope.Ok)
            return ServiceResult<BiSnapshot>.Fail(scope.Message);
        var dataScope = scope.Value;
        var hasBusinessIntelligence = features?.BusinessIntelligence ?? (user.Tier is Tier.B or Tier.C);
        if (!hasBusinessIntelligence)
            return ServiceResult<BiSnapshot>.Fail(TierBRequiredMessage);

        var target = filter ?? BiFilter.Default;
        // A custom window must be whole: the dashboard never guesses an open end, and a backwards
        // window would compute nothing while looking like a filter that found no records.
        if (BiRangeRules.InvalidReason(target) is { } rangeError)
            return ServiceResult<BiSnapshot>.Fail(rangeError);

        var hasBranching = features?.Branching ?? (user.Tier == Tier.C);
        if (IsPersonalScope)
        {
            if (user.UserId is not { } staffId)
                return ServiceResult<BiSnapshot>.Fail(
                    "Cannot view your performance: your staff account could not be identified. Sign in again.");
            if (target.AgentStaffId is { } requested && requested != staffId)
                return ServiceResult<BiSnapshot>.Fail(OwnPerformanceOnlyMessage);
            if (target.BranchId is not null)
                return ServiceResult<BiSnapshot>.Fail(OwnPerformanceOnlyMessage);
            target = target with { AgentStaffId = staffId };
        }
        else if (dataScope.Kind == TenantDataScopeKind.Branch)
        {
            if (target.BranchId is { } requestedBranch && requestedBranch != dataScope.BranchId)
                return ServiceResult<BiSnapshot>.Fail(OwnBranchOnlyMessage);
            target = target with { BranchId = null };
        }
        else if (target.BranchId is not null && !hasBranching)
        {
            return ServiceResult<BiSnapshot>.Fail(BranchFilterTierCOnlyMessage);
        }

        try
        {
            await pipelineStages.EnsureLoadedAsync();
            var records = await queries.LoadAsync(
                dataScope,
                target.AgentStaffId,
                IsPersonalScope ? user.UserId : null);

            if (target.BranchId is { } selectedBranchId
                && records.Branches.All(branch => branch.Id != selectedBranchId))
                return ServiceResult<BiSnapshot>.Fail("That branch was not found.");

            var stages = pipelineStages.GetStages()
                .Select(info => Enum.TryParse<LeadStage>(info.Key, out var stage)
                    ? new BiStage(stage, info.Name, info.SortOrder)
                    : null)
                .Where(stage => stage is not null)
                .Select(stage => stage!)
                .ToList();

            var snapshot = BiCalculator.Build(
                new BiSource(
                    records.Deals, records.Leads, records.Commissions, records.ReferralBonuses,
                    records.Staff, stages)
                {
                    ServiceCases = records.ServiceCases,
                    DeletedCampaigns = records.DeletedCampaigns,
                    Campaigns = records.Campaigns,
                    Branches = records.Branches,
                    ShowBranchRollup = hasBranching && dataScope.Kind == TenantDataScopeKind.Tenant,
                    PersonalScope = IsPersonalScope,
                    RedactCaseDetails = access.IsBranchManager
                },
                target,
                clock.UtcNow);
            return ServiceResult<BiSnapshot>.Success(snapshot);
        }
        catch (Exception)
        {
            return ServiceResult<BiSnapshot>.Fail(
                "The dashboard could not be loaded. Check the database connection and try again.");
        }
    }
}
