using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft.Children;

internal sealed class OwnSingletons: IDisposable, IAsyncDisposable
{
    private readonly Stack<object> created = new();

    public void Dispose()
    {
        while(Next() is { } instance)
        {
            (instance as IDisposable)?.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        while(Next() is { } instance)
        {
            if(instance is IAsyncDisposable async)
            {
                await async.DisposeAsync().ConfigureAwait(false);
            }
            else
            {
                (instance as IDisposable)?.Dispose();
            }
        }
    }

    internal ServiceDescriptor Track(ServiceDescriptor descriptor)
    {
        if(descriptor.Lifetime != ServiceLifetime.Singleton || descriptor.ServiceType.IsGenericTypeDefinition)
        {
            return descriptor;
        }
        if(descriptor.IsKeyedService)
        {
            return descriptor.KeyedImplementationInstance is not null
                ? descriptor
                : ServiceDescriptor.KeyedSingleton(descriptor.ServiceType, descriptor.ServiceKey, (provider, key) => Keep(
                    descriptor.KeyedImplementationFactory?.Invoke(provider, key)
                    ?? ActivatorUtilities.CreateInstance(provider, descriptor.KeyedImplementationType!)));
        }
        return descriptor.ImplementationInstance is not null
            ? descriptor
            : ServiceDescriptor.Singleton(descriptor.ServiceType, provider => Keep(
                descriptor.ImplementationFactory?.Invoke(provider)
                ?? ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!)));
    }

    private object Keep(object instance)
    {
        lock(created)
        {
            created.Push(instance);
        }
        return instance;
    }

    private object? Next()
    {
        lock(created)
        {
            return created.Count > 0 ? created.Pop() : null;
        }
    }
}
