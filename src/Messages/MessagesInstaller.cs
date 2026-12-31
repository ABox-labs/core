using ABox.Composition.Installers;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Bus;
using ABox.Messages.Bus.Routes;
using ABox.Messages.Bus.Scopes;
using ABox.Messages.Catalog;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.Types;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ABox.Messages;

public sealed class MessagesInstaller: Installer
{
    protected override void Install(IServiceCollection services)
    {
        PipelineDefaults.Of(services);
        services.TryAddSingleton<MessageKeys>();
        services.AddSingleton(provider => new MessageCatalog(
            provider.GetRequiredService<TypesOf>(), provider.GetRequiredService<MessageKeys>()));
        services.AddScoped(provider => new Router(
            provider, provider.GetServices<PipelineDefinition>(), provider.GetRequiredService<PipelineDefaults>()));
        services.AddScoped(provider => new MessageSender(provider.GetRequiredService<Router>()));
        services.AddScoped<ScopeContext>();
        services.AddScoped(provider => new MessageBus(
            provider, provider.GetRequiredService<MessageSender>(), provider.GetRequiredService<ScopeContext>()));
        services.AddScoped<IBus>(provider => provider.GetRequiredService<MessageBus>());
        services.AddTypesOf(typeof(Validator<>));
        services.AddTypesOf(typeof(BeforeHook<>));
        services.AddTypesOf(typeof(AfterHook<>));
    }
}
