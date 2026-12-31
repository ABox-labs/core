using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;

namespace Messages.Tests.Flow.AloneRun;

public sealed class AloneRunTests
{
    [Test]
    public async Task T6_a_pipeline_that_runs_alone_runs_its_EachPipeline_hooks_before_its_EachMessage_hooks_at_one_priority()
    {
        await using TestBus bus = TestBus.Start(new AloneModule());
        Pipeline pipeline = new PipelineBuilder<IViol>().Build(bus.Services);

        Envelope<Unit> result = await pipeline.SendAsync(new Viol());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "viol", "send:high", "pipeline", "send" }));
    }
}

public sealed class AloneModule: Module;

public interface IViol: IMessage;

public sealed record Viol: Message, IViol;

public sealed class HearViol(Lines lines): Reaction<Viol>
{
    public override Task<Result> HandleAsync(IEnvelope<Viol> envelope)
    {
        lines.Add("viol");
        return Task.FromResult(Result.Success);
    }
}

public sealed class AfterSend(Lines lines): AfterHook<Viol>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Task AfterAsync(IEnvelope<Viol> envelope, IMessageResult outcome)
    {
        lines.Add("send");
        return Task.CompletedTask;
    }
}

public sealed class AfterSendHigh(Lines lines): AfterHook<IViol>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override int Priority => 1;

    public override Task AfterAsync(IEnvelope<IViol> envelope, IMessageResult outcome)
    {
        lines.Add("send:high");
        return Task.CompletedTask;
    }
}

public sealed class AfterPipeline(Lines lines): AfterHook<IViol>
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<IViol> envelope, IMessageResult outcome)
    {
        lines.Add("pipeline");
        return Task.CompletedTask;
    }
}
