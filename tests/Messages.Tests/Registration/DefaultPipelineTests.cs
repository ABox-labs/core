using ABox.Messages;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Messages.Tests.G5Unseen;
using Messages.Tests.Registration.G5Hooks;
using Messages.Tests.Registration.G5Own;
using Messages.Tests.Registration.G5Without;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Registration;

public sealed class DefaultPipelineTests
{
    [Test]
    public async Task G5_the_default_pipeline_runs_the_validators_and_hooks_of_its_messages()
    {
        await using TestBus bus = TestBus.Start(new G5HooksModule());

        Result result = await bus.Send(new Hooked());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "HookedCheck", "HookedBeforeHook", "HookedReaction", "HookedAfterHook" }));
    }

    [Test]
    public async Task G5_F1_a_default_pipeline_of_the_consumer_replaces_the_default_and_runs_each_handler_that_no_other_pipeline_takes()
    {
        await using TestBus bus = TestBus.Start(
            [new G5OwnModule()],
            services => services.AddDefaultPipeline(new PipelineBuilder<IMessage>().Runner<OwnDefaultRunner>()),
            new PipelineBuilder<Owned>().Filter<IHandler>(type => type == typeof(OwnedReaction)));

        await bus.Send(new Owned());
        await bus.Send(new Lone());

        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "OwnedReaction", "OwnDefaultRunner", "DefaultOwnedReaction", "OwnDefaultRunner", "LoneReaction" }));
    }

    [Test]
    public void G5_a_default_pipeline_of_a_type_that_is_not_IMessage_fails()
    {
        ArgumentException? error = Assert.Throws<ArgumentException>(
            () => new ServiceCollection().AddDefaultPipeline(new PipelineBuilder<Owned>()));

        Assert.That(error!.Message, Does.StartWith(
            "The default pipeline takes each message, so its type is IMessage, not Messages.Tests.Registration.G5Own.Owned. "
            + "Use new PipelineBuilder<IMessage>()."));
    }

    [Test]
    public async Task G5_without_the_default_pipeline_a_handler_of_another_pipeline_runs()
    {
        await using TestBus bus = TestBus.Start(
            [new G5WithoutModule()], services => services.WithoutDefaultPipeline(), new PipelineBuilder<Piped>());

        Result result = await bus.Send(new Piped());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "PipedReaction" }));
    }

    [Test]
    public async Task G5_without_the_default_pipeline_a_reaction_that_no_pipeline_takes_stops_the_send()
    {
        await using TestBus bus = TestBus.Start(
            [new G5OwnModule()],
            services => services.WithoutDefaultPipeline(),
            new PipelineBuilder<Owned>().Filter<IHandler>(type => type == typeof(OwnedReaction)));

        Result result = await bus.Send(new Owned());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(result.Error?.Message, Does.StartWith(
            "Messages.Tests.Registration.G5Own.Owned has the handlers DefaultOwnedReaction, but no pipeline takes them"));
        Assert.That(bus.Lines, Is.Empty);
    }

    [Test]
    public async Task G5_without_the_default_pipeline_a_send_of_a_type_that_the_type_scan_did_not_see_names_the_missing_pipeline()
    {
        await using TestBus bus = TestBus.Start(
            [new G5WithoutModule()], services => services.WithoutDefaultPipeline(), new PipelineBuilder<Piped>());

        Result result = await bus.Send(new Unpiped());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(result.Error?.Message, Is.EqualTo(
            "Messages.Tests.G5Unseen.Unpiped has the handlers UnpipedReaction, but no pipeline takes them, "
            + "and the bus has no default pipeline. Add new PipelineBuilder<Unpiped>(), or remove services.WithoutDefaultPipeline()."));
        Assert.That(bus.Lines, Is.Empty);
    }
}

public sealed class OwnDefaultRunner(Lines lines): IRunner
{
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        lines.Add(nameof(OwnDefaultRunner));
        return run(envelope);
    }
}
