using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public abstract class BeforeHook<TMessage>: IBeforeCall where TMessage : class
{
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task<TMessage> BeforeAsync(IEnvelope<TMessage> envelope);

    async Task<object> IBeforeCall.CallAsync(Envelope envelope)
    {
        return await BeforeAsync((IEnvelope<TMessage>)envelope);
    }
}
