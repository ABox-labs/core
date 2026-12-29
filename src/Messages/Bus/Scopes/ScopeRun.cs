namespace ABox.Messages.Bus.Scopes;

internal sealed record ScopeRun(int Position, Type Sent, object Message);
