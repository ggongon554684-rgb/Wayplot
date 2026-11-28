using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.DataCollection;

namespace WayPlot.domain.Services.Intelligence;

/// <summary>
/// Read-only load of the Tier B dashboard. The scope comes from the same TenantAccessPolicy every
/// other service uses, so a Tenant Admin sees the workspace, a Branch Manager sees only its branch
/// and an Agent never reaches this screen. Stage names and order come from IPipelineStageProvider.
/// Nothing is written: the dashboard has no side effects.
/// </summary>
public sealed class BusinessIntelligenceService(
    IBusinessIntelligenceQueries queries,
    TenantAccessPolicy access,
    IClock clock,
    IPipelineStageProvider pipelineStages)
{
    public async Task<ServiceResult<BiSnapshot>> LoadAsync(BiFilter? filter = null)
    {
        var scope = access.GetDataReadScope("business intelligence");
        if (!scope.Ok)
            return ServiceResult<BiSnapshot>.Fail(scope.Message);
        var dataScope = scope.Value;

        try
        {
            await pipelineStages.EnsureLoadedAsync();
            var records = await queries.LoadAsync(dataScope);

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
                    records.Staff, stages),
                filter ?? BiFilter.Default,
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
