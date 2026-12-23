using ABox.Messages.Contracts;
using ABox.Messages.Handlers;

namespace Messages.Tests.Handlers;

public sealed class HandlerTests
{
    [Test]
    public async Task A_handler_returns_its_response()
    {
        await using TestBus bus = TestBus.Start(new HandlerModule());

        Result<int> result = await bus.Publish(new Double(4));

        Assert.That(result.Value, Is.EqualTo(8));
    }

    [Test]
    public async Task The_handler_with_the_higher_priority_runs_first()
    {
        await using TestBus bus = TestBus.Start(new HandlerModule());

        await bus.Publish(new Opened());

        Assert.That(bus.Lines, Is.EqualTo(new[] { nameof(Second), nameof(First) }));
    }
}

public sealed class HandlerModule: Module;

public sealed record Double(int Value): IMessage<int>;

public sealed class DoubleHandler: Handler<Double, int>
{
    public override Task<Result<int>> HandleAsync(IEnvelope<Double> envelope)
    {
        return Task.FromResult<Result<int>>(envelope.Message.Value * 2);
    }
}

public sealed record Opened: IMessage;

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
