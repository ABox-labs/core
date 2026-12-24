using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Microsoft.Extensions.DependencyInjection;
using OpenProbes;

namespace Messages.Tests.Responders;

public sealed class OpenCloseTests
{
    [Test]
    public async Task The_message_closes_an_open_responder_with_its_response_type()
    {
        ProbeLog log = new ProbeLog();
        await using TestBus bus = Start(log);

        Result<int> count = await bus.Send(new CountProbe());
        Result<string> name = await bus.Send(new NameProbe());

        Assert.That(count.IsSuccess, Is.True);
        Assert.That(name.IsSuccess, Is.True);
        Assert.That(count.Value, Is.EqualTo(0));
        Assert.That(name.Value, Is.Null);
        Assert.That(log.All, Is.EqualTo(new[] { "ProbeResponder Int32 CountProbe", "ProbeResponder String NameProbe" }));
    }

    [Test]
    public async Task The_message_closes_an_open_validator_and_an_open_hook_at_the_send()
    {
        ProbeLog log = new ProbeLog();
        await using TestBus bus = Start(log);

        Result<string> result = await bus.Send(new Examined());

        Assert.That(result.Value, Is.EqualTo("ExaminedResponder"));
        Assert.That(log.All, Is.EqualTo(new[] { "OpenCheck Examined", "OpenAfterHook Examined" }));
    }

    [Test]
    public async Task The_scan_close_and_the_send_close_of_an_open_validator_and_hook_give_one_run()
    {
        ProbeLog log = new ProbeLog();
        await using TestBus bus = Start(log);

        Result<string> result = await bus.Send(new Inspected());

        Assert.That(result.Value, Is.EqualTo("InspectedResponder"));
        Assert.That(log.All, Is.EqualTo(new[] { "OpenCheck Inspected", "OpenAfterHook Inspected" }));
    }

    private static TestBus Start(ProbeLog log)
    {
        return TestBus.Start([new OpenProbesModule()], services => services.AddSingleton(log), new PipelineBuilder<IMessage>());
    }
}
