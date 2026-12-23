namespace ABox.Messages.Handlers;

internal readonly record struct HandlerKey(Type Handler, Type Message);
