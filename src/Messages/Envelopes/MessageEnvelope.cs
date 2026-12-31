namespace ABox.Messages.Envelopes;

public sealed class MessageEnvelope<TMessage>: Envelope, IEnvelope<TMessage> where TMessage : class
{
    internal MessageEnvelope(
        TMessage message, Envelope? parent, IServiceProvider services, CancellationToken cancellation)
        : base(parent, services, cancellation)
    {
        Message = message ?? throw new ArgumentNullException(nameof(message));
        Original = message;
    }

    public new TMessage Message { get; private set; }
    public TMessage Original { get; }
    protected override object UntypedMessage => Message;

    public override Envelope InScope(IServiceProvider services)
    {
        return new MessageEnvelope<TMessage>(
            Message, Parent, services ?? throw new ArgumentNullException(nameof(services)), Cancellation);
    }

    internal override void RestoreOriginal()
    {
        Message = Original;
    }

    internal override object OriginalMessage => Original;

    internal override void Replace(object message)
    {
        Message = message as TMessage ?? throw new InvalidOperationException(
            $"A Before hook returned {message?.GetType().Name ?? "null"} "
            + $"for {typeof(TMessage).Name}. "
            + $"Return a {typeof(TMessage).Name}: the same message, or a copy made with 'with'.");
    }
}
