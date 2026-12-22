namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

public interface IAfterCall : IBehaviour {
    Task CallAsync(Envelope envelope);
}
