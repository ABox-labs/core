using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace ABox.Messages.Handlers;

public interface IHandler: IBehaviour;

public interface IHandler<in TMessage>: IHandler where TMessage : class
{
    Task<Result> HandleAsync(IEnvelope<TMessage> envelope);
}

public interface IHandler<in TMessage, TResponse>: IHandler where TMessage : class, IMessage<TResponse>
{
    Task<Result<TResponse>> HandleAsync(IEnvelope<TMessage> envelope);
}
