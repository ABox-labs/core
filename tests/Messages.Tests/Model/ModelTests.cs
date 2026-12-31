using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Messages.Tests.Model.M1;
using Messages.Tests.Model.M2;
using Messages.Tests.Model.M3;
using Messages.Tests.Model.M4;
using Messages.Tests.Model.M5;
using Messages.Tests.Model.M6;
using Messages.Tests.Model.M7;

namespace Messages.Tests.Model;

public sealed class ModelTests
{
    private static readonly TestCaseData[] kindBases = [
        new TestCaseData(new KindValidator(), typeof(IValidator)).SetArgDisplayNames("Validator"),
        new TestCaseData(new KindBeforeHook(), typeof(IBeforeHook)).SetArgDisplayNames("BeforeHook"),
        new TestCaseData(new KindAfterHook(), typeof(IAfterHook)).SetArgDisplayNames("AfterHook"),
    ];

    [Test]
    public async Task M1_the_bus_routes_one_send_to_each_reached_pipeline_and_gives_one_result()
    {
        await using TestBus bus = TestBus.Start(
            new M1Module(),
            new PipelineBuilder<IWideRouted>().Runner<WideRunner>(),
            new PipelineBuilder<Routed>().Runner<NarrowRunner>());

        Envelope<string> result = await bus.Send(new Routed());

        Assert.That(result.Value, Is.EqualTo("RoutedResponder"));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "NarrowRunner", "RoutedResponder", "WideRunner", "WideRoutedReaction" }));
    }

    [Test]
    public async Task M2_a_send_of_a_message_with_a_response_returns_the_value_of_its_responder()
    {
        await using TestBus bus = TestBus.Start(new M2Module());

        Envelope<int> result = await bus.Send(new Doubled(4));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(8));
    }

    [Test]
    public async Task M2_a_send_of_a_message_with_no_response_returns_a_result_with_no_value()
    {
        await using TestBus bus = TestBus.Start(new M2Module());

        Envelope<Unit> result = await bus.Send(new Noted("one"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(Unit.Value));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "NotedReaction one" }));
    }

    [Test]
    public async Task M3_a_command_has_a_response_and_an_event_is_a_message_with_no_response()
    {
        await using TestBus bus = TestBus.Start(new M3Module());

        Envelope<Answer> asked = await bus.Send(new Asked("two"));
        Envelope<Unit> rang = await bus.Send(new Rang());

        Assert.That(typeof(IMessage<Answer>).IsAssignableFrom(typeof(Asked)), Is.True);
        Assert.That(asked.Value, Is.EqualTo(new Answer("two")));
        Assert.That(typeof(IMessage).IsAssignableFrom(typeof(Rang)), Is.True);
        Assert.That(typeof(Rang).GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessage<>)), Is.Empty);
        Assert.That(rang.IsSuccess, Is.True);
    }

    [TestCase(typeof(IHandler))]
    [TestCase(typeof(IValidator))]
    [TestCase(typeof(IBeforeHook))]
    [TestCase(typeof(IAfterHook))]
    public void M4_each_kind_of_behaviour_is_a_behaviour(Type kind)
    {
        Assert.That(typeof(IBehaviour).IsAssignableFrom(kind), Is.True);
    }

    [TestCaseSource(nameof(kindBases))]
    public void M4_T9_the_base_class_of_a_kind_gives_no_scope_and_the_priority_0(IBehaviour behaviour, Type kind)
    {
        Assert.That(kind.IsInstanceOfType(behaviour), Is.True);
        Assert.That(behaviour.Scope, Is.Null);
        Assert.That(behaviour.Priority, Is.Zero);
    }

    [Test]
    public async Task M5_a_handler_with_a_response_is_the_responder_and_a_handler_with_no_response_is_a_reaction()
    {
        await using TestBus bus = TestBus.Start(new M5Module());

        Envelope<int> result = await bus.Send(new Counted(5));

        Assert.That(result.Value, Is.EqualTo(6));
        Assert.That(bus.Lines, Is.EquivalentTo(new[] { "CountedResponder 5", "CountedReaction 5" }));
    }

    [Test]
    public async Task M6_a_hook_runs_in_each_reached_pipeline_that_its_message_type_matches()
    {
        await using TestBus bus = TestBus.Start(
            new M6Module(), new PipelineBuilder<IFirstSide>(), new PipelineBuilder<ISecondSide>());

        await bus.Send(new BothSides());

        Assert.That(bus.Lines, Is.EqualTo(new[] { "SidesHook", "FirstSideReaction", "SidesHook", "SecondSideReaction" }));
    }

    [Test]
    public async Task M7_a_hook_of_a_wide_type_runs_one_time_after_all_handlers_of_each_send_of_that_type()
    {
        await using TestBus bus = TestBus.Start(new M7Module(), new PipelineBuilder<IAudited>());

        await bus.Send(new Paid());
        await bus.Send(new Shipped());

        Assert.That(bus.Lines.Take(2), Is.EquivalentTo(new[] { "PaidReaction", "SecondPaidReaction" }));
        Assert.That(bus.Lines.Skip(2), Is.EqualTo(new[] { "AuditHook Paid", "ShippedReaction", "AuditHook Shipped" }));
    }
}
