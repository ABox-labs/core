namespace ABox.Messages.Envelopes.Results;

public interface IMessageResult
{
    bool IsSuccess { get; }
    Error? Error { get; }
    object? Value { get; }
    Envelope? Envelope { get; }
}
