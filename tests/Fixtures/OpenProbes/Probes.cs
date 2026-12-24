using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace OpenProbes;

public abstract record Probe<TResult>: Message<TResult>;

public sealed record CountProbe: Probe<int>;

public sealed record NameProbe: Probe<string>;

public sealed class ProbeResponder<TResult>(ProbeLog log): IHandler<Probe<TResult>, TResult>
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public int Priority => 0;

    public Task<Result<TResult>> HandleAsync(IEnvelope<Probe<TResult>> envelope)
    {
        log.Add($"ProbeResponder {typeof(TResult).Name} {envelope.Message.GetType().Name}");
        return Task.FromResult<Result<TResult>>(default(TResult)!);
    }
}
