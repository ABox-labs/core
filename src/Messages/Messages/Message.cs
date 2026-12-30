namespace ABox.Messages.Messages;

public abstract record Message: IMessage
{
    public virtual string? Key => null;

    public virtual Effect Effect => Effect.Write;
}

public abstract record Message<TResponse>: Message, IMessage<TResponse>;
