using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public interface IAfterCall: IBehaviour
{
    Task CallAsync(Envelope envelope);
}
