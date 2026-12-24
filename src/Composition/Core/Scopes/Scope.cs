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

    public OwnedScope CreateChild()
    {
        IServiceScope child = Services.CreateScope();
        return new OwnedScope(bridge, child.ServiceProvider, child);
    }

    public OwnedScope CreateChild(Action<Registrations> replace)
    {
        ServiceCollection replacements = new ServiceCollection();
        (replace ?? throw new ArgumentNullException(nameof(replace)))(new Registrations(replacements));
        IServiceProvider child = bridge.CreateChild(Services, replacements);
        return new OwnedScope(bridge, child, child);
    }
}
