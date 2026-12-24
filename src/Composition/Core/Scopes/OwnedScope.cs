using ABox.Composition.Containers;

namespace ABox.Composition.Scopes;

public sealed class OwnedScope: Scope, IDisposable, IAsyncDisposable
{
    internal OwnedScope(ContainerBridge bridge, IServiceProvider services): base(bridge, services)
    {
    }

    public void Dispose()
    {
        (Services as IDisposable)?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if(Services is IAsyncDisposable services)
        {
            await services.DisposeAsync().ConfigureAwait(false);
            return;
        }
        Dispose();
    }
}
