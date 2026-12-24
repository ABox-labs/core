using ABox.Composition.Containers;
using ABox.Composition.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Scopes;

public class Scope
{
    private readonly ContainerBridge bridge;

    internal Scope(ContainerBridge bridge, IServiceProvider services)
    {
        this.bridge = bridge;
        Services = services;
    }

    public IServiceProvider Services { get; }

    public OwnedScope CreateChild(Action<Registrations>? replace = null)
    {
        ServiceCollection services = new ServiceCollection();
        replace?.Invoke(new Registrations(services));
        return new OwnedScope(bridge, bridge.CreateChild(Services, services));
    }
}
