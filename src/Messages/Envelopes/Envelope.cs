using System.Runtime.CompilerServices;
using ABox.Messages.Envelopes.Results;

namespace ABox.Messages.Envelopes;

public abstract class Envelope
{
    private static long lastId;
    private readonly List<Exception> handlerExceptions = [];
    private int stepStart;

    private protected Envelope(Envelope? parent, IServiceProvider services, CancellationToken cancellation)
    {
        Id = Interlocked.Increment(ref lastId);
        Parent = parent;
        Depth = parent is null ? 0 : parent.Depth + 1;
        Services = services;
        Cancellation = cancellation;
    }

    public long Id { get; }
    public Envelope? Parent { get; }
    public int Depth { get; }
    public EnvelopeState State { get; internal set; }
    public EnvelopeStage Stage { get; internal set; }
    public CancellationToken Cancellation { get; }
    public IServiceProvider Services { get; }
    public IDictionary<string, object?> Items { get; } = new Dictionary<string, object?>();
    public Error? Error { get; private set; }
    public IMessageResult? Result { get; private set; }
    public Exception? Exception { get; private set; }
    public IReadOnlyList<Exception> HandlerExceptions =>
        stepStart == 0 ? handlerExceptions : handlerExceptions.GetRange(stepStart, handlerExceptions.Count - stepStart);
    public object Message => UntypedMessage;
    protected abstract object UntypedMessage { get; }

    public static MessageEnvelope<TMessage> For<TMessage>(
        TMessage message, IServiceProvider services, CancellationToken cancellation = default)
        where TMessage : class
    {
        return new(message, null, services, cancellation);
    }

    public void Reject(Error error)
    {
        if(Stage > EnvelopeStage.BeforeHooks)
        {
            throw new InvalidOperationException(
                $"Envelope {Id} is in stage {Stage}. Reject it in a validator or a Before hook.");
        }
        Error = error ?? throw new ArgumentNullException(nameof(error));
        State = EnvelopeState.Rejected;
    }

    internal bool OutcomeOfResponder { get; private set; }

    internal void Accept(IMessageResult result)
    {
        Result = result;
        Error = result.Error;
        State = EnvelopeState.Accepted;
        OutcomeOfResponder = false;
    }

    internal void AcceptResponse(IMessageResult result)
    {
        Accept(result);
        OutcomeOfResponder = true;
    }

    internal void Restart()
    {
        State = EnvelopeState.Listed;
        Stage = EnvelopeStage.Waiting;
        Result = null;
        Error = null;
        Exception = null;
        OutcomeOfResponder = false;
        stepStart = handlerExceptions.Count;
    }

    internal void EndSteps()
    {
        stepStart = 0;
    }

    internal Error? FirstError { get; private set; }

    internal IMessageResult? Response { get; private set; }

    internal bool ResponseOfResponder { get; private set; }

    internal void KeepResponse(IMessageResult? response)
    {
        Response = response;
        ResponseOfResponder = OutcomeOfResponder;
    }

    internal void KeepError()
    {
        FirstError ??= Error;
    }

    internal void AddHandlerException(Exception exception)
    {
        handlerExceptions.Add(exception);
    }

    internal void Fault(Exception exception)
    {
        Exception = exception;
        State = EnvelopeState.Faulted;
    }

    public abstract Envelope InScope(IServiceProvider services);

    internal abstract void Replace(object message);

    internal abstract void RestoreOriginal();

    internal abstract object OriginalMessage { get; }
}

[Union]
public readonly record struct Envelope<T>: Envelope<T>.IUnionMembers
{
    private Envelope(bool isSuccess, T value, Error? error, Exception? exception, Envelope? source)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        Exception = exception;
        Source = source;
    }

    public bool IsSuccess { get; }
    public T Value { get; }
    public Error? Error { get; }
    public Exception? Exception { get; }
    public Envelope? Source { get; }

    public static implicit operator Envelope<T>(T value) => value switch
    {
        Error error => error,
        Exception exception => exception,
        _ => new Envelope<T>(true, value, null, null, null),
    };

    public static implicit operator Envelope<T>(Error error) =>
        error is Fault fault ? fault.Exception : new Envelope<T>(false, default!, error, null, null);

    public static implicit operator Envelope<T>(Exception exception) => new(false, default!, null, exception, null);

    public static implicit operator Envelope<T>(Result<T> result) => result.Error is { } error ? error : result.Value;

    internal Envelope<T> From(Envelope source)
    {
        return new(IsSuccess, Value, Error, Exception, source);
    }

    internal Envelope<TOther> To<TOther>(Func<T, TOther> convert)
    {
        return new(IsSuccess, IsSuccess ? convert(Value) : default!, Error, Exception, Source);
    }

    object? IUnionMembers.Value => IsSuccess ? Value : Error ?? (object?)Exception;
    bool IUnionMembers.HasValue => IsSuccess ? Value is not null : Error is not null || Exception is not null;

    bool IUnionMembers.TryGetValue(out T value)
    {
        value = Value;
        return IsSuccess && Value is not null;
    }

    bool IUnionMembers.TryGetValue(out Error error)
    {
        error = Error!;
        return Error is not null;
    }

    bool IUnionMembers.TryGetValue(out Exception exception)
    {
        exception = Exception!;
        return Exception is not null;
    }

    public interface IUnionMembers
    {
        object? Value { get; }
        bool HasValue { get; }
        bool TryGetValue(out T value);
        bool TryGetValue(out Error error);
        bool TryGetValue(out Exception exception);

        static Envelope<T> Create(T value)
        {
            return value;
        }

        static Envelope<T> Create(Error error)
        {
            return error;
        }

        static Envelope<T> Create(Exception exception)
        {
            return exception;
        }
    }
}
