using ABox.Messages.Envelopes;

namespace ABox.Messages.Pipelines;

public interface IRunner
{
    Task RunAsync(Envelope envelope, Func<Envelope, Task> run);
}
