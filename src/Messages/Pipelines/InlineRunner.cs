using ABox.Messages.Envelopes;

namespace ABox.Messages.Pipelines;

public sealed class InlineRunner: IRunner
{
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        return run(envelope);
    }
}
