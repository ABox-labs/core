namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

public interface IValidation : IBehaviour {
    Error? Validate(Envelope envelope);
}
