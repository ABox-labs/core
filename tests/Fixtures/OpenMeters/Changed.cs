using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace OpenMeters;

public sealed record Changed<T>: Message where T : struct, IAmount;

public sealed class LogChanged<T>(MeterLog log): IHandler<Changed<T>> where T : struct, IAmount
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public int Priority => 0;

    public Task<Result> HandleAsync(IEnvelope<Changed<T>> envelope)
    {
        log.Lines.Add($"Changed {typeof(T).Name}");
        return Task.FromResult(Result.Success);
    }
}
