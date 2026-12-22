namespace ABox.Messages.Handlers;

using ABox.Messages.Contracts;

static class CurrentEnvelope {
    static readonly AsyncLocal<Envelope?> current = new();

    internal static Envelope? Value {
        get => current.Value;
        set => current.Value = value;
    }
}
