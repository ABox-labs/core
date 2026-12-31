using System.Reflection;
using ABox.Messages.Envelopes;

namespace ABox.Messages.Pipelines.Stages;

internal sealed class MessageStages
{
    internal MessageStages(Type message)
    {
        Message = message;
        Create = Typed<Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope>>(
            nameof(CreateEnvelope), message);
    }

    internal Type Message { get; }
    internal Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope> Create { get; }
    internal IReadOnlyList<Type> Validators { get; init; } = [];
    internal IReadOnlyList<Type> BeforeHooks { get; init; } = [];
    internal IReadOnlyList<Type> AfterHooks { get; init; } = [];

    private static TDelegate Typed<TDelegate>(string method, Type message) where TDelegate : Delegate
    {
        return (TDelegate)typeof(MessageStages)
            .GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(message)
            .CreateDelegate(typeof(TDelegate));
    }

    private static Envelope CreateEnvelope<TMessage>(
        object message, Envelope? parent, IServiceProvider services, CancellationToken ct) where TMessage : class
    {
        return new MessageEnvelope<TMessage>((TMessage)message, parent, services, ct);
    }
}
