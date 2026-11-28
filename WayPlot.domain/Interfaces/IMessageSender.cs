using WayPlot.domain.Common;

namespace WayPlot.domain.Interfaces;

/// <summary>One message the app wants delivered. The address is already the channel's own address.</summary>
public sealed record MessageRequest(
    MessageKind Kind,
    Guid ContactId,
    Guid? CampaignId,
    Guid? DealId,
    CampaignChannel Channel,
    string Address,
    string? Subject,
    string Body);

/// <summary>
/// What became of the hand-off. <see cref="HandedOff"/> means the app wrote the message into a file a
/// person will send; <see cref="Sent"/> and <see cref="Failed"/> are for a real provider later.
/// </summary>
public enum MessageDelivery { HandedOff, Sent, Failed }

public sealed record MessageSendResult(MessageDelivery Delivery, string? Reason = null)
{
    public static readonly MessageSendResult HandedOff = new(MessageDelivery.HandedOff);

    public static readonly MessageSendResult Sent = new(MessageDelivery.Sent);

    public static MessageSendResult Failed(string reason) => new(MessageDelivery.Failed, reason);
}

/// <summary>
/// The one seam a real provider plugs into. This build has a single implementation that touches no
/// network, so the campaign flow is complete today and a provider can be added without changing it.
/// </summary>
public interface IMessageSender
{
    Task<MessageSendResult> SendAsync(MessageRequest request, CancellationToken cancellationToken = default);
}
