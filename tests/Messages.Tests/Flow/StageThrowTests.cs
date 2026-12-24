using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;

namespace Messages.Tests.Flow.StageThrows;

public sealed class StageThrowTests
{
    [TestCase("validator", ThrowStop.Pipeline)]
    [TestCase("before", ThrowStop.Pipeline)]
    [TestCase("validator", ThrowStop.Message)]
    [TestCase("before", ThrowStop.Message)]
    public async Task F5_a_throw_of_a_validator_or_a_before_hook_goes_to_the_caller_in_each_setting(string throws, ThrowStop stop)
    {
        await using TestBus bus = Start(stop);

        InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new Rattle(throws)));

        Assert.That(thrown!.Message, Is.EqualTo(throws));
        Assert.That(bus.Lines, Is.Empty);
    }

    [TestCase(ThrowStop.Pipeline)]
    [TestCase(ThrowStop.Message)]
    public async Task F5_a_throw_of_an_after_hook_ends_the_run_and_goes_to_the_caller_in_each_setting(ThrowStop stop)
    {
        await using TestBus bus = Start(stop);

        InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new Rattle("after")));

        Assert.That(thrown!.Message, Is.EqualTo("after"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "rattle:near" }));
    }

    private static TestBus Start(ThrowStop stop)
    {
        return TestBus.Start(
            new StageModule(),
            new PipelineBuilder<Rattle>().StopOnThrow(stop).SetPriority(1),
            new PipelineBuilder<IRattle>().Where<IBehaviour, IWideOnly>());
    }
}

public sealed class StageModule: Module;

public interface IWideOnly;

public interface IRattle: IMessage;

public sealed record Rattle(string Throws): Message, IRattle;

public sealed class RattleWide(Lines lines): Reaction<IRattle>, IWideOnly
{
    public override Task<Result> HandleAsync(IEnvelope<IRattle> envelope)
    {
        lines.Add("rattle:wide");
        return Task.FromResult(Result.Success);
    }
}

public sealed class RattleNear(Lines lines): Reaction<Rattle>
{
    public override Task<Result> HandleAsync(IEnvelope<Rattle> envelope)
    {
        lines.Add("rattle:near");
        return Task.FromResult(Result.Success);
    }
}

public sealed class RattleAfter: AfterHook<Rattle>
{
    public override Task AfterAsync(IEnvelope<Rattle> envelope, IMessageResult outcome)
    {
        return envelope.Message.Throws == "after" ? throw new InvalidOperationException("after") : Task.CompletedTask;
    }
}

public sealed class RattleBefore: BeforeHook<Rattle>
{
    public override Task<Rattle> BeforeAsync(IEnvelope<Rattle> envelope)
    {
        return envelope.Message.Throws == "before" ? throw new InvalidOperationException("before") : Task.FromResult(envelope.Message);
    }
}

public sealed class RattleCheck: Validator<Rattle>
{
    public override Error? Validate(IEnvelope<Rattle> envelope)
    {
        return envelope.Message.Throws == "validator" ? throw new InvalidOperationException("validator") : null;
    }
}
