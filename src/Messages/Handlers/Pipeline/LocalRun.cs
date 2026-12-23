namespace ABox.Messages.Handlers;

internal sealed record LocalRun(Pipeline Pipeline, IReadOnlyList<RouteHandler> Handlers, RouteHandler? Responder);
