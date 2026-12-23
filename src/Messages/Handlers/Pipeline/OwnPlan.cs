namespace ABox.Messages.Handlers;

internal sealed record OwnPlan(IReadOnlyList<RouteHandler> Handlers, RouteHandler? Responder, string? Tie, string? NoHandler);
