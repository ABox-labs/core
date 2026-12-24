using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Bus;
using ABox.Messages.Bus.Diagnostics;
using ABox.Messages.Bus.Routes;
using ABox.Messages.Bus.Scopes;
using ABox.Messages.Catalog;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.TypeScan;
using ABox.TypeScan.Types;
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
        if(!MessageTypes.IsMessage(definition.Message))
        {
            throw new ArgumentException(
                $"{definition.Message.FullName} is not a message, so it has no pipeline on the bus. "
                + "A pipeline type implements IMessage, or it is an open generic message type, for example ICommand<>.",
                nameof(builder));
        }
        if(services.Any(d => d.ImplementationInstance is PipelineDefinition other && other.SameTargetAs(definition)))
        {
            throw new InvalidOperationException(
                $"Two pipelines are registered for {definition.Message.FullName} with the same filters, "
                + "so each behaviour of one matches the other in the same way. "
                + "Give the second pipeline a narrower message type, or other filters with Where or Filter. "
                + "AcrossScopes() is not a filter.");
        }
        services.AddSingleton(definition);
        services.AddBus();
        return services;
    }

    public static bool HasPipeline(this IServiceCollection services, Type message)
    {
        return services.Any(d => d.ImplementationInstance is PipelineDefinition definition && definition.Message == message);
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
        services.TryAddSingleton(provider => new Router(
            provider, provider.GetServices<PipelineDefinition>(), provider.GetRequiredService<PipelineDefaults>()));
        services.TryAddSingleton(provider => new ScopeRouter(
            provider.GetService<ILoggerFactory>()?.CreateLogger("Messages.ScopeRouter") ?? NullLogger.Instance));
        services.TryAddSingleton(provider => new MessageSender(
            provider.GetRequiredService<Router>(), provider.GetRequiredService<ScopeRouter>()));
        services.TryAddSingleton(provider => new MessageCatalog(provider.GetService<TypesOf>()));
        services.TryAddSingleton(provider => new SetupDiagnostics(provider, provider.GetRequiredService<Router>()));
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
