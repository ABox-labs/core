using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public interface IBeforeCall: IBehaviour
{
    Task<object> CallAsync(Envelope envelope);
}
