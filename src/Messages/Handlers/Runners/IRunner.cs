using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public interface IRunner
{
    Task RunAsync(Envelope envelope, Func<Envelope, Task> run);
}
