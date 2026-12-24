namespace ABox.Messages.Messages;

public abstract record Message: IMessage
{
    public virtual string Key => MessageKeys.Of(GetType());

    public virtual Effect Effect => Effect.Write;
}

public abstract record Message<TResponse>: Message, IMessage<TResponse>;
