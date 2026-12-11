using WayPlot.domain.Common;
using WayPlot.domain.Services.Admin;
using WayPlot.Api.Auth;
using WayPlot.domain.Contracts.MainTransaction;

namespace WayPlot.Api.Admin;

/// <summary>IPipelineConfigService over WayPlot.api through <see cref="ApiCall"/>.</summary>
public sealed class ApiPipelineConfigService(HttpClient http, AuthClient auth) : IPipelineConfigService
{
    private const string BaseRoute = "api/v1/pipeline/config";

    private readonly ApiCall call = new(http, auth);

    public Task<ServiceResult<PipelineStageConfigSnapshot>> GetAsync() =>
        call.SendAsync<PipelineStageConfigSnapshot>(HttpMethod.Get, BaseRoute);

    public Task<ServiceResult<PipelineStageAdminSnapshot>> GetAllForAdminAsync() =>
        call.SendAsync<PipelineStageAdminSnapshot>(HttpMethod.Get, $"{BaseRoute}/admin");

    public Task<ServiceResult<PipelineStageConfigSnapshot>> SaveAsync(PipelineStageSaveRequest request) =>
        call.SendAsync<PipelineStageConfigSnapshot>(HttpMethod.Put, BaseRoute, request);
}
