using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace OpenMeters;

public sealed record Put<T>(int Count): Message<string> where T : struct;

public sealed class PutResponder<T>: IHandler<Put<T>, string> where T : struct, IAmount
{
    public TriggerScope? Scope => TriggerScope.EachMessage;

    public int Priority => 0;

    public Task<Result<string>> HandleAsync(IEnvelope<Put<T>> envelope)
    {
        return Task.FromResult<Result<string>>($"{typeof(T).Name} {envelope.Message.Count}");
    }
}

public sealed class PutValidator<T>(Tally<T> tally): Validator<Put<T>> where T : struct, IAmount
{
    public override Error? Validate(IEnvelope<Put<T>> envelope)
    {
        tally.Add(envelope.Message.Count);
        return envelope.Message.Count < 0 ? new Error("put.negative", "The count is negative.") : null;
    }
}
