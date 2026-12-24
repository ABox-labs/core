using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;

namespace ABox.Messages.Behaviours.Validators;

public abstract class Validator<TMessage>: IValidator where TMessage : class
{
    public virtual TriggerScope? Scope => null;

    public virtual int Priority => 0;

    public abstract Error? Validate(IEnvelope<TMessage> envelope);

    Error? IValidator.Validate(Envelope envelope)
    {
        return Validate((IEnvelope<TMessage>)envelope);
    }
}
