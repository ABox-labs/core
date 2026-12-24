using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace Messages.Tests.Flow.ThrowStops;

public sealed class ThrowModule: Module;

public interface IFirst;

public interface ISecond;

public interface IBroken;

public interface IBlast: IMessage;

public sealed record Blast: Message<int>, IBlast;

public sealed record Crack: Message<int>, IBlast;

public sealed class AnswerBlast(Lines lines): Responder<Blast, int>, ISecond
{
    public override Task<Result<int>> HandleAsync(IEnvelope<Blast> envelope)
    {
        lines.Add("respond");
        return Task.FromResult<Result<int>>(4);
    }
}

public sealed class AfterFirst(Lines lines): Reaction<Blast>, IFirst
{
    public override Task<Result> HandleAsync(IEnvelope<Blast> envelope)
    {
        lines.Add("first:after");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BreakFirst: Reaction<Blast>, IFirst
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Blast> envelope)
    {
        throw new InvalidOperationException("first broke");
    }
}

public sealed class SeeCrack(Lines lines): Reaction<Crack>, IFirst
{
    public override Task<Result> HandleAsync(IEnvelope<Crack> envelope)
    {
        lines.Add("crack:seen");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BreakResponder: Responder<Crack, int>, IBroken
{
    public override Task<Result<int>> HandleAsync(IEnvelope<Crack> envelope)
    {
        throw new InvalidOperationException("responder broke");
    }
}

public sealed class AfterBreak(Lines lines): Reaction<Crack>, IBroken
{
    public override int Priority => -1;

    public override Task<Result> HandleAsync(IEnvelope<Crack> envelope)
    {
        lines.Add("crack:after");
        return Task.FromResult(Result.Success);
    }
}

public sealed class FirstOutcome(Lines lines): AfterHook<Blast>, IFirst
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Blast> envelope, IMessageResult outcome)
    {
        lines.Add($"first:outcome:{outcome.Error?.Message ?? "ok"}");
        return Task.CompletedTask;
    }
}

public sealed class CrackOutcome(Lines lines): AfterHook<Crack, int>, IBroken
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Crack> envelope, Result<int> outcome)
    {
        lines.Add($"crack:typed:{outcome.Error?.Code ?? "ok"}");
        return Task.CompletedTask;
    }
}

public sealed record Quake: Message;

public sealed class AfterQuake(Lines lines): Reaction<Quake>
{
    public override Task<Result> HandleAsync(IEnvelope<Quake> envelope)
    {
        lines.Add("quake:after");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BreakQuake: Reaction<Quake>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Quake> envelope)
    {
        throw new InvalidOperationException("quake broke");
    }
}

public sealed record Rumble: Message;

public sealed class AfterRumble(Lines lines): Reaction<Rumble>
{
    public override Task<Result> HandleAsync(IEnvelope<Rumble> envelope)
    {
        lines.Add("rumble:after");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BreakRumble: Reaction<Rumble>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Rumble> envelope)
    {
        throw new InvalidOperationException("rumble broke");
    }
}
