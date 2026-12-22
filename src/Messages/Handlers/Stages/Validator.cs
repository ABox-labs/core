namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

public abstract class Validator<TMessage> : IValidation where TMessage : class {
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Error? Validate(IEnvelope<TMessage> envelope);

    Error? IValidation.Validate(Envelope envelope) => Validate((IEnvelope<TMessage>)envelope);
}
