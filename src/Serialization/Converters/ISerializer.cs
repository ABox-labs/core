using ABox.Messages.Envelopes.Results;

namespace ABox.Serialization.Converters;

public interface ISerializer
{
    Result<T> From<T, TFormat>(object? content, Func<Type, bool>? accepts = null) where TFormat : IFormat;

    object To<T, TFormat>(T value) where TFormat : IFormat;

    Result<Type> Find<T>(string? key, Func<Type, bool>? accepts = null);
}
