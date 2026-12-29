namespace ABox.Messages.Bus.Scopes;

public sealed class ScopeContext
{
    public SynchronizationContext? Context { get; set; }

    public string? Group { get; set; }
}
