namespace ABox.Messages.Bus.Scopes;

internal sealed record ScopeRun(Type Sent, int Step, object Message);
