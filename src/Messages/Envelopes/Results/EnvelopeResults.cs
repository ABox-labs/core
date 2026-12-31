using ABox.Messages.Messages;

namespace ABox.Messages.Envelopes.Results;

internal static class EnvelopeResults
{
    internal static IMessageResult Untyped(Envelope envelope)
    {
        return envelope.State switch
        {
            EnvelopeState.Rejected => Failed(envelope.Message.GetType(), envelope.Error!),
            EnvelopeState.Faulted => Failed(envelope.Message.GetType(), Fault.Of(envelope.Exception!)),
            EnvelopeState.Accepted when envelope.Result is { } result => result,
            _ => throw new InvalidOperationException(
                $"Envelope {envelope.Id} is {envelope.State}, so it has no result."),
        };
    }

    internal static IMessageResult? OutcomeOf(Envelope envelope)
    {
        return envelope.State switch
        {
            EnvelopeState.Rejected or EnvelopeState.Faulted => Untyped(envelope),
            EnvelopeState.Accepted => envelope.Result,
            _ => null,
        };
    }

    internal static Envelope<Unit> OfReactions(Envelope envelope)
    {
        return Untyped(envelope).Error is { } error ? error : Unit.Value;
    }

    internal static IMessageResult Done(Type message)
    {
        return MessageResponses.HasResponse(message) ? (Result<Unit>)Unit.Value : Result.Success;
    }

    internal static IMessageResult Failed(Type message, Error error)
    {
        return MessageResponses.HasResponse(message) ? (Result<Unit>)error : (Result)error;
    }

    internal static Result<T> Of<T>(Envelope envelope)
    {
        return Untyped(envelope) switch
        {
            Result<T> result => result,
            { Error: { } error } => error,
            { } other => throw new InvalidOperationException(
                $"The handler of {envelope.Message.GetType().Name} returned "
                + $"{other.GetType().Name}, and the sender expects Result<{typeof(T).Name}>."),
        };
    }

    internal static void Settle(Envelope envelope)
    {
        if(envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted)
        {
            return;
        }
        Type type = envelope.Message.GetType();
        if(envelope.Response is { } response && envelope.ResponseOfResponder)
        {
            envelope.AcceptResponse(response);
            return;
        }
        envelope.Accept(envelope.Response ?? (envelope.FirstError is { } error ? Failed(type, error) : Done(type)));
    }

    internal static Envelope<Unit> OfSend(Envelope envelope)
    {
        return envelope.FirstError is { } error ? error : Unit.Value;
    }

    internal static Envelope<TResponse> OfSend<TResponse>(Envelope envelope)
    {
        if(envelope.State == EnvelopeState.Rejected)
        {
            return envelope.Error!;
        }
        Type message = envelope.Message.GetType();
        return envelope.Response switch
        {
            Result<TResponse> response => response,
            { Error: { } error } => error,
            { } other => new InvalidOperationException(
                $"The responder of {message.Name} returned {other.GetType().Name}, "
                + $"and the sender expects Result<{typeof(TResponse).Name}>."),
            null when envelope.FirstError is { } error => error,
            null when Unit.Value is TResponse done => done,
            null => new InvalidOperationException(
                $"{message.FullName} returns {typeof(TResponse).Name}, and its run ended before the responder with no error, "
                + "for example a runner swallowed a fault, so the send has no value."),
        };
    }
}
