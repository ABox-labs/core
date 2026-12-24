namespace ABox.Messages.Messages;

public abstract record Command<TResponse>: Message<TResponse>, ICommand<TResponse>;
