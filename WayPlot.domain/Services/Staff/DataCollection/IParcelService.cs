using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;

namespace WayPlot.domain.Services.Staff.DataCollection;

/// <summary>
/// The parcel surface ParcelMapPresenter needs, so the same screen can talk to the in-process
/// service or to WayPlot.api. Mirrors <see cref="ParcelService"/> exactly: same names, parameters
/// and return types, and the same ServiceResult messages, because the messages are the UI text.
/// Photos are deliberately absent: they keep their direct database path.
/// </summary>
public interface IParcelService
{
    Task<ServiceResult<OwnerDto>> CreateOwnerAsync(CreateOwnerRequest request);
    Task<ServiceResult<OwnerDto>> UpdateOwnerAsync(UpdateOwnerRequest request);
    Task<ServiceResult<bool>> ArchiveOwnerAsync(Guid ownerId);
    Task<ServiceResult<IReadOnlyList<OwnerDto>>> ListOwnersAsync();
    Task<ServiceResult<IReadOnlyList<ParcelAgentOption>>> ListActiveAgentsAsync();
    Task<ServiceResult<ParcelDto>> CreateAsync(CreateParcelRequest request);
    Task<ServiceResult<ParcelDto>> UpdateAsync(UpdateParcelRequest request);
    Task<ServiceResult<ParcelDto>> ChangePriceAsync(ChangeParcelPriceRequest request);
    Task<ServiceResult<ParcelDto>> ReassignAsync(ReassignParcelRequest request);
    Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId);
    Task<ServiceResult<IReadOnlyList<ParcelDto>>> ListAsync();
    Task<ServiceResult<IReadOnlyList<ParcelFilterOption>>> ListFilterOptionsAsync();
    Task<ServiceResult<ParcelDto>> GetAsync(Guid id);
}
