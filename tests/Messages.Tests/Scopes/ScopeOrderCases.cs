using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace Messages.Tests.Scopes.Order.Lyre
{
    public sealed class LyreModule: Module;

    public interface IWideMark;

    public interface ILyre: IMessage;

    public sealed record Lyre: Message, ILyre;

    public sealed class LyreWide(Lines lines): AfterHook<ILyre>, IWideMark
    {
        public override TriggerScope? Scope => TriggerScope.EachMessage;

        public override Task AfterAsync(IEnvelope<ILyre> envelope, IMessageResult outcome)
        {
            lines.Add("wide");
            return Task.CompletedTask;
        }
    }

    public sealed class LyreNear(Lines lines): AfterHook<Lyre>
    {
        public override TriggerScope? Scope => TriggerScope.EachMessage;

        public override Task AfterAsync(IEnvelope<Lyre> envelope, IMessageResult outcome)
        {
            lines.Add("near");
            return Task.CompletedTask;
        }
    }

    public sealed class LyreB(Lines lines): Reaction<ILyre>
    {
        public override Task<Result> HandleAsync(IEnvelope<ILyre> envelope)
        {
            lines.Add("b");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LyreA(Lines lines): Reaction<Lyre>
    {
        public override Task<Result> HandleAsync(IEnvelope<Lyre> envelope)
        {
            lines.Add("a");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Scopes.Order.Hum
{
    public sealed class HumModule: Module;

    public sealed record Hum: Command<Hummed>;

    public sealed record Hummed(int Value);

    public sealed class HumSend(Lines lines): AfterHook<Hum, Hummed>
    {
        public override TriggerScope? Scope => TriggerScope.EachMessage;

        public override Task AfterAsync(IEnvelope<Hum> envelope, Result<Hummed> outcome)
        {
            lines.Add($"send:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public sealed class HumPipe(Lines lines): AfterHook<Hum, Hummed>
    {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task AfterAsync(IEnvelope<Hum> envelope, Result<Hummed> outcome)
        {
            lines.Add($"pipe:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public sealed class HumTyped(Lines lines): AfterHook<Hum, Hummed>
    {
        public override Task AfterAsync(IEnvelope<Hum> envelope, Result<Hummed> outcome)
        {
            lines.Add($"typed:{(outcome.IsSuccess ? "Success" : outcome.Error!.Code)}");
            return Task.CompletedTask;
        }
    }

    public sealed class HumOk(Lines lines): Reaction<Hum>
    {
        public override Task<Result> HandleAsync(IEnvelope<Hum> envelope)
        {
            lines.Add("ok");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class HumResponder(Lines lines): Responder<Hum, Hummed>
    {
        public override int Priority => 1;

        public override Task<Result<Hummed>> HandleAsync(IEnvelope<Hum> envelope)
        {
            lines.Add("responder");
            return Task.FromResult<Result<Hummed>>(new Hummed(7));
        }
    }

    public sealed class HumFails(Lines lines): Reaction<Hum>
    {
        public override int Priority => 2;

        public override Task<Result> HandleAsync(IEnvelope<Hum> envelope)
        {
            lines.Add("fail");
            return Task.FromResult<Result>(new Error("hum.fail", "hum failed"));
        }
    }
}

namespace Messages.Tests.Scopes.Order.Bow
{
    public sealed class BowModule: Module;

    public sealed record Bow: Message;

    public sealed class BowOk(Lines lines): Reaction<Bow>
    {
        public override Task<Result> HandleAsync(IEnvelope<Bow> envelope)
        {
            lines.Add("ok");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class BowPipe(Lines lines): BeforeHook<Bow>
    {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task<Bow> BeforeAsync(IEnvelope<Bow> envelope)
        {
            lines.Add("pipe:0");
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class BowSend(Lines lines): BeforeHook<Bow>
    {
        public override TriggerScope? Scope => TriggerScope.EachMessage;

        public override int Priority => 5;

        public override Task<Bow> BeforeAsync(IEnvelope<Bow> envelope)
        {
            lines.Add("send:5");
            return Task.FromResult(envelope.Message);
        }
    }
}
