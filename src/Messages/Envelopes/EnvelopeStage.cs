namespace ABox.Messages.Envelopes;

public enum EnvelopeStage
{
    Waiting,
    Validate,
    BeforeHooks,
    Handle,
    AfterHooks,
    Done,
}
