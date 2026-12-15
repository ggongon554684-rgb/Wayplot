using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.Admin;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Services.Staff.BusinessIntelligence;

namespace WayPlot.api.Controllers.Staff.MainTransaction;

/// <summary>
/// Tenant Admin pipeline stage configuration and lead scoring rules endpoints. Deliberately thin:
/// bind the request, call IPipelineConfigService / ILeadScoringRulesService, return the envelope.
/// </summary>
[ApiController]
[Route("api/v1/pipeline/config")]
[Authorize(Roles = Roles.TenantAdmin)]
public sealed class PipelineConfigController(
    IPipelineConfigService pipelineConfig,
    ILeadScoringRulesService scoringRules) : ControllerBase
{
    [HttpGet]
    public async Task<ServiceResultEnvelope<PipelineStageConfigSnapshot>> GetAsync() =>
        ServiceResultEnvelope<PipelineStageConfigSnapshot>.From(await pipelineConfig.GetAsync());

    [HttpGet("admin")]
    public async Task<ServiceResultEnvelope<PipelineStageAdminSnapshot>> GetAllForAdminAsync() =>
        ServiceResultEnvelope<PipelineStageAdminSnapshot>.From(await pipelineConfig.GetAllForAdminAsync());

    [HttpPut]
    public async Task<ServiceResultEnvelope<PipelineStageConfigSnapshot>> SaveAsync(
        [FromBody] PipelineStageSaveRequest request) =>
        ServiceResultEnvelope<PipelineStageConfigSnapshot>.From(await pipelineConfig.SaveAsync(request));

    [HttpGet("scoring-rules")]
    public async Task<ServiceResultEnvelope<LeadScoringRulesSnapshot>> GetScoringRulesAsync() =>
        ServiceResultEnvelope<LeadScoringRulesSnapshot>.From(await scoringRules.GetAsync());

    [HttpPut("scoring-rules")]
    public async Task<ServiceResultEnvelope<LeadScoringRulesSnapshot>> SaveScoringRulesAsync(
        [FromBody] LeadScoringRulesRequest request) =>
        ServiceResultEnvelope<LeadScoringRulesSnapshot>.From(await scoringRules.SaveAsync(request));
}
