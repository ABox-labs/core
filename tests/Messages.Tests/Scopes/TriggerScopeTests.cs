using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;

namespace Messages.Tests.Scopes.Triggers;

public sealed class TriggerScopeTests
{
    private static readonly object[] hookScopes = [
        new object[] { TriggerScope.EachHandler, new[] { "a", "hook", "b", "hook", "c", "hook" } },
        new object[] { TriggerScope.EachPipeline, new[] { "a", "b", "hook", "c", "hook" } },
        new object[] { TriggerScope.EachMessage, new[] { "a", "b", "c", "hook" } },
    ];

    [TestCaseSource(nameof(hookScopes))]
    public async Task T1_an_after_hook_runs_by_its_trigger_scope(TriggerScope scope, string[] expected)
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(scope),
            new PipelineBuilder<IHit>(),
            new PipelineBuilder<Hit>().Where<IHandler, IFirst>());

        Envelope<Unit> result = await bus.Send(new Hit());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(expected));
    }

    [Test]
    public async Task T2_a_validator_a_before_hook_and_an_after_hook_with_no_scope_run_around_each_handler()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Strike>());

        Envelope<Unit> result = await bus.Send(new Strike());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "before", "a", "after", "validate", "before", "b", "after" }));
    }

    [Test]
    public async Task T3_a_handler_runs_one_time_in_its_nearest_pipeline_whatever_scope_it_gives()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<IZap>(), new PipelineBuilder<Zap>());

        Envelope<Unit> result = await bus.Send(new Zap());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "zap", "wide" }));
    }

    [Test]
    public async Task T4_the_builder_scope_applies_to_validators_and_hooks_with_no_scope_and_a_behaviour_scope_wins()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Mark>().Scope(TriggerScope.EachPipeline));

        Envelope<Unit> result = await bus.Send(new Mark());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "validate", "a", "each", "b", "each", "pipeline" }));
    }

    [Test]
    public async Task T5_a_validator_with_a_wide_scope_runs_before_a_before_hook_of_the_same_scope()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Gate>());

        Envelope<Unit> result = await bus.Send(new Gate());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "validate:send", "before:send", "validate:pipeline", "before:pipeline",
            "before:handler", "a", "before:handler", "b" }));
    }

    [Test]
    public async Task T6_behaviours_run_by_priority_and_with_one_priority_by_the_type_chain()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Tick>());

        Envelope<Unit> result = await bus.Send(new Tick());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "p5", "near", "wide", "r3", "after:near", "after:wide", "r0", "after:near", "after:wide" }));
    }

    [Test]
    public async Task T7_an_after_hook_of_each_handler_gets_the_result_of_its_handler_and_of_each_pipeline_the_local_outcome()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(), new PipelineBuilder<Bolt>());

        Envelope<Unit> result = await bus.Send(new Bolt());

        Assert.That(result.Error, Is.EqualTo(new Error("bolt.failed", "The bolt failed.")));
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "fail", "handler:bolt.failed", "ok", "handler:Success", "pipeline:bolt.failed" }));
    }

    [Test]
    public async Task T7_an_after_hook_of_each_pipeline_gets_its_local_outcome_and_of_each_send_the_result_of_the_send()
    {
        await using TestBus bus = TestBus.Start(new TriggerModule(),
            new PipelineBuilder<IAsk>().SetPriority(1),
            new PipelineBuilder<Ask>().Where<IHandler, IAudit>());

        Envelope<int> result = await bus.Send(new Ask());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "pipeline:4", "pipeline:audit.down", "send:4" }));
    }
}
