using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace Messages.Tests.Handlers;

public sealed class HandlerTests
{
    [Test]
    public async Task A_handler_returns_its_response()
    {
        await using TestBus bus = TestBus.Start(new HandlerModule());

        Envelope<int> result = await bus.Send(new Double(4));

        Assert.That(result.Value, Is.EqualTo(8));
    }

    [Test]
    public async Task The_handler_with_the_higher_priority_runs_first()
    {
        await using TestBus bus = TestBus.Start(new HandlerModule());

        await bus.Send(new Opened());

        Assert.That(bus.Lines, Is.EqualTo(new[] { nameof(Second), nameof(First) }));
    }
}

public sealed class HandlerModule: Module;

public sealed record Double(int Value): Message<int>;

public sealed class DoubleHandler: Handler<Double, int>
{
    public override Task<Result<int>> HandleAsync(IEnvelope<Double> envelope)
    {
        return Task.FromResult<Result<int>>(envelope.Message.Value * 2);
    }
}

public sealed record Opened: Message;

public sealed class First(Lines lines): Handler<Opened>
{
    public override Task<Result> HandleAsync(IEnvelope<Opened> envelope)
    {
        lines.Add(nameof(First));
        return Task.FromResult(Result.Success);
    }
}

public sealed class Second(Lines lines): Handler<Opened>
{
    public override int Priority => 1;

    public override Task<Result> HandleAsync(IEnvelope<Opened> envelope)
    {
        lines.Add(nameof(Second));
        return Task.FromResult(Result.Success);
    }
}
