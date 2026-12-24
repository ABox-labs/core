using ABox.Composition.Containers;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Autofac;

public sealed class AutofacBridge(): ContainerBridge<ContainerBuilder>(new AutofacServiceProviderFactory())
{
    protected override IServiceProvider CreateChild(IServiceProvider parent, IServiceCollection registrations)
    {
        object tag = new object();
        ILifetimeScope child = parent.GetRequiredService<ILifetimeScope>()
            .BeginLifetimeScope(tag, builder => builder.Populate(registrations, tag));
        return new AutofacServiceProvider(child);
    }
}
