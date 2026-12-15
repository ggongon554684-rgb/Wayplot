using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;

namespace WayPlot.domain.Services.Admin.DataCollection;

/// <summary>Parcel price changes and archive. Tenant Admin only.</summary>
public interface IParcelAdminService
{
    Task<ServiceResult<ParcelDto>> ChangePriceAsync(ChangeParcelPriceRequest request);
    Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId);
}
