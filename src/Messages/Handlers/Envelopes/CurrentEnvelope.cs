using ABox.Messages.Contracts;

namespace ABox.Messages.Handlers;

internal static class CurrentEnvelope
{
    private static readonly AsyncLocal<Envelope?> current = new();

    internal static Envelope? Value
    {
        get => current.Value;
        set => current.Value = value;
    }
}
