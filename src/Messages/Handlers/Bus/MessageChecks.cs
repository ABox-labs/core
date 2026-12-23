namespace ABox.Messages.Handlers;

public sealed record MessageChecks
{
    public MessageCheckLevel NoHandler { get; init; } = MessageCheckLevel.Warning;
    public MessageCheckLevel OnlyDefault { get; init; } = MessageCheckLevel.Info;
}
