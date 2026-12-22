namespace Messages.Tests.Flow.Paths.ObjectPublish {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class ObjectPublishModule : Module;

    public sealed record Hit : IMessage<int>;

    public sealed record Scored : IMessage;

    public sealed class HitResponder(Lines lines) : Responder<Hit, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Hit> envelope) {
            lines.Add(nameof(HitResponder));
            return Task.FromResult<Result<int>>(4);
        }
    }

    public sealed class HitCheck(Lines lines) : Validator<Hit> {
        public override Error? Validate(IEnvelope<Hit> envelope) {
            lines.Add(nameof(HitCheck));
            return new Error("hit.rejected", "The hit is rejected.");
        }
    }

    public sealed class ScoredReaction(Lines lines) : Reaction<Scored> {
        public override Task<Result> HandleAsync(IEnvelope<Scored> envelope) {
            lines.Add(nameof(ScoredReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Flow.Paths.Idle {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;

    public sealed class IdleModule : Module;

    public sealed record Idled : IMessage<Unit>;
}

namespace Messages.Tests.Flow.Paths.NoValue {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class NoValueModule : Module;

    public sealed record Forged : IMessage<int>;

    public sealed class SkipRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(SkipRunner));
            return Task.CompletedTask;
        }
    }

    public sealed class ForgedResponder(Lines lines) : Responder<Forged, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Forged> envelope) {
            lines.Add(nameof(ForgedResponder));
            return Task.FromResult<Result<int>>(5);
        }
    }
}

namespace Messages.Tests.Flow.Paths.LocalFaults {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class LocalFaultsModule : Module;

    public interface ISpilled : IMessage;

    public sealed record Spilled : ISpilled;

    public sealed class SeenFaults(Lines lines) : AfterHook<ISpilled> {
        public override TriggerScope? Scope => TriggerScope.EachPipeline;

        public override Task AfterAsync(IEnvelope<ISpilled> envelope, IMessageResult outcome) {
            lines.Add($"seen:{string.Join(",", ((Envelope)envelope).HandlerExceptions.Select(e => e.Message))}");
            return Task.CompletedTask;
        }
    }

    public sealed class SecondSpill : Reaction<ISpilled> {
        public override Task<Result> HandleAsync(IEnvelope<ISpilled> envelope) => throw new InvalidOperationException("second");
    }

    public sealed class FirstSpill : Reaction<Spilled> {
        public override Task<Result> HandleAsync(IEnvelope<Spilled> envelope) => throw new InvalidOperationException("first");
    }
}

namespace Messages.Tests.Flow.Paths.CommandRoute {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class CommandRouteModule : Module;

    public sealed record Feinted : ICommand<Score>;

    public sealed record Changed : ICommand<Score>;

    public sealed record Score(int Value) : IResponse;

    public sealed class FeintRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add($"feint:{envelope.Message.GetType().Name}");
            return run(envelope);
        }
    }

    public sealed class CommandRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add($"command:{envelope.Message.GetType().Name}");
            return run(envelope);
        }
    }

    public sealed class FeintedResponder : Responder<Feinted, Score> {
        public override Task<Result<Score>> HandleAsync(IEnvelope<Feinted> envelope) => Task.FromResult<Result<Score>>(new Score(1));
    }

    public sealed class ChangedResponder : Responder<Changed, Score> {
        public override Task<Result<Score>> HandleAsync(IEnvelope<Changed> envelope) => Task.FromResult<Result<Score>>(new Score(2));
    }
}

namespace Messages.Tests.Flow.Paths.Quiet {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class QuietModule : Module;

    public interface IQuiet : IMessage;

    public sealed record Hushed : IQuiet;

    public sealed class QuietHook(Lines lines) : AfterHook<IQuiet> {
        public override Task AfterAsync(IEnvelope<IQuiet> envelope, IMessageResult outcome) {
            lines.Add(nameof(QuietHook));
            return Task.CompletedTask;
        }
    }

    public sealed class QuietCheck(Lines lines) : Validator<IQuiet> {
        public override Error? Validate(IEnvelope<IQuiet> envelope) {
            lines.Add(nameof(QuietCheck));
            return null;
        }
    }

    public sealed class WideQuietRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(WideQuietRunner));
            return run(envelope);
        }
    }

    public sealed class NearQuietRunner(Lines lines) : IRunner {
        public Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
            lines.Add(nameof(NearQuietRunner));
            return run(envelope);
        }
    }

    public sealed class HushedReaction(Lines lines) : Reaction<Hushed> {
        public override Task<Result> HandleAsync(IEnvelope<Hushed> envelope) {
            lines.Add(nameof(HushedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Flow.Paths.Tapped {
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class TappedModule : Module;

    public sealed record Tapped : IMessage<int>;

    public sealed class TappedOutcome(Lines lines) : AfterHook<Tapped> {
        public override TriggerScope? Scope => TriggerScope.EachPublish;

        public override Task AfterAsync(IEnvelope<Tapped> envelope, IMessageResult outcome) {
            lines.Add($"outcome:{outcome.GetType().Name}");
            return Task.CompletedTask;
        }
    }

    public sealed class TappedResponder(Lines lines) : Responder<Tapped, int> {
        public override Task<Result<int>> HandleAsync(IEnvelope<Tapped> envelope) {
            lines.Add(nameof(TappedResponder));
            return Task.FromResult<Result<int>>(3);
        }
    }

    public sealed class FailedTappedReaction(Lines lines) : Reaction<Tapped> {
        public override int Priority => 1;

        public override Task<Result> HandleAsync(IEnvelope<Tapped> envelope) {
            lines.Add(nameof(FailedTappedReaction));
            return Task.FromResult<Result>(new Error("tapped.failed", "The tap failed."));
        }
    }
}
