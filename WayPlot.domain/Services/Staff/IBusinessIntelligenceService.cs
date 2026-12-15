using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff;

namespace WayPlot.domain.Services.Staff;

/// <summary>
/// Contract for the Tier B Business Intelligence / My Performance dashboard.
/// Implemented by <see cref="BusinessIntelligenceService"/> in-process and by
/// ApiBusinessIntelligenceService over WayPlot.api.
/// </summary>
public interface IBusinessIntelligenceService
{
    bool IsPersonalScope { get; }
    Task<ServiceResult<BiSnapshot>> LoadAsync(BiFilter? filter = null);
}
