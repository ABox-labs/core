using ABox.Messages.Envelopes;
using Microsoft.Extensions.DependencyInjection;
using OpenMeters;

namespace Messages.Tests.Responders;

public sealed class OpenHandlerTests
{
    [Test]
    public async Task An_open_handler_and_its_validator_run_one_time_for_a_marked_type()
    {
        await using TestBus bus = TestBus.Start(new OpenMetersModule());

        Envelope<string> put = await bus.Send(new Put<Score>(3));

        Assert.That(put.Value, Is.EqualTo("Score 3"));
        Assert.That(LinesOf(bus), Is.EqualTo(new[] { "Tally Score 3" }));
    }

    [Test]
    public async Task An_open_handler_and_its_validator_run_one_time_for_a_type_with_no_mark()
    {
        await using TestBus bus = TestBus.Start(new OpenMetersModule());

        Envelope<string> put = await bus.Send(new Put<Coin>(5));

        Assert.That(put.Value, Is.EqualTo("Coin 5"));
        Assert.That(LinesOf(bus), Is.EqualTo(new[] { "Tally Coin 5" }));
    }

    [Test]
    public async Task An_open_validator_rejects_the_message_of_a_marked_type()
    {
        await using TestBus bus = TestBus.Start(new OpenMetersModule());

        Envelope<string> put = await bus.Send(new Put<Score>(-1));

        Assert.That(put.Error?.Code, Is.EqualTo("put.negative"));
    }

    [Test]
    public async Task An_open_reaction_runs_one_time_for_each_message()
    {
        await using TestBus bus = TestBus.Start(new OpenMetersModule());

        await bus.Send(new Changed<Score>());
        await bus.Send(new Changed<Coin>());

        Assert.That(LinesOf(bus), Is.EqualTo(new[] { "Changed Score", "Changed Coin" }));
    }

    [Test]
    public async Task An_open_handler_closes_over_two_types()
    {
        await using TestBus bus = TestBus.Start(new OpenMetersModule());

        Envelope<string> swap = await bus.Send(new Swap<Coin, Score>());

        Assert.That(swap.Value, Is.EqualTo("Coin to Score"));
    }

    [Test]
    public async Task A_message_that_the_open_handler_cannot_take_gives_the_constraint_in_the_error()
    {
        await using TestBus bus = TestBus.Start(new OpenMetersModule());

        Envelope<string> put = await bus.Send(new Put<Weight>(1));

        Assert.That(put.Error?.Message, Does.Contain("Weight does not meet the constraints of T: struct, IAmount"));
    }

    private static List<string> LinesOf(TestBus bus)
    {
        return bus.Services.GetRequiredService<MeterLog>().Lines;
    }
}
