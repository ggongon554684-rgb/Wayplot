using WayPlot.domain.Common;
using WayPlot.domain.Common.Exceptions;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using ParcelResult = WayPlot.domain.Common.ServiceResult<WayPlot.domain.Contracts.Staff.DataCollection.ParcelDto>;

namespace WayPlot.domain.Services.Admin.DataCollection;

public sealed class ParcelAdminService(
    ITenantUnitOfWorkFactory uowFactory,
    TenantAccessPolicy access,
    IPipelineStageProvider pipelineStages) : IParcelAdminService
{
    public async Task<ParcelResult> ChangePriceAsync(ChangeParcelPriceRequest request)
    {
        var permission = access.CanChangeParcelPrice();
        if (!permission.Ok)
            return ParcelResult.Fail(permission.Message);
        if (request.Price < 0)
            return ParcelResult.Fail("The price cannot be negative.");
        if (request.ReservationFee < 0)
            return ParcelResult.Fail("The reservation fee cannot be negative.");
        if (request.ReservationFee > request.Price)
            return ParcelResult.Fail("The reservation fee cannot be higher than the price.");

        await using var uow = uowFactory.Create();
        var parcel = await uow.Parcels.GetAsync(request.ParcelId);
        if (parcel is null)
            return ParcelResult.Fail("That parcel was not found or has been archived.");

        parcel.Price = request.Price;
        parcel.ReservationFee = request.ReservationFee;
        try
        {
            await uow.SaveAsync();
        }
        catch (ParcelConcurrencyConflictException)
        {
            return ParcelResult.Fail("This parcel changed while you were editing it. Reload it and try again.");
        }

        return ParcelResult.Success(ParcelService.ToDto(parcel, parcel.Owner), "Parcel price and reservation fee saved.");
    }

    public async Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId)
    {
        var permission = access.CanArchiveParcel();
        if (!permission.Ok)
            return ServiceResult<bool>.Fail(permission.Message);

        await pipelineStages.EnsureLoadedAsync();
        await using var uow = uowFactory.Create();
        var parcel = await uow.Parcels.GetAsync(parcelId);
        if (parcel is null)
            return ServiceResult<bool>.Fail("That parcel was not found or has already been archived.");

        var blockingDeal = (await uow.Deals.ListStatusesByParcelAsync(parcelId))
            .Where(status => status is not (DealStatus.Cancelled or DealStatus.Defaulted))
            .Select(status => (DealStatus?)status)
            .FirstOrDefault();
        if (blockingDeal is { } dealStatus)
            return ServiceResult<bool>.Fail(
                $"Cannot archive parcel \"{parcel.Label}\": it has a deal with status {dealStatus}. Only Cancelled or Defaulted deals permit archiving.");

        var blockingLead = (await uow.Leads.ListStagesByParcelAsync(parcelId))
            .Where(stage => stage is not (LeadStage.Lost or LeadStage.Closed))
            .Select(stage => (LeadStage?)stage)
            .FirstOrDefault();
        if (blockingLead is { } leadStage)
            return ServiceResult<bool>.Fail(
                $"Cannot archive parcel \"{parcel.Label}\": it has a lead at stage " +
                $"{pipelineStages.GetDisplayName(leadStage)}. Every open lead must be " +
                $"{pipelineStages.GetDisplayName(LeadStage.Lost)} first.");

        parcel.IsDeleted = true;
        try
        {
            await uow.SaveAsync();
        }
        catch (ParcelConcurrencyConflictException)
        {
            return ServiceResult<bool>.Fail("This parcel changed while you were archiving it. Reload it and try again.");
        }

        return ServiceResult<bool>.Success(true, $"Parcel \"{parcel.Label}\" archived. Its label remains reserved.");
    }
}
