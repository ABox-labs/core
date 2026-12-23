using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public interface IValidation: IBehaviour
{
    Error? Validate(Envelope envelope);
}
