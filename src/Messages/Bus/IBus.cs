using ABox.Messages.Envelopes;
using ABox.Messages.Messages;

namespace ABox.Messages.Bus;

public interface IBus
{
    Task<Envelope<TResponse>> Send<TResponse>(IMessage<TResponse> message, CancellationToken ct = default);

    Task<Envelope<Unit>> Send(IMessage message, CancellationToken ct = default);
}
