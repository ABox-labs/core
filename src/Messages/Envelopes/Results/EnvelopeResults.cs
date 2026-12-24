using ABox.Messages.Messages;

namespace ABox.Messages.Envelopes.Results;

internal static class EnvelopeResults
{
    internal const string FaultCode = "Fault";

    internal static IMessageResult Untyped(Envelope envelope)
    {
        return envelope.State switch
        {
            EnvelopeState.Rejected => Failed(envelope.Message.GetType(), envelope.Error!, envelope),
            EnvelopeState.Faulted => Failed(envelope.Message.GetType(), new Error(FaultCode, envelope.Exception!.Message), envelope),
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

    internal static Result OfReactions(Envelope envelope)
    {
        return Untyped(envelope) switch
        {
            { Error: { } error } => ((Result)error).On(envelope),
            _ => Result.Success.On(envelope),
        };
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
        return envelope.State switch
        {
            EnvelopeState.Rejected => ((Result<T>)envelope.Error!).On(envelope),
            EnvelopeState.Faulted => ((Result<T>)new Error(FaultCode, envelope.Exception!.Message)).On(envelope),
            EnvelopeState.Accepted when envelope.Result is Result<T> result => result.On(envelope),
            EnvelopeState.Accepted when envelope.Result is { IsSuccess: false, Error: { } error } => ((Result<T>)error).On(envelope),
            EnvelopeState.Accepted => throw new InvalidOperationException(
                $"The handler of {envelope.Message.GetType().Name} returned "
                + $"{envelope.Result?.GetType().Name ?? "null"}, and the sender expects Result<{typeof(T).Name}>."),
            _ => throw new InvalidOperationException(
                $"Envelope {envelope.Id} is {envelope.State}, so it has no result."),
        };
    }

    private static IMessageResult Failed(Type message, Error error, Envelope envelope)
    {
        return MessageResponses.HasResponse(message) ? ((Result<Unit>)error).On(envelope) : ((Result)error).On(envelope);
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

    internal static Result OfSend(Envelope envelope)
    {
        return envelope.FirstError is { } error ? ((Result)error).On(envelope) : Result.Success.On(envelope);
    }

    internal static Result<TResponse> OfSend<TResponse>(Envelope envelope)
    {
        Type message = envelope.Message.GetType();
        if(envelope.State == EnvelopeState.Rejected)
        {
            return ((Result<TResponse>)envelope.Error!).On(envelope);
        }
        if(envelope.Response is { } response)
        {
            return response switch
            {
                Result<TResponse> value => value.On(envelope),
                { Error: { } error } => ((Result<TResponse>)error).On(envelope),
                _ => throw new InvalidOperationException(
                    $"The responder of {message.Name} returned {response.GetType().Name}, "
                    + $"and the sender expects Result<{typeof(TResponse).Name}>."),
            };
        }
        if(envelope.FirstError is { } failed)
        {
            return ((Result<TResponse>)failed).On(envelope);
        }
        if(typeof(TResponse) == typeof(Unit))
        {
            return ((Result<TResponse>)(object)(Result<Unit>)Unit.Value).On(envelope);
        }
        return new Error(FaultCode,
            $"{message.FullName} returns {typeof(TResponse).Name}, and its run ended before the responder with no error, "
            + "for example a runner swallowed a fault, so the send has no value.");
    }
}
