using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace Messages.Tests;

public abstract class Reaction<TMessage>: IHandler<TMessage> where TMessage : class, IMessage
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public virtual int Priority => 0;

    public abstract Task<Result> HandleAsync(IEnvelope<TMessage> envelope);
}

public abstract class Responder<TMessage, TResponse>: IHandler<TMessage, TResponse> where TMessage : class, IMessage<TResponse>
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public virtual int Priority => 0;

    public abstract Task<Result<TResponse>> HandleAsync(IEnvelope<TMessage> envelope);
}
