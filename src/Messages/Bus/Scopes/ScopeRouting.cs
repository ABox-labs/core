using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Bus.Scopes;

public static class ScopeRouting
{
    public static void JoinRouter(this IServiceProvider scope, string user)
    {
        if(scope is null)
        {
            throw new ArgumentNullException(nameof(scope));
        }
        if(string.IsNullOrWhiteSpace(user))
        {
            throw new ArgumentException("A scope joins the router with the name or the ID of its user.", nameof(user));
        }
        scope.GetRequiredService<MessageBus>().Join(user);
    }
}
