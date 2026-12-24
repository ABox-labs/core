using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace ABox.Messages.Bus;

public interface IBus
{
    Task<Result<TResponse>> Send<TResponse>(IMessage<TResponse> message, CancellationToken ct = default);

    Task<Result> Send(IMessage message, CancellationToken ct = default);
}
