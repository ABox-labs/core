using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Pipelines;

namespace ABox.Messages.Bus.Routes;

internal sealed record RouteStep(Pipeline Pipeline, IReadOnlyList<HandlerMatch> Handlers, HandlerMatch? Responder);
