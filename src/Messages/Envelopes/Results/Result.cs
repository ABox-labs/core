using System.Runtime.CompilerServices;

namespace ABox.Messages.Envelopes.Results;

public readonly record struct Result: IMessageResult
{
    private Result(Error? error, Envelope? envelope)
    {
        Error = error;
        Envelope = envelope;
    }

    public static Result Success { get; } = new(null, null);

    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    public Envelope? Envelope { get; }
    object? IMessageResult.Value => null;

    public static implicit operator Result(Error error) => new(error, null);

    internal Result On(Envelope envelope)
    {
        return new(Error, envelope);
    }
}

[Union]
public readonly record struct Result<T>: IMessageResult, Result<T>.IUnionMembers
{
    private Result(T value, Error? error, Envelope? envelope)
    {
        Value = value;
        Error = error;
        Envelope = envelope;
    }

    public T Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    public Envelope? Envelope { get; }
    object? IMessageResult.Value => Value;

    public static implicit operator Result<T>(T value) =>
        value is Error error ? new(default!, error, null) : new(value, null, null);
    public static implicit operator Result<T>(Error error) => new(default!, error, null);

    object? IUnionMembers.Value => IsSuccess ? Value : Error;
    bool IUnionMembers.HasValue => !IsSuccess || Value is not null;

    bool IUnionMembers.TryGetValue(out T value)
    {
        value = Value;
        return IsSuccess && Value is not null;
    }

    bool IUnionMembers.TryGetValue(out Error error)
    {
        error = Error!;
        return !IsSuccess;
    }

    internal Result<T> On(Envelope envelope)
    {
        return new(Value, Error, envelope);
    }

    public interface IUnionMembers
    {
        object? Value { get; }
        bool HasValue { get; }
        bool TryGetValue(out T value);
        bool TryGetValue(out Error error);

        static Result<T> Create(T value)
        {
            return value;
        }

        static Result<T> Create(Error error)
        {
            return error;
        }
    }
}
