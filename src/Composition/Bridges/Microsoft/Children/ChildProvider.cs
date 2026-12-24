using ABox.Composition.Microsoft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft.Children;

internal sealed class ChildProvider: IKeyedServiceProvider, IDisposable, IAsyncDisposable
{
    private readonly OwnSingletons singletons = new OwnSingletons();
    private readonly AsyncServiceScope scope;

    internal ChildProvider(IServiceProvider parent, IServiceCollection registrations, ServiceProviderOptions options)
    {
        ServiceCollection services = new ServiceCollection();
        foreach(ServiceDescriptor descriptor in SharedSingletons.ForChild(parent).Concat(registrations.Select(singletons.Track)))
        {
            ((IServiceCollection)services).Add(descriptor);
        }
        scope = MicrosoftFactory.ProviderOf(services, options).CreateAsyncScope();
    }

    public object? GetService(Type serviceType)
    {
        return scope.ServiceProvider.GetService(serviceType);
    }

    public object? GetKeyedService(Type serviceType, object? serviceKey)
    {
        return ((IKeyedServiceProvider)scope.ServiceProvider).GetKeyedService(serviceType, serviceKey);
    }

    public object GetRequiredKeyedService(Type serviceType, object? serviceKey)
    {
        return ((IKeyedServiceProvider)scope.ServiceProvider).GetRequiredKeyedService(serviceType, serviceKey);
    }

    public void Dispose()
    {
        scope.Dispose();
        singletons.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await scope.DisposeAsync().ConfigureAwait(false);
        await singletons.DisposeAsync().ConfigureAwait(false);
    }
}
