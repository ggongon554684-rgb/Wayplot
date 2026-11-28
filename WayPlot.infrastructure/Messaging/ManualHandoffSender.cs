using WayPlot.domain.Interfaces;

namespace WayPlot.infrastructure.Messaging;

/// <summary>
/// The only sender this build has. It touches no network, holds no credentials and always answers
/// <see cref="MessageDelivery.HandedOff"/>, which the campaign service records as an exported row.
/// A real provider implements the same interface and returns <see cref="MessageDelivery.Sent"/> or
/// <see cref="MessageDelivery.Failed"/> without any change to the service.
/// </summary>
internal sealed class ManualHandoffSender : IMessageSender
{
    public Task<MessageSendResult> SendAsync(
        MessageRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Task.FromResult(MessageSendResult.HandedOff);
    }
}
