using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

public sealed class InlineRunner: IRunner
{
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        return run(envelope);
    }
}
