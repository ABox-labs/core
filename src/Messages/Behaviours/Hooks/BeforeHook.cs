using ABox.Messages.Envelopes;

namespace ABox.Messages.Behaviours.Hooks;

public abstract class BeforeHook<TMessage>: IBeforeHook where TMessage : class
{
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task<TMessage> BeforeAsync(IEnvelope<TMessage> envelope);

    async Task<object> IBeforeHook.CallAsync(Envelope envelope)
    {
        return await BeforeAsync((IEnvelope<TMessage>)envelope);
    }
}
