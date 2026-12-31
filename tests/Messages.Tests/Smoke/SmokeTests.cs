using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace Messages.Tests.Smoke;

public sealed class SmokeTests
{
    [Test]
    public async Task M2_a_send_of_a_message_with_no_response_returns_a_result()
    {
        await using TestBus bus = TestBus.Start(new SmokeModule());

        Envelope<Unit> result = await bus.Send(new Pinged("one"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] { "PingedReaction one" }));
    }
}

public sealed class SmokeModule: Module;

public sealed record Pinged(string Text): Message;

public sealed class PingedReaction(Lines lines): Reaction<Pinged>
{
    public override Task<Result> HandleAsync(IEnvelope<Pinged> envelope)
    {
        lines.Add($"{nameof(PingedReaction)} {envelope.Message.Text}");
        return Task.FromResult(Result.Success);
    }
}
