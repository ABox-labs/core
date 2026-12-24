using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace MessageHooks;

public sealed class RecordEachMessage(MessageLog log): AfterHook<IMessage>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Task AfterAsync(IEnvelope<IMessage> envelope, IMessageResult outcome)
    {
        log.Add($"record:{envelope.Message.GetType().Name}:{outcome.Error?.Code ?? "ok"}");
        return Task.CompletedTask;
    }
}
