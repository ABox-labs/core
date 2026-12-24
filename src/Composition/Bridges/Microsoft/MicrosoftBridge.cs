using ABox.Composition.Containers;
using ABox.Composition.Microsoft.Children;
using ABox.Composition.Microsoft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft;

public sealed class MicrosoftBridge(ServiceProviderOptions options): ContainerBridge<IServiceCollection>(new MicrosoftFactory(options))
{
    public MicrosoftBridge(): this(new ServiceProviderOptions())
    {
    }

    protected override IServiceProvider CreateChild(IServiceProvider parent, IServiceCollection registrations)
    {
        return new ChildProvider(parent, registrations, options);
    }
}
