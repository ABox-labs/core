namespace ABox.Messages.Contracts;

public readonly record struct Result : IMessageResult, IEnvelopeResult {
    Result(Error? error, Envelope? envelope) {
        Error = error;
        Envelope = envelope;
    }

    public static Result Success { get; } = new(null, null);

    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    public Envelope? Envelope { get; }
    object? IMessageResult.Value => null;

    public static implicit operator Result(Error error) => new(error, null);

    internal Result On(Envelope envelope) => new(Error, envelope);
}

public readonly record struct Result<T> : IMessageResult, IEnvelopeResult {
    Result(T value, Error? error, Envelope? envelope) {
        Value = value;
        Error = error;
        Envelope = envelope;
    }

    public T Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    public Envelope? Envelope { get; }
    object? IMessageResult.Value => Value;

    // An error is never a value, also when T is object.
    public static implicit operator Result<T>(T value) =>
        value is Error error ? new(default!, error, null) : new(value, null, null);
    public static implicit operator Result<T>(Error error) => new(default!, error, null);

    internal Result<T> On(Envelope envelope) => new(Value, Error, envelope);
}
