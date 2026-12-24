namespace ABox.Messages.Messages;

public interface ICommand: IMessage;

public interface ICommand<TResponse>: ICommand, IMessage<TResponse>;
