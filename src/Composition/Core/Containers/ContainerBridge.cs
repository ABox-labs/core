using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Containers;

[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class ContainerBridge
{
    private protected ContainerBridge()
    {
    }

    protected internal abstract IServiceProvider CreateChild(IServiceProvider parent, IServiceCollection registrations);

    internal abstract IServiceProvider Build(IServiceCollection services, IReadOnlyList<ContainerRule> rules);
}

public abstract class ContainerBridge<TBuilder>(IServiceProviderFactory<TBuilder> factory): ContainerBridge where TBuilder : class
{
    internal sealed override IServiceProvider Build(IServiceCollection services, IReadOnlyList<ContainerRule> rules)
    {
        TBuilder builder = factory.CreateBuilder(services);
        foreach(ContainerRule rule in rules)
        {
            rule.Apply(builder);
        }
        return factory.CreateServiceProvider(builder);
    }
}
