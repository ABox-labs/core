using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace Messages.Tests.Registration.G6Validator
{
    public sealed class G6ValidatorModule: Module;

    public sealed record Coined: Message;

    public sealed class CoinedReaction: Reaction<Coined>
    {
        public override Task<Result> HandleAsync(IEnvelope<Coined> envelope)
        {
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class CoinedCheck: Validator<Coined>
    {
        public override Error? Validate(IEnvelope<Coined> envelope)
        {
            return null;
        }
    }
}

namespace Messages.Tests.Registration.G6Derived
{
    public sealed class G6DerivedModule: Module;

    public abstract class GateValidator<TMessage>: Validator<TMessage> where TMessage : class;

    public interface IPassing: IMessage;

    public sealed record Passed: Message, IPassing;

    public sealed class PassedReaction(Lines lines): Reaction<Passed>
    {
        public override Task<Result> HandleAsync(IEnvelope<Passed> envelope)
        {
            lines.Add(nameof(PassedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class PassedCheck(Lines lines): GateValidator<Passed>
    {
        public override Error? Validate(IEnvelope<Passed> envelope)
        {
            lines.Add(nameof(PassedCheck));
            return null;
        }
    }
}

namespace Messages.Tests.Registration.G6Dual
{
    public sealed class G6DualModule: Module;

    public interface IDualMark;

    public interface IDual: IMessage;

    public sealed record Dual: Message, IDual;

    public sealed class DualHook(Lines lines): AfterHook<IDual>, IBeforeHook
    {
        public Task<object> CallAsync(Envelope envelope)
        {
            lines.Add("DualHook before");
            return Task.FromResult(envelope.Message);
        }

        public override Task AfterAsync(IEnvelope<IDual> envelope, IMessageResult outcome)
        {
            lines.Add("DualHook after");
            return Task.CompletedTask;
        }
    }

    public sealed class DualReaction(Lines lines): Reaction<Dual>
    {
        public override Task<Result> HandleAsync(IEnvelope<Dual> envelope)
        {
            lines.Add(nameof(DualReaction));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Registration.G6Empty
{
    public sealed class G6EmptyModule: Module;
}

namespace Messages.Tests.OrphanUnseen
{
    public sealed record Taxed: Message<int>;

    public sealed record Loaned: Message<int>;

    public sealed class TaxedReaction(Lines lines): Reaction<Taxed>
    {
        public override Task<Result> HandleAsync(IEnvelope<Taxed> envelope)
        {
            lines.Add(nameof(TaxedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LoanedReaction(Lines lines): Reaction<Loaned>
    {
        public override Task<Result> HandleAsync(IEnvelope<Loaned> envelope)
        {
            lines.Add(nameof(LoanedReaction));
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class LoanedResponder(Lines lines): Responder<Loaned, int>
    {
        public override Task<Result<int>> HandleAsync(IEnvelope<Loaned> envelope)
        {
            lines.Add(nameof(LoanedResponder));
            return Task.FromResult<Result<int>>(1);
        }
    }
}
