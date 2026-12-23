using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

internal sealed record ScopeRun(
    Pipeline Pipeline,
    object Message,
    IReadOnlyList<RouteHandler> Handlers,
    RouteHandler? Responder)
{
    internal Task<Envelope> RunInAsync(Bus target)
    {
        return target.InOwnContext(() => Pipeline.RunAsync(
            Message, target.Services, CancellationToken.None, Handlers, Responder));
    }
}
