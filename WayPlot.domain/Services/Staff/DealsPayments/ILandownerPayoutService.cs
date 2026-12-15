using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Contract for recording and listing landowner payouts on confirmed deals.
/// Implemented by <see cref="LandownerPayoutService"/> in-process and by ApiLandownerPayoutService over WayPlot.api.
/// </summary>
public interface ILandownerPayoutService
{
    Task<ServiceResult<LandownerPayoutsSummary>> ListPayoutsForDealAsync(Guid dealId);
    Task<ServiceResult<LandownerPayoutListItem>> RecordPayoutAsync(RecordLandownerPayoutRequest request);
}
