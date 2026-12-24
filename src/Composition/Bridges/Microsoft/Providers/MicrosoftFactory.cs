using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft.Providers;

internal sealed class MicrosoftFactory(ServiceProviderOptions options): IServiceProviderFactory<IServiceCollection>
{
    public IServiceCollection CreateBuilder(IServiceCollection services)
    {
        return services;
    }

    public IServiceProvider CreateServiceProvider(IServiceCollection containerBuilder)
    {
        return ProviderOf(containerBuilder, options);
    }

    internal static ServiceProvider ProviderOf(IServiceCollection services, ServiceProviderOptions options)
    {
        services.AddSingleton(new RegisteredServices([.. services]));
        return services.BuildServiceProvider(options);
    }
}
