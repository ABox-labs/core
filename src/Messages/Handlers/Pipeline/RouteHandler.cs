namespace ABox.Messages.Handlers;

sealed record RouteHandler(Type Message, Type Handler);
