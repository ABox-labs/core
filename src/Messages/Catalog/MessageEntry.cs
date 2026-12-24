using ABox.Messages.Messages;

namespace ABox.Messages.Catalog;

public sealed record MessageEntry(string Key, Effect Effect, Type Message, Type? Response, bool HasHandler);
