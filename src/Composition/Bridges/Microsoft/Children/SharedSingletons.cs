using ABox.Composition.Microsoft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft.Children;

internal static class SharedSingletons
{
    internal static IEnumerable<ServiceDescriptor> ForChild(IServiceProvider parent)
    {
        IReadOnlyList<ServiceDescriptor> all = parent.GetRequiredService<RegisteredServices>().All;
        return all.Select(descriptor => descriptor.Lifetime == ServiceLifetime.Singleton ? Shared(parent, descriptor, all) : descriptor);
    }

    private static ServiceDescriptor Shared(IServiceProvider parent, ServiceDescriptor descriptor, IReadOnlyList<ServiceDescriptor> all)
    {
        if(descriptor.ServiceType.IsGenericTypeDefinition)
        {
            return IsPartOfPlatform(descriptor)
                ? descriptor
                : throw new InvalidOperationException(
                    $"The Microsoft container cannot share the open generic singleton {descriptor.ServiceType.FullName} with a child scope. "
                    + "Register the closed types, or select a different container.");
        }
        ServiceDescriptor[] same = [.. all.Where(other => other.ServiceType == descriptor.ServiceType && Equals(other.ServiceKey, descriptor.ServiceKey))];
        int position = Array.IndexOf(same, descriptor);
        if(descriptor.IsKeyedService)
        {
            return ServiceDescriptor.KeyedSingleton(descriptor.ServiceType, descriptor.ServiceKey, (_, key) => same.Length == 1
                ? parent.GetRequiredKeyedService(descriptor.ServiceType, key)
                : parent.GetKeyedServices(descriptor.ServiceType, key).ElementAt(position)!);
        }
        return ServiceDescriptor.Singleton(descriptor.ServiceType, _ => same.Length == 1
            ? parent.GetRequiredService(descriptor.ServiceType)
            : parent.GetServices(descriptor.ServiceType).ElementAt(position)!);
    }

    private static bool IsPartOfPlatform(ServiceDescriptor descriptor)
    {
        return descriptor.ServiceType.Namespace?.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal) == true;
    }
}
