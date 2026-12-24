using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Scopes.Triggers;

public sealed class TriggerModule(TriggerScope hookScope = TriggerScope.EachHandler): Module
{
    public override void Configure(IServiceCollection services)
    {
        services.AddSingleton(new HitScope(hookScope));
    }
}

public sealed record HitScope(TriggerScope Value);

public interface IHit: IMessage;

public interface IFirst;

public sealed record Hit: Message, IHit;

public sealed class HitC(Lines lines): Reaction<IHit>
{
    public override Task<Result> HandleAsync(IEnvelope<IHit> envelope)
    {
        return Log.Line(lines, "c");
    }
}

public sealed class HitB(Lines lines): Reaction<Hit>, IFirst
{
    public override Task<Result> HandleAsync(IEnvelope<Hit> envelope)
    {
        return Log.Line(lines, "b");
    }
}

public sealed class HitA(Lines lines): Reaction<Hit>, IFirst
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Hit> envelope)
    {
        return Log.Line(lines, "a");
    }
}

public sealed class HitAfter(Lines lines, HitScope scope): AfterHook<IHit>
{
    public override TriggerScope? Scope => scope.Value;

    public override Task AfterAsync(IEnvelope<IHit> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, "hook");
    }
}

public sealed record Strike: Message;

public sealed class StrikeB(Lines lines): Reaction<Strike>
{
    public override Task<Result> HandleAsync(IEnvelope<Strike> envelope)
    {
        return Log.Line(lines, "b");
    }
}

public sealed class StrikeA(Lines lines): Reaction<Strike>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Strike> envelope)
    {
        return Log.Line(lines, "a");
    }
}

public sealed class StrikeCheck(Lines lines): Validator<Strike>
{
    public override Error? Validate(IEnvelope<Strike> envelope)
    {
        lines.Add("validate");
        return null;
    }
}

public sealed class StrikeBefore(Lines lines): BeforeHook<Strike>
{
    public override Task<Strike> BeforeAsync(IEnvelope<Strike> envelope)
    {
        return Log.Same(lines, "before", envelope);
    }
}

public sealed class StrikeAfter(Lines lines): AfterHook<Strike>
{
    public override Task AfterAsync(IEnvelope<Strike> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, "after");
    }
}

public interface IZap: IMessage;

public sealed record Zap: Message, IZap;

public sealed class ZapWide(Lines lines): Reaction<IZap>
{
    public override Task<Result> HandleAsync(IEnvelope<IZap> envelope)
    {
        return Log.Line(lines, "wide");
    }
}

public sealed class ZapHandler(Lines lines): IHandler<Zap>
{
    public TriggerScope? Scope => TriggerScope.EachHandler;

    public int Priority => 0;

    public Task<Result> HandleAsync(IEnvelope<Zap> envelope)
    {
        return Log.Line(lines, "zap");
    }
}

public sealed record Mark: Message;

public sealed class MarkB(Lines lines): IHandler<Mark>
{
    public TriggerScope? Scope => null;

    public int Priority => 0;

    public Task<Result> HandleAsync(IEnvelope<Mark> envelope)
    {
        return Log.Line(lines, "b");
    }
}

public sealed class MarkA(Lines lines): Reaction<Mark>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Mark> envelope)
    {
        return Log.Line(lines, "a");
    }
}

public sealed class MarkCheck(Lines lines): Validator<Mark>
{
    public override Error? Validate(IEnvelope<Mark> envelope)
    {
        lines.Add("validate");
        return null;
    }
}

public sealed class MarkOfBuilder(Lines lines): AfterHook<Mark>
{
    public override Task AfterAsync(IEnvelope<Mark> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, "pipeline");
    }
}

public sealed class MarkOfEachHandler(Lines lines): AfterHook<Mark>
{
    public override TriggerScope? Scope => TriggerScope.EachHandler;

    public override Task AfterAsync(IEnvelope<Mark> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, "each");
    }
}

public sealed record Gate: Message;

public sealed class GateB(Lines lines): Reaction<Gate>
{
    public override Task<Result> HandleAsync(IEnvelope<Gate> envelope)
    {
        return Log.Line(lines, "b");
    }
}

public sealed class GateA(Lines lines): Reaction<Gate>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Gate> envelope)
    {
        return Log.Line(lines, "a");
    }
}

public sealed class GateOfHandler(Lines lines): BeforeHook<Gate>
{
    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope)
    {
        return Log.Same(lines, "before:handler", envelope);
    }
}

public sealed class GateOfPipeline(Lines lines): BeforeHook<Gate>
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override int Priority => 10;

    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope)
    {
        return Log.Same(lines, "before:pipeline", envelope);
    }
}

