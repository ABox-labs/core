using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace ABox.Messages.Behaviours.Hooks;

public abstract class AfterHook<TMessage>: IAfterHook where TMessage : class
{
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Task AfterAsync(IEnvelope<TMessage> envelope, IMessageResult outcome);

    private protected virtual IMessageResult OutcomeOf(Envelope envelope)
    {
        return EnvelopeResults.Untyped(envelope);
    }

    private protected virtual bool HasNoOutcome(Envelope envelope)
    {
        return false;
    }

    Task IAfterHook.CallAsync(Envelope envelope)
    {
        return HasNoOutcome(envelope) ? Task.CompletedTask : AfterAsync((IEnvelope<TMessage>)envelope, OutcomeOf(envelope));
    }
}

public abstract class AfterHook<TMessage, TResponse>: AfterHook<TMessage> where TMessage : class, IMessage<TResponse>
{
    public abstract Task AfterAsync(IEnvelope<TMessage> envelope, Result<TResponse> outcome);

    public sealed override Task AfterAsync(IEnvelope<TMessage> envelope, IMessageResult outcome)
    {
        return AfterAsync(envelope, (Result<TResponse>)outcome);
    }

    private protected sealed override IMessageResult OutcomeOf(Envelope envelope)
    {
        return EnvelopeResults.Of<TResponse>(envelope);
    }

    private protected sealed override bool HasNoOutcome(Envelope envelope)
    {
        return envelope.State == EnvelopeState.Accepted && !envelope.OutcomeOfResponder;
    }
}
