namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

public interface IBeforeCall : IBehaviour {
    Task<object> CallAsync(Envelope envelope);
}
