namespace ABox.Messages.Messages;

public interface IMessage
{
    string? Key { get; }

    Effect Effect { get; }
}

public interface IMessage<TResponse>: IMessage;
