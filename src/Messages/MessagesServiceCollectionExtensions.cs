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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ABox.Messages;

public static class MessagesServiceCollectionExtensions
{
    public static IServiceCollection AddPipeline(this IServiceCollection services, PipelineBuilder builder)
    {
        if(builder is null)
        {
            throw new ArgumentNullException(nameof(builder));
        }
        PipelineDefinition definition = builder.Definition();
        PipelineDefinition.CheckMessage(definition);
        PipelineDefinition.CheckTarget(definition, services.Select(DefinitionOf).OfType<PipelineDefinition>());
        services.AddSingleton(definition);
        services.AddBus();
        return services;
    }

    public static bool HasPipeline(this IServiceCollection services, Type message)
    {
        return services.Any(d => DefinitionOf(d)?.Message == message);
    }

    private static PipelineDefinition? DefinitionOf(ServiceDescriptor service)
    {
        return service.IsKeyedService ? null
            : service.ServiceType == typeof(PipelineBuilder) ? (service.ImplementationInstance as PipelineBuilder)?.Definition()
            : service.ImplementationInstance as PipelineDefinition;
    }

    public static IServiceCollection StopOnThrow(this IServiceCollection services, ThrowStop throwStop)
    {
        DefaultsOf(services).ThrowStop = throwStop;
        return services.AddBus();
    }

    public static IServiceCollection AddDefaultPipeline(this IServiceCollection services, PipelineBuilder builder)
    {
        PipelineDefinition definition = (builder ?? throw new ArgumentNullException(nameof(builder))).Definition();
        if(definition.Message != typeof(IMessage))
        {
            throw new ArgumentException(
                $"The default pipeline takes each message, so its type is IMessage, not {definition.Message.FullName}. "
                + "Use new PipelineBuilder<IMessage>().",
                nameof(builder));
        }
        PipelineDefaults defaults = DefaultsOf(services);
        defaults.DefaultPipeline = definition;
        defaults.WithoutDefaultPipeline = false;
        return services.AddBus();
    }

    public static IServiceCollection WithoutDefaultPipeline(this IServiceCollection services)
    {
        PipelineDefaults defaults = DefaultsOf(services);
        defaults.DefaultPipeline = null;
        defaults.WithoutDefaultPipeline = true;
        return services.AddBus();
    }

    private static PipelineDefaults DefaultsOf(IServiceCollection services)
    {
        if(services.Select(d => d.ImplementationInstance).OfType<PipelineDefaults>().FirstOrDefault() is { } found)
        {
            return found;
        }
        PipelineDefaults defaults = new PipelineDefaults();
        services.AddSingleton(defaults);
        return defaults;
    }

    public static IServiceCollection AddBus(this IServiceCollection services)
    {
        DefaultsOf(services);
        services.TryAddScoped(provider => new Router(
            provider,
            provider.GetServices<PipelineDefinition>()
                .Concat(provider.GetServices<PipelineBuilder>().Select(builder => builder.Definition())),
            provider.GetRequiredService<PipelineDefaults>()));
        services.TryAddSingleton(provider => new ScopeRouter(
            provider.GetService<ILoggerFactory>()?.CreateLogger("Messages.ScopeRouter") ?? NullLogger.Instance));
        services.TryAddScoped(provider => new MessageSender(
            provider.GetRequiredService<Router>(), provider.GetRequiredService<ScopeRouter>()));
        services.TryAddSingleton(provider => new MessageCatalog(provider.GetService<TypesOf>()));
        services.TryAddScoped<ScopeContext>();
        services.TryAddScoped(provider => new MessageBus(
            provider,
            provider.GetRequiredService<MessageSender>(),
            provider.GetRequiredService<ScopeRouter>(),
            provider.GetRequiredService<ScopeContext>()));
        services.TryAddScoped<IBus>(provider => provider.GetRequiredService<MessageBus>());
        if(services.Any(d => !d.IsKeyedService && d.ImplementationInstance is TypesOf))
        {
            services.AddTypesOf(typeof(Validator<>));
            services.AddTypesOf(typeof(BeforeHook<>));
            services.AddTypesOf(typeof(AfterHook<>));
        }
        return services;
    }
}
