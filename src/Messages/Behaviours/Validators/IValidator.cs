using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;

namespace ABox.Messages.Behaviours.Validators;

public interface IValidator: IBehaviour
{
    Error? Validate(Envelope envelope);
}
