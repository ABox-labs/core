using ABox.Messages.Messages;

namespace ABox.Messages.Handlers.Lookup;

internal sealed record HandlerChoice(IReadOnlyList<HandlerMatch> Handlers, HandlerMatch? Responder, string? Tie, string? NoHandler)
{
    internal static HandlerChoice Of(Type message, HandlerSource source)
    {
        IReadOnlyList<HandlerMatch> found = source.For(message);
        if(MessageResponses.ResponseOf(message) is null)
        {
            return new(found, null, null, found.Count == 0 ? NoHandlerText(message, source) : null);
        }
        List<HandlerMatch> responders = [.. found.Where(MessageTypes.IsResponderOf)];
        if(responders.Count == 0)
        {
            return new(found, null, null, NoHandlerText(message, source));
        }
        if(HandlerSource.TieOf(responders, message) is { } tie)
        {
            return new([], null, tie, null);
        }
        HandlerMatch responder = MessageTypes.NearestResponders(responders)[0];
        return new([.. found.Where(h => !MessageTypes.IsResponderOf(h) || h == responder)], responder, null, null);
    }

    internal static string NoHandlerText(Type message, HandlerSource source)
    {
        IReadOnlyList<HandlerMatch> found = source.For(message);
        if(MessageResponses.ResponseOf(message) is { } response && found.Count > 0 && !found.Any(MessageTypes.IsResponderOf))
        {
            return $"{message.FullName} returns {response.Name}, and it has no responder, so its reactions do not run. "
                + $"Add a responder: a class that implements IHandler<{message.Name}, {response.Name}>, "
                + "directly or through a handler base.";
        }
        IReadOnlyList<string> closeFailures = source.CloseFailures(message);
        if(closeFailures.Count > 0)
        {
            return $"{message.FullName} has no handler. " + string.Join(" ", closeFailures)
                + " Change the message, or change the constraints of the open handler.";
        }
        return $"{message.FullName} has no handler. Add one handler for it: "
            + $"a class that implements IHandler<{message.Name}> or IHandler<{message.Name}, TResponse>, "
            + "directly or through a handler base.";
    }
}
