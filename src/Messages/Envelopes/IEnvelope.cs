using ABox.Messages.Envelopes.Results;

namespace ABox.Messages.Envelopes;

public interface IEnvelope<out TMessage> where TMessage : class
{
    TMessage Message { get; }
    TMessage Original { get; }
    long Id { get; }
    Envelope? Parent { get; }
    int Depth { get; }
    EnvelopeState State { get; }
    EnvelopeStage Stage { get; }
    CancellationToken Cancellation { get; }
    IServiceProvider Services { get; }
    IDictionary<string, object?> Items { get; }
    Error? Error { get; }
    IMessageResult? Result { get; }

    void Reject(Error error);
}
