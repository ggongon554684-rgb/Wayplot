using WayPlot.domain.Common;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.Staff.MainTransaction;

namespace WayPlot.Api.Admin;

/// <summary>IPipelineConfigService over WayPlot.api through <see cref="ApiCall"/>.</summary>
public sealed class ApiPipelineConfigService(
    HttpClient http,
    AuthClient auth,
    IPipelineStageProvider? pipelineStages = null) : IPipelineConfigService
{
    private const string BaseRoute = "api/v1/pipeline/config";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<PipelineStageConfigSnapshot>> GetAsync() =>
        call.SendAsync<PipelineStageConfigSnapshot>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<PipelineStageAdminSnapshot>> GetAllForAdminAsync() =>
        call.SendAsync<PipelineStageAdminSnapshot>(HttpMethod.Get, $"{BaseRoute}/admin");

    public async Task<ServiceResult<PipelineStageConfigSnapshot>> SaveAsync(PipelineStageSaveRequest request)
    {
        var result = await call.SendAsync<PipelineStageConfigSnapshot>(HttpMethod.Put, BaseRoute, request);
        if (result.Ok)
            pipelineStages?.Invalidate();
        return result;
    }
}
