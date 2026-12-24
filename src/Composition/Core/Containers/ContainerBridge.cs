using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Containers;

public abstract class ContainerBridge
{
    protected internal abstract IServiceProvider Build(IServiceCollection services);

    protected internal virtual IServiceProvider CreateChild(IServiceProvider parent, IServiceCollection replacements)
    {
        throw new NotSupportedException(
            $"The container of {GetType().Name} cannot replace services in a child scope. Select one that can, for example with AutofacBridge.");
    }
}
