using ABox.Messages.Envelopes;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Pipelines;

namespace ABox.Messages.Bus.Scopes;

internal sealed record ScopeRun(
    Pipeline Pipeline,
    object Message,
    IReadOnlyList<HandlerMatch> Handlers,
    HandlerMatch? Responder)
{
    internal Task<Envelope> RunInAsync(MessageBus target)
    {
        return target.InOwnContext(() => Pipeline.RunAsync(
            Message, target.Services, CancellationToken.None, Handlers, Responder));
    }
}
