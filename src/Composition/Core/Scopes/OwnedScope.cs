using ABox.Composition.Containers;

namespace ABox.Composition.Scopes;

public sealed class OwnedScope: Scope, IDisposable, IAsyncDisposable
{
    private readonly object owner;

    internal OwnedScope(ContainerBridge bridge, IServiceProvider services, object owner): base(bridge, services)
    {
        this.owner = owner;
    }

    public void Dispose()
    {
        (owner as IDisposable)?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if(owner is IAsyncDisposable asyncOwner)
        {
            await asyncOwner.DisposeAsync().ConfigureAwait(false);
            return;
        }
        Dispose();
    }
}
