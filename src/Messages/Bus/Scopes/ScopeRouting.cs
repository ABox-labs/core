using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Bus.Scopes;

public static class ScopeRouting
{
    public static IDisposable JoinRouter(this IServiceProvider scope)
    {
        if(scope is null)
        {
            throw new ArgumentNullException(nameof(scope));
        }
        return scope.GetService<MessageBus>() is { } bus ? bus.Join() : new Unsubscribe(() => { });
    }
}
