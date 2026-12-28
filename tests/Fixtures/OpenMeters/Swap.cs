using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace OpenMeters;

public sealed record Swap<TFrom, TTo>: Message<string> where TFrom : struct, IAmount where TTo : struct, IAmount;

public sealed class SwapResponder<TFrom, TTo>: IHandler<Swap<TFrom, TTo>, string>
    where TFrom : struct, IAmount
    where TTo : struct, IAmount
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public int Priority => 0;

    public Task<Result<string>> HandleAsync(IEnvelope<Swap<TFrom, TTo>> envelope)
    {
        return Task.FromResult<Result<string>>($"{typeof(TFrom).Name} to {typeof(TTo).Name}");
    }
}
