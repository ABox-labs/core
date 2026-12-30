namespace ABox.Messages.Messages;

public interface IMessage
{
    Effect Effect { get; }
}

public interface IMessage<TResponse>: IMessage;
