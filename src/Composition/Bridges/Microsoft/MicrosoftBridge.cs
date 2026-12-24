using ABox.Composition.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft;

public sealed class MicrosoftBridge(ServiceProviderOptions options): ContainerBridge
{
    public MicrosoftBridge(): this(new ServiceProviderOptions())
    {
    }

    protected override IServiceProvider Build(IServiceCollection services)
    {
        return services.BuildServiceProvider(options);
    }
}
