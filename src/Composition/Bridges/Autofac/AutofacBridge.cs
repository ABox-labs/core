using ABox.Composition.Containers;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Autofac;

public sealed class AutofacBridge(Action<ContainerBuilder> configure): ContainerBridge
{
    public AutofacBridge(): this(_ => { })
    {
    }

    protected override IServiceProvider Build(IServiceCollection services)
    {
        AutofacServiceProviderFactory factory = new AutofacServiceProviderFactory(configure);
        return factory.CreateServiceProvider(factory.CreateBuilder(services));
    }

    protected override IServiceProvider CreateChild(IServiceProvider parent, IServiceCollection replacements)
    {
        object tag = new object();
        return new AutofacServiceProvider(parent.GetRequiredService<ILifetimeScope>()
            .BeginLifetimeScope(tag, builder => builder.Populate(replacements, tag)));
    }
}
