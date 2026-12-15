using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.DealsPayments;

namespace WayPlot.domain.Services.Staff.DealsPayments;

/// <summary>
/// Contract for commission rules and commission/referral bonus payouts.
/// Implemented by <see cref="CommissionService"/> in-process and by ApiCommissionService over WayPlot.api.
/// </summary>
public interface ICommissionService
{
    Task<ServiceResult<CommissionRulesSnapshot>> GetRulesAsync();
    Task<ServiceResult<CommissionRulesSnapshot>> SaveRulesAsync(CommissionRulesRequest request);
    Task<ServiceResult<IReadOnlyList<PayoutListItem>>> ListAsync();
    Task<ServiceResult<bool>> ApproveAsync(PayoutKind kind, Guid payoutId);
    Task<ServiceResult<bool>> MarkPaidAsync(PayoutKind kind, Guid payoutId);
}
