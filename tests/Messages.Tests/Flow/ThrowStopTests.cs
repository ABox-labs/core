using ABox.Messages;
using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Pipelines;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Flow.ThrowStops;

public sealed class ThrowStopTests
{
    [Test]
    public async Task F5_Handler_is_the_default_of_the_bus_and_puts_the_throw_of_a_reaction_in_the_pipeline_result()
    {
        await using TestBus bus = TestBus.Start([new ThrowModule()], Pipeline<IFirst>(null).SetPriority(1), Pipeline<ISecond>(null));

        Result<int> result = await bus.Send(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:after", "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [Test]
    public async Task F5_Handler_on_a_pipeline_wins_over_Message_on_the_bus()
    {
        await using TestBus bus = TestBus.Start(
            [new ThrowModule()],
            services => services.StopOnThrow(ThrowStop.Message),
            Pipeline<IFirst>(ThrowStop.Handler).SetPriority(1),
            Pipeline<ISecond>(ThrowStop.Handler));

        Result<int> result = await bus.Send(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:after", "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Pipeline_stops_the_pipeline_of_a_reaction_throw_and_a_responder_in_another_pipeline_gives_the_value(bool onBus)
    {
        await using TestBus bus = Start(ThrowStop.Pipeline, onBus);

        Result<int> result = await bus.Send(new Blast());

        Assert.That(result.Value, Is.EqualTo(4));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:outcome:BreakFirst failed: first broke", "respond" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Message_stops_the_send_at_a_reaction_throw_and_the_throw_goes_to_the_caller(bool onBus)
    {
        await using TestBus bus = Start(ThrowStop.Message, onBus);

        InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new Blast()));

        Assert.That(thrown!.Message, Is.EqualTo("first broke"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "first:outcome:first broke" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Pipeline_stops_the_pipeline_of_a_responder_throw_and_a_typed_after_hook_and_the_send_get_the_fault(bool onBus)
    {
        await using TestBus bus = StartCrack(ThrowStop.Pipeline, onBus);

        Result<int> result = await bus.Send(new Crack());

        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "BreakResponder failed: responder broke")));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "crack:seen", "crack:typed:Fault" }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task F5_Message_gives_a_responder_throw_to_the_caller(bool onBus)
    {
        await using TestBus bus = StartCrack(ThrowStop.Message, onBus);

        InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new Crack()));

        Assert.That(thrown!.Message, Is.EqualTo("responder broke"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "crack:seen", "crack:typed:Fault" }));
    }

    [Test]
    public async Task F5_Pipeline_gives_the_fault_result_to_the_caller_of_a_message_with_only_reactions()
    {
        await using TestBus bus = TestBus.Start(new ThrowModule(), new PipelineBuilder<Quake>().StopOnThrow(ThrowStop.Pipeline));

        Result result = await bus.Send(new Quake());

        Assert.That(result.Error, Is.EqualTo(new Error("Fault", "BreakQuake failed: quake broke")));
        Assert.That(bus.Lines, Is.Empty);
    }

    [Test]
    public async Task F5_the_default_pipeline_uses_the_setting_of_the_bus()
    {
        await using TestBus bus = TestBus.Start([new ThrowModule()], services => services.StopOnThrow(ThrowStop.Message));

        InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new Rumble()));

        Assert.That(thrown!.Message, Is.EqualTo("rumble broke"));
        Assert.That(bus.Lines, Is.Empty);
    }

    [Test]
    public async Task F5_a_pipeline_that_Build_makes_uses_the_setting_of_the_bus()
    {
        await using TestBus bus = TestBus.Start([new ThrowModule()], services => services.StopOnThrow(ThrowStop.Message));
        Pipeline pipeline = new PipelineBuilder<Rumble>().Build(bus.Services);

        InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(() => pipeline.SendAsync(new Rumble()));

        Assert.That(thrown!.Message, Is.EqualTo("rumble broke"));
        Assert.That(bus.Lines, Is.Empty);
    }

    private static TestBus Start(ThrowStop stop, bool onBus)
    {
        return TestBus.Start(
            [new ThrowModule()],
            services => StopOnBus(services, stop, onBus),
            Pipeline<IFirst>(onBus ? null : stop).SetPriority(1),
            Pipeline<ISecond>(onBus ? null : stop));
    }

    private static TestBus StartCrack(ThrowStop stop, bool onBus)
    {
        return TestBus.Start(
            [new ThrowModule()],
            services => StopOnBus(services, stop, onBus),
            Pipeline<IFirst>(onBus ? null : stop).SetPriority(1),
            Pipeline<IBroken>(onBus ? null : stop));
    }

    private static void StopOnBus(IServiceCollection services, ThrowStop stop, bool onBus)
    {
        if(onBus)
        {
            services.StopOnThrow(stop);
        }
    }

    private static PipelineBuilder Pipeline<TMarker>(ThrowStop? stop) where TMarker : class
    {
        PipelineBuilder pipeline = new PipelineBuilder<IBlast>().Where<IBehaviour, TMarker>();
        return stop is { } setting ? pipeline.StopOnThrow(setting) : pipeline;
    }
}
