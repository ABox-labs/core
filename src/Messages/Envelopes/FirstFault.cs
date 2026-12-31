using System.Runtime.ExceptionServices;

namespace ABox.Messages.Envelopes;

internal sealed class FirstFault(Envelope envelope)
{
    private ExceptionDispatchInfo? first;

    internal void Add(Exception exception)
    {
        if(first is not null)
        {
            return;
        }
        envelope.Fault(exception);
        first = ExceptionDispatchInfo.Capture(exception);
    }

    internal Exception? Exception => first?.SourceException;

    internal void ThrowIfCanceled()
    {
        if(Exception is OperationCanceledException && envelope.Cancellation.IsCancellationRequested)
        {
            ThrowIfAny();
        }
    }

    internal void ThrowIfAny()
    {
        first?.Throw();
    }
}
