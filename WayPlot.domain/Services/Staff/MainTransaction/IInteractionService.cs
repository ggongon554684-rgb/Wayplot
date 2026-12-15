using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;

namespace WayPlot.domain.Services.Staff.MainTransaction;

/// <summary>
/// The interaction logging and contact-channel surface presenters need, so the same screens can talk
/// to the in-process service or to WayPlot.api.
/// </summary>
public interface IInteractionService
{
    Task<ServiceResult<InteractionListItem>> LogAsync(LogInteractionRequest request);
    Task<ServiceResult<string>> GetContactChannelAsync(Guid leadId, InteractionChannel channel);
    Task<ServiceResult<IReadOnlyList<InteractionListItem>>> ListAsync(Guid? leadId, InteractionType? type);
}
