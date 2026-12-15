using WayPlot.domain.Entities;

namespace WayPlot.domain.Repositories.Admin.DealsPayments;

public interface ILandownerPayoutRepository
{
    /// <summary>Payouts for one deal, newest first.</summary>
    Task<IReadOnlyList<LandownerPayout>> ListByDealAsync(Guid dealId);
    void Add(LandownerPayout payout);
}
