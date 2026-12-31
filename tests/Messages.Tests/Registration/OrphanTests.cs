using ABox.Messages;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Messages.Tests.OrphanUnseen;
using Messages.Tests.Registration.G6Derived;
using Messages.Tests.Registration.G6Dual;
using Messages.Tests.Registration.G6Empty;

namespace Messages.Tests.Registration;

public sealed class OrphanTests
{
    [Test]
    public async Task G6_a_validator_of_a_derived_validator_base_that_a_pipeline_names_is_no_orphan()
    {
        await using TestBus bus = TestBus.Start(
            [new G6DerivedModule()],
            services => services.WithoutDefaultPipeline(),
            new PipelineBuilder<IPassing>().Where<IValidator>(typeof(GateValidator<>)));

        Envelope<Unit> result = await bus.Send(new Passed());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "PassedCheck", "PassedReaction" }));
    }

    [Test]
    public async Task G2_G6_a_hook_that_a_pipeline_refuses_as_a_before_hook_and_accepts_as_an_after_hook_runs_only_after()
    {
        await using TestBus bus = TestBus.Start(
            [new G6DualModule()],
            services => services.WithoutDefaultPipeline(),
            new PipelineBuilder<IDual>().Where<IBeforeHook, IDualMark>());

        await bus.Send(new Dual());

        Assert.That(bus.Lines, Is.EqualTo(new[] { "DualReaction", "DualHook after" }));
    }

    [Test]
    public async Task R4_with_no_default_pipeline_a_message_with_a_response_and_only_reactions_gives_the_no_responder_text()
    {
        await using TestBus bus = TestBus.Start([new G6EmptyModule()], services => services.WithoutDefaultPipeline());

        Envelope<int> result = await bus.Send(new Taxed());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(result.Error?.Message, Is.EqualTo(
            "Messages.Tests.OrphanUnseen.Taxed returns Int32, and it has no responder, so its reactions do not run. "
            + "Add a responder: a class that implements IHandler<Taxed, Int32>, directly or through a handler base."));
        Assert.That(bus.Lines, Is.Empty);
    }

    [Test]
    public async Task G6_with_no_default_pipeline_the_no_pipeline_text_names_only_the_responder_that_no_pipeline_takes()
    {
        await using TestBus bus = TestBus.Start(
            [new G6EmptyModule()],
            services => services.WithoutDefaultPipeline(),
            new PipelineBuilder<Loaned>().Where<IHandler, LoanedReaction>());

        Envelope<int> result = await bus.Send(new Loaned());

        Assert.That(result.Error?.Message, Is.EqualTo(
            "Messages.Tests.OrphanUnseen.Loaned has the handlers LoanedResponder, but no pipeline takes them, "
            + "and the bus has no default pipeline. Add new PipelineBuilder<Loaned>(), or remove services.WithoutDefaultPipeline()."));
        Assert.That(bus.Lines, Is.Empty);
    }
}
