using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace OpenProbes;

public interface IInspected;

public sealed record Inspected: Message<string>, IInspected;

public sealed record Examined: Message<string>, IInspected;

public sealed class ExaminedResponder: IHandler<Examined, string>
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public int Priority => 0;

    public Task<Result<string>> HandleAsync(IEnvelope<Examined> envelope)
    {
        return Task.FromResult<Result<string>>(nameof(ExaminedResponder));
    }
}

public sealed class InspectedResponder: IHandler<Inspected, string>
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public int Priority => 0;

    public Task<Result<string>> HandleAsync(IEnvelope<Inspected> envelope)
    {
        return Task.FromResult<Result<string>>(nameof(InspectedResponder));
    }
}

public sealed class OpenCheck<TMessage>(ProbeLog log): Validator<TMessage> where TMessage : class, IInspected
{
    public override Error? Validate(IEnvelope<TMessage> envelope)
    {
        log.Add($"OpenCheck {envelope.Message.GetType().Name}");
        return null;
    }
}

public sealed class OpenAfterHook<TMessage>(ProbeLog log): AfterHook<TMessage> where TMessage : class, IInspected
{
    public override Task AfterAsync(IEnvelope<TMessage> envelope, IMessageResult outcome)
    {
        log.Add($"OpenAfterHook {envelope.Message.GetType().Name}");
        return Task.CompletedTask;
    }
}
