using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace ABox.Messages.Handlers;

public abstract class Handler<TMessage>: IHandler<TMessage> where TMessage : class
{
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task<Result> HandleAsync(IEnvelope<TMessage> envelope);
}

public abstract class Handler<TMessage, TResponse>: IHandler<TMessage, TResponse> where TMessage : class, IMessage<TResponse>
{
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task<Result<TResponse>> HandleAsync(IEnvelope<TMessage> envelope);
}
