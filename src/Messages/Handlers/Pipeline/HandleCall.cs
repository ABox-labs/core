using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

internal interface IHandleCall
{
    Task<IMessageResult> CallAsync(object handler, Envelope envelope);
}

internal sealed class HandleCall<TMessage, TResponse>: IHandleCall where TMessage : class, IMessage<TResponse>
{
    public async Task<IMessageResult> CallAsync(object handler, Envelope envelope)
    {
        return await ((IHandler<TMessage, TResponse>)handler).HandleAsync((IEnvelope<TMessage>)envelope);
    }
}

internal sealed class ReactionCall<TMessage>: IHandleCall where TMessage : class
{
    public async Task<IMessageResult> CallAsync(object handler, Envelope envelope)
    {
        return await ((IHandler<TMessage>)handler).HandleAsync((IEnvelope<TMessage>)envelope);
    }
}

internal static class HandleCalls
{
    internal static IHandleCall For(RouteHandler handler)
    {
        return (IHandleCall)Activator.CreateInstance(MessageTypes.ResponseOfHandler(handler.Handler, handler.Message) is { } response
            ? typeof(HandleCall<,>).MakeGenericType(handler.Message, response)
            : typeof(ReactionCall<>).MakeGenericType(handler.Message))!;
    }
}
