using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace Messages.Tests.Registration.G5Hooks
{
    public sealed class G5HooksModule: Module;

    public sealed record Hooked: Message;

    public sealed class HookedReaction(Lines lines): Reaction<Hooked>
    {
        public override Task<Result> HandleAsync(IEnvelope<Hooked> envelope)
        {
            lines.Add(nameof(HookedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class HookedCheck(Lines lines): Validator<Hooked>
    {
        public override Error? Validate(IEnvelope<Hooked> envelope)
        {
            lines.Add(nameof(HookedCheck));
            return null;
        }
    }

    public sealed class HookedBeforeHook(Lines lines): BeforeHook<Hooked>
    {
        public override Task<Hooked> BeforeAsync(IEnvelope<Hooked> envelope)
        {
            lines.Add(nameof(HookedBeforeHook));
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class HookedAfterHook(Lines lines): AfterHook<Hooked>
    {
        public override Task AfterAsync(IEnvelope<Hooked> envelope, IMessageResult outcome)
        {
            lines.Add(nameof(HookedAfterHook));
            return Task.CompletedTask;
        }
    }
}

namespace Messages.Tests.Registration.G5Own
{
    public sealed class G5OwnModule: Module;

    public sealed record Owned: Message;

    public sealed record Lone: Message;

    public sealed class OwnedReaction(Lines lines): Reaction<Owned>
    {
        public override Task<Result> HandleAsync(IEnvelope<Owned> envelope)
        {
            lines.Add(nameof(OwnedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class DefaultOwnedReaction(Lines lines): Reaction<Owned>
    {
        public override Task<Result> HandleAsync(IEnvelope<Owned> envelope)
        {
            lines.Add(nameof(DefaultOwnedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LoneReaction(Lines lines): Reaction<Lone>
    {
        public override Task<Result> HandleAsync(IEnvelope<Lone> envelope)
        {
            lines.Add(nameof(LoneReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Registration.G5Without
{
    public sealed class G5WithoutModule: Module;

    public sealed record Piped: Message;

    public sealed class PipedReaction(Lines lines): Reaction<Piped>
    {
        public override Task<Result> HandleAsync(IEnvelope<Piped> envelope)
        {
            lines.Add(nameof(PipedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.G5Unseen
{
    public sealed record Unpiped: Message;

    public sealed class UnpipedReaction(Lines lines): Reaction<Unpiped>
    {
        public override Task<Result> HandleAsync(IEnvelope<Unpiped> envelope)
        {
            lines.Add(nameof(UnpipedReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Registration.G6Handler
{
    public sealed class G6HandlerModule: Module;

    public sealed record Stray: Message;

    public sealed class StrayReaction: Reaction<Stray>
    {
        public override Task<Result> HandleAsync(IEnvelope<Stray> envelope)
        {
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Registration.G6Hook
{
    public sealed class G6HookModule: Module;

    public sealed record Watched: Message;

    public sealed class WatchedReaction: Reaction<Watched>
    {
        public override Task<Result> HandleAsync(IEnvelope<Watched> envelope)
        {
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class WatchedAfterHook: AfterHook<Watched>
    {
        public override Task AfterAsync(IEnvelope<Watched> envelope, IMessageResult outcome)
        {
            return Task.CompletedTask;
        }
    }
}
