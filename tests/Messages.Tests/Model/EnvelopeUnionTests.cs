using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace Messages.Tests.Model.EnvelopeUnions;

public sealed class EnvelopeUnionTests
{
    [TestCase(Weather.Clear, "value 21")]
    [TestCase(Weather.Closed, "error station.closed")]
    [TestCase(Weather.Broken, "exception The sensor broke.")]
    public async Task A_switch_on_a_send_reads_the_value_the_error_or_the_exception(Weather weather, string expected)
    {
        await using TestBus bus = TestBus.Start(new EnvelopeUnionModule());

        string text = await bus.Send(new ReadTemperature(weather)) switch
        {
            int degrees => $"value {degrees}",
            Error error => $"error {error.Code}",
            Exception exception => $"exception {exception.Message}",
        };

        Assert.That(text, Is.EqualTo(expected));
    }

    [TestCase(Weather.Clear)]
    [TestCase(Weather.Closed)]
    [TestCase(Weather.Broken)]
    public async Task Each_case_of_a_send_has_the_source_envelope(Weather weather)
    {
        await using TestBus bus = TestBus.Start(new EnvelopeUnionModule());

        Envelope<int> envelope = await bus.Send(new ReadTemperature(weather));

        Assert.That(envelope.Source!.Message, Is.EqualTo(new ReadTemperature(weather)));
        Assert.That(envelope.IsSuccess, Is.EqualTo(weather == Weather.Clear));
    }

    [Test]
    public void A_default_envelope_is_not_a_success_and_matches_no_case()
    {
        Envelope<int> envelope = default;

        Assert.That(envelope.IsSuccess, Is.False);
        Assert.That(envelope is null, Is.True);
    }

    [Test]
    public void An_exception_as_the_value_of_an_object_envelope_is_the_exception_case()
    {
        object value = new InvalidOperationException("broken");

        Envelope<object> envelope = value;

        Assert.That(envelope.Exception, Is.SameAs(value));
        Assert.That(envelope.IsSuccess, Is.False);
    }
}

public sealed class EnvelopeUnionModule: Module;

public enum Weather
{
    Clear,
    Closed,
    Broken,
}

public sealed record ReadTemperature(Weather Weather): Message<int>;

public sealed class Thermometer: Responder<ReadTemperature, int>
{
    public override async Task<Result<int>> HandleAsync(IEnvelope<ReadTemperature> envelope)
    {
        await Task.Yield();
        return envelope.Message.Weather switch
        {
            Weather.Clear => 21,
            Weather.Closed => new Error("station.closed", "The station is closed."),
            _ => throw new InvalidOperationException("The sensor broke."),
        };
    }
}
