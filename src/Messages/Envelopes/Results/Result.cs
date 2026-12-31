using System.Runtime.CompilerServices;

namespace ABox.Messages.Envelopes.Results;

public readonly record struct Result: IMessageResult
{
    private Result(Error? error)
    {
        Error = error;
    }

    public static Result Success { get; } = new(null);

    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    object? IMessageResult.Value => null;

    public static implicit operator Result(Error error) => new(error);
}

[Union]
public readonly record struct Result<T>: IMessageResult, Result<T>.IUnionMembers
{
    private Result(T value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;
    object? IMessageResult.Value => Value;

    public static implicit operator Result<T>(T value) => value is Error error ? new(default!, error) : new(value, null);
    public static implicit operator Result<T>(Error error) => new(default!, error);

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
