using ABox.Messages.Envelopes;
using ABox.Messages.Messages;
using Messages.Tests.R2Unseen;
using Messages.Tests.Responders.R1;
using Messages.Tests.Responders.R2Distance;
using Messages.Tests.Responders.R2Nearest;
using Messages.Tests.Responders.R2SendTie;
using Messages.Tests.Responders.R2StartTie;
using Messages.Tests.Responders.R3;
using Messages.Tests.Responders.R4;
using Messages.Tests.Responders.R5;

namespace Messages.Tests.Responders;

public sealed class ResponderTests
{
    private static readonly TestCaseData[] unhandled = [
        new TestCaseData(new Ignored()).SetArgDisplayNames("IMessage"),
        new TestCaseData(new IgnoredQuestion()).SetArgDisplayNames("IMessage<R>"),
    ];

    [Test]
    public async Task R1_a_send_of_a_message_with_two_response_types_throws()
    {
        await using TestBus bus = TestBus.Start(new R1Module());

        InvalidOperationException? error = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send((IMessage)new TwoAnswers()));

        Assert.That(error!.Message, Does.StartWith(
            "Messages.Tests.Responders.R1.TwoAnswers is a message with 2 responses"));
    }

    [Test]
    public async Task R2_the_nearest_responder_gives_the_response()
    {
        await using TestBus bus = TestBus.Start(new R2NearestModule());

        Envelope<string> leaf = await bus.Send(new Leaf());
        Envelope<string> root = await bus.Send(new Root());

        Assert.That(leaf.Value, Is.EqualTo("MiddleResponder"));
        Assert.That(root.Value, Is.EqualTo("RootResponder"));
    }

    [Test]
    public async Task R2_a_send_throws_for_two_responders_at_the_same_distance()
    {
        await using TestBus bus = TestBus.Start(new R2StartTieModule());

        InvalidOperationException? error = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new TiedOrder()));

        Assert.That(error!.Message, Does.StartWith("Messages.Tests.Responders.R2StartTie.TiedOrder has two nearest responders:")
            .And.Contain(nameof(LeftOrderResponder)).And.Contain(nameof(RightOrderResponder)));
    }

    [Test]
    public async Task R2_nearest_means_no_narrower_handled_type_so_a_base_class_and_an_unrelated_interface_tie()
    {
        await using TestBus bus = TestBus.Start(new R2DistanceModule());

        InvalidOperationException? error = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new Third()));

        Assert.That(error!.Message, Does.StartWith("Messages.Tests.Responders.R2Distance.Third has two nearest responders:")
            .And.Contain(nameof(FirstResponder)).And.Contain(nameof(MarkedResponder)));
    }

    [Test]
    public async Task R2_a_send_of_a_type_that_the_type_scan_did_not_see_throws_for_two_nearest_responders()
    {
        await using TestBus bus = TestBus.Start(new R2SendTieModule());

        InvalidOperationException? error = Assert.ThrowsAsync<InvalidOperationException>(() => bus.Send(new UnseenTie()));

        Assert.That(error!.Message, Does.StartWith("Messages.Tests.R2Unseen.UnseenTie has two nearest responders:"));
    }

    [Test]
    public async Task R3_each_reaction_of_a_message_runs()
    {
        await using TestBus bus = TestBus.Start(new R3Module());

        Envelope<Unit> result = await bus.Send(new Rang());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EquivalentTo(new[] { "FirstRangReaction", "SecondRangReaction", "ThirdRangReaction" }));
    }

    [Test]
    public async Task R4_a_message_with_a_response_and_only_reactions_does_not_run_and_gives_the_no_handler_error()
    {
        await using TestBus bus = TestBus.Start(new R4Module());

        Envelope<int> result = await bus.Send(new Asked());

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
        Assert.That(bus.Lines, Is.Empty);
    }

    [TestCaseSource(nameof(unhandled))]
    public async Task R5_a_message_with_no_handler_gives_the_no_handler_error(IMessage message)
    {
        await using TestBus bus = TestBus.Start(new R5Module());

        Envelope<Unit> result = await bus.Send(message);

        Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
    }
}
