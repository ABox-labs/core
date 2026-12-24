using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;

namespace Messages.Tests.Model.M1
{
    public sealed class M1Module: Module;

    public interface IWideRouted: IMessage;

    public sealed record Routed: Message<string>, IWideRouted;

    public sealed class RoutedResponder(Lines lines): Responder<Routed, string>
    {
        public override Task<Result<string>> HandleAsync(IEnvelope<Routed> envelope)
        {
            lines.Add(nameof(RoutedResponder));
            return Task.FromResult<Result<string>>(nameof(RoutedResponder));
        }
    }

    public sealed class WideRoutedReaction(Lines lines): Reaction<IWideRouted>
    {
        public override Task<Result> HandleAsync(IEnvelope<IWideRouted> envelope)
        {
            lines.Add(nameof(WideRoutedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class WideRunner(Lines lines): IRunner
    {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
        {
            lines.Add(nameof(WideRunner));
            return run(envelope);
        }
    }

    public sealed class NarrowRunner(Lines lines): IRunner
    {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
        {
            lines.Add(nameof(NarrowRunner));
            return run(envelope);
        }
    }
}

namespace Messages.Tests.Model.M2
{
    public sealed class M2Module: Module;

    public sealed record Doubled(int Value): Message<int>;

    public sealed record Noted(string Text): Message;

    public sealed class DoubledResponder: Responder<Doubled, int>
    {
        public override Task<Result<int>> HandleAsync(IEnvelope<Doubled> envelope)
        {
            return Task.FromResult<Result<int>>(envelope.Message.Value * 2);
        }
    }

    public sealed class NotedReaction(Lines lines): Reaction<Noted>
    {
        public override Task<Result> HandleAsync(IEnvelope<Noted> envelope)
        {
            lines.Add($"{nameof(NotedReaction)} {envelope.Message.Text}");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Model.M3
{
    public sealed class M3Module: Module;

    public sealed record Rang: Message;

    public sealed record Asked(string Text): Command<Answer>;

    public sealed record Answer(string Text);

    public sealed class AskedResponder: Responder<Asked, Answer>
    {
        public override Task<Result<Answer>> HandleAsync(IEnvelope<Asked> envelope)
        {
            return Task.FromResult<Result<Answer>>(new Answer(envelope.Message.Text));
        }
    }

    public sealed class RangReaction: Reaction<Rang>
    {
        public override Task<Result> HandleAsync(IEnvelope<Rang> envelope)
        {
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Model.M4
{
    public sealed record Kind: Message;

    public sealed class KindValidator: Validator<Kind>
    {
        public override Error? Validate(IEnvelope<Kind> envelope)
        {
            return null;
        }
    }

    public sealed class KindBeforeHook: BeforeHook<Kind>
    {
        public override Task<Kind> BeforeAsync(IEnvelope<Kind> envelope)
        {
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class KindAfterHook: AfterHook<Kind>
    {
        public override Task AfterAsync(IEnvelope<Kind> envelope, IMessageResult outcome)
        {
            return Task.CompletedTask;
        }
    }
}

namespace Messages.Tests.Model.M5
{
    public sealed class M5Module: Module;

    public sealed record Counted(int Value): Message<int>;

    public sealed class CountedResponder(Lines lines): Responder<Counted, int>
    {
        public override Task<Result<int>> HandleAsync(IEnvelope<Counted> envelope)
        {
            lines.Add($"{nameof(CountedResponder)} {envelope.Message.Value}");
            return Task.FromResult<Result<int>>(envelope.Message.Value + 1);
        }
    }

    public sealed class CountedReaction(Lines lines): Reaction<Counted>
    {
        public override Task<Result> HandleAsync(IEnvelope<Counted> envelope)
        {
            lines.Add($"{nameof(CountedReaction)} {envelope.Message.Value}");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Model.M6
{
    public sealed class M6Module: Module;

    public interface IFirstSide: IMessage;

    public interface ISecondSide: IMessage;

    public sealed record BothSides: Message, IFirstSide, ISecondSide;

    public sealed class FirstSideReaction(Lines lines): Reaction<IFirstSide>
    {
        public override Task<Result> HandleAsync(IEnvelope<IFirstSide> envelope)
        {
            lines.Add(nameof(FirstSideReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SecondSideReaction(Lines lines): Reaction<ISecondSide>
    {
        public override Task<Result> HandleAsync(IEnvelope<ISecondSide> envelope)
        {
            lines.Add(nameof(SecondSideReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SidesHook(Lines lines): BeforeHook<BothSides>
    {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task<BothSides> BeforeAsync(IEnvelope<BothSides> envelope)
        {
            lines.Add(nameof(SidesHook));
            return Task.FromResult(envelope.Message);
        }
    }
}

namespace Messages.Tests.Model.M7
{
    public sealed class M7Module: Module;

    public interface IAudited: IMessage;

    public sealed record Paid: Message, IAudited;

    public sealed record Shipped: Message, IAudited;

    public sealed class PaidReaction(Lines lines): Reaction<Paid>
    {
        public override Task<Result> HandleAsync(IEnvelope<Paid> envelope)
        {
            lines.Add(nameof(PaidReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class SecondPaidReaction(Lines lines): Reaction<Paid>
    {
        public override Task<Result> HandleAsync(IEnvelope<Paid> envelope)
        {
            lines.Add(nameof(SecondPaidReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class ShippedReaction(Lines lines): Reaction<Shipped>
    {
        public override Task<Result> HandleAsync(IEnvelope<Shipped> envelope)
        {
            lines.Add(nameof(ShippedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class AuditHook(Lines lines): AfterHook<IAudited>
    {
        public override TriggerScope? Scope => TriggerScope.EachMessage;

        public override Task AfterAsync(IEnvelope<IAudited> envelope, IMessageResult outcome)
        {
            lines.Add($"{nameof(AuditHook)} {envelope.Message.GetType().Name}");
            return Task.CompletedTask;
        }
    }
}