public sealed class GateOfSend(Lines lines): BeforeHook<Gate>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override int Priority => 10;

    public override Task<Gate> BeforeAsync(IEnvelope<Gate> envelope)
    {
        return Log.Same(lines, "before:send", envelope);
    }
}

public sealed class GatePipelineCheck(Lines lines): Validator<Gate>
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Error? Validate(IEnvelope<Gate> envelope)
    {
        lines.Add("validate:pipeline");
        return null;
    }
}

public sealed class GateSendCheck(Lines lines): Validator<Gate>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Error? Validate(IEnvelope<Gate> envelope)
    {
        lines.Add("validate:send");
        return null;
    }
}

public interface ITick: IMessage;

public sealed record Tick: Message, ITick;

public sealed class TickWide(Lines lines): BeforeHook<ITick>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Task<ITick> BeforeAsync(IEnvelope<ITick> envelope)
    {
        return Log.Same(lines, "wide", envelope);
    }
}

public sealed class TickNear(Lines lines): BeforeHook<Tick>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Task<Tick> BeforeAsync(IEnvelope<Tick> envelope)
    {
        return Log.Same(lines, "near", envelope);
    }
}

public sealed class TickFirst(Lines lines): BeforeHook<ITick>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override int Priority => 5;

    public override Task<ITick> BeforeAsync(IEnvelope<ITick> envelope)
    {
        return Log.Same(lines, "p5", envelope);
    }
}

public sealed class TickAfterAll(Lines lines): AfterHook<ITick>
{
    public override Task AfterAsync(IEnvelope<ITick> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, "after:wide");
    }
}

public sealed class TickZNear(Lines lines): AfterHook<Tick>
{
    public override Task AfterAsync(IEnvelope<Tick> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, "after:near");
    }
}

public sealed class TickLow(Lines lines): Reaction<Tick>
{
    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope)
    {
        return Log.Line(lines, "r0");
    }
}

public sealed class TickHigh(Lines lines): Reaction<Tick>
{
    public override int Priority => 3;

    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope)
    {
        return Log.Line(lines, "r3");
    }
}

public sealed record Bolt: Message;

public sealed class BoltOk(Lines lines): Reaction<Bolt>
{
    public override Task<Result> HandleAsync(IEnvelope<Bolt> envelope)
    {
        return Log.Line(lines, "ok");
    }
}

public sealed class BoltFail(Lines lines): Reaction<Bolt>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Bolt> envelope)
    {
        lines.Add("fail");
        return Task.FromResult<Result>(new Error("bolt.failed", "The bolt failed."));
    }
}

public sealed class BoltOfHandler(Lines lines): AfterHook<Bolt>
{
    public override Task AfterAsync(IEnvelope<Bolt> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, $"handler:{outcome.Error?.Code ?? "Success"}");
    }
}

public sealed class BoltOfPipeline(Lines lines): AfterHook<Bolt>
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Bolt> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, $"pipeline:{outcome.Error?.Code ?? "Success"}");
    }
}

public interface IAsk: IMessage<int>;

public interface IAudit;

public sealed record Ask: Message<int>, IAsk;

public sealed class AskResponder: Responder<IAsk, int>
{
    public override Task<Result<int>> HandleAsync(IEnvelope<IAsk> envelope)
    {
        return Task.FromResult<Result<int>>(4);
    }
}

public sealed class AskAudit: Reaction<Ask>, IAudit
{
    public override Task<Result> HandleAsync(IEnvelope<Ask> envelope)
    {
        return Task.FromResult<Result>(new Error("audit.down", "The audit is down."));
    }
}

public sealed class AskOfPipeline(Lines lines): AfterHook<Ask>
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Ask> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, $"pipeline:{outcome.Error?.Code ?? outcome.Value}");
    }
}

public sealed class AskOfSend(Lines lines): AfterHook<Ask>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Task AfterAsync(IEnvelope<Ask> envelope, IMessageResult outcome)
    {
        return Log.Done(lines, $"send:{outcome.Error?.Code ?? outcome.Value}");
    }
}

internal static class Log
{
    internal static Task<Result> Line(Lines lines, string line)
    {
        lines.Add(line);
        return Task.FromResult(Result.Success);
    }

    internal static Task Done(Lines lines, string line)
    {
        lines.Add(line);
        return Task.CompletedTask;
    }

    internal static Task<TMessage> Same<TMessage>(Lines lines, string line, IEnvelope<TMessage> envelope) where TMessage : class
    {
        lines.Add(line);
        return Task.FromResult(envelope.Message);
    }
}
