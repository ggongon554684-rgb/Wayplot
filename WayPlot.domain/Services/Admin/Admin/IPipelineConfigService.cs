using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;

namespace WayPlot.domain.Services.Admin.Admin;

/// <summary>
/// The pipeline stage configuration surface presenters need, so the same screens can talk to the
/// in-process service or to WayPlot.api.
/// </summary>
public interface IPipelineConfigService
{
    Task<ServiceResult<PipelineStageConfigSnapshot>> GetAsync();
    Task<ServiceResult<PipelineStageAdminSnapshot>> GetAllForAdminAsync();
    Task<ServiceResult<PipelineStageConfigSnapshot>> SaveAsync(PipelineStageSaveRequest request);
}
