using System.Runtime.ExceptionServices;
using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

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

    internal void ThrowIfAny()
    {
        first?.Throw();
    }
}
