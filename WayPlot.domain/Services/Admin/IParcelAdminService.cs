using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff;

namespace WayPlot.domain.Services.Admin;

/// <summary>Parcel price changes and archive. Tenant Admin only.</summary>
public interface IParcelAdminService
{
    Task<ServiceResult<ParcelDto>> ChangePriceAsync(ChangeParcelPriceRequest request);
    Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId);
}
