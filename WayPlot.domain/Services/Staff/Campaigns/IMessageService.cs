using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.Campaigns;

namespace WayPlot.domain.Services.Staff.Campaigns;

/// <summary>
/// Contract for preparing manual payment-reminder text and recording manual sends.
/// Implemented by <see cref="MessageService"/> in-process and by ApiMessageService over WayPlot.api.
/// </summary>
public interface IMessageService
{
    RuleResult TextPermission();
    Task<ServiceResult<PaymentReminderText>> PreparePaymentReminderAsync(string? signature);
    Task<ServiceResult<bool>> MarkPaymentReminderTextedAsync(string? signature);
}
