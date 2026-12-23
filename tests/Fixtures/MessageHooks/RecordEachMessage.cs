using ABox.Messages.Contracts;
using ABox.Messages.Handlers;

namespace MessageHooks;

public sealed class RecordEachMessage(MessageLog log): AfterHook<IMessage>
{
    public override TriggerScope? Scope => TriggerScope.EachPublish;

    public override Task AfterAsync(IEnvelope<IMessage> envelope, IMessageResult outcome)
    {
        log.Add($"record:{envelope.Message.GetType().Name}:{outcome.Error?.Code ?? "ok"}");
        return Task.CompletedTask;
    }
}
