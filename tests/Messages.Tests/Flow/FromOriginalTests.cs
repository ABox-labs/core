using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;

namespace Messages.Tests.Flow.FromOriginal;

public sealed class FromOriginalTests
{
    [Test]
    public async Task F2_a_pipeline_3_with_FromOriginal_gets_the_original_message_after_a_change_that_pipeline_2_saw_and_pipeline_4_keeps_it()
    {
        await using TestBus bus = TestBus.Start(
            new OriginalModule(),
            new PipelineBuilder<Coin>().Where<IBehaviour, IFourth>(),
            new PipelineBuilder<Coin>().Where<IBehaviour, IThird>().FromOriginal().SetPriority(1),
            new PipelineBuilder<Coin>().Where<IBehaviour, ISecond>().SetPriority(2),
            new PipelineBuilder<Coin>().Where<IBehaviour, IFirst>().SetPriority(3));

        Envelope<Unit> result = await bus.Send(new Coin(1));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:5", "second:5", "third:1", "fourth:1" }));
    }
}

public sealed class OriginalModule: Module;

public interface IFirst;

public interface ISecond;

public interface IThird;

public interface IFourth;

public sealed record Coin(int Value): Message;

public sealed class FourthCoin(Lines lines): Reaction<Coin>, IFourth
{
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope)
    {
        lines.Add($"fourth:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ThirdCoin(Lines lines): Reaction<Coin>, IThird
{
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope)
    {
        lines.Add($"third:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class SecondCoin(Lines lines): Reaction<Coin>, ISecond
{
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope)
    {
        lines.Add($"second:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class FirstCoin(Lines lines): Reaction<Coin>, IFirst
{
    public override Task<Result> HandleAsync(IEnvelope<Coin> envelope)
    {
        lines.Add($"first:{envelope.Message.Value}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class ChangeCoin: BeforeHook<Coin>, IFirst
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task<Coin> BeforeAsync(IEnvelope<Coin> envelope)
    {
        return Task.FromResult(envelope.Message with { Value = 5 });
    }
}
