namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

public sealed class InlineRunner : IRunner {
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) => run(envelope);
}
