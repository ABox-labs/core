namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

public interface IRunner {
    Task RunAsync(Envelope envelope, Func<Envelope, Task> run);
}
