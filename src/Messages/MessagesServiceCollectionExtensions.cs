using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Microsoft.Extensions.DependencyInjection;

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
                + "Give the second pipeline a narrower message type, or other filters with Where or Filter.");
        }
        services.AddSingleton(definition);
        return services;
    }

    public static bool HasPipeline(this IServiceCollection services, Type message)
    {
        return services.Any(d => d.ImplementationInstance is PipelineDefinition definition && definition.Message == message);
    }

    public static IServiceCollection StopOnThrow(this IServiceCollection services, ThrowStop throwStop)
    {
        PipelineDefaults.Of(services).ThrowStop = throwStop;
        return services;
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
        PipelineDefaults defaults = PipelineDefaults.Of(services);
        defaults.DefaultPipeline = definition;
        defaults.WithoutDefaultPipeline = false;
        return services;
    }

    public static IServiceCollection WithoutDefaultPipeline(this IServiceCollection services)
    {
        PipelineDefaults defaults = PipelineDefaults.Of(services);
        defaults.DefaultPipeline = null;
        defaults.WithoutDefaultPipeline = true;
        return services;
    }
}
