using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Bus;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using MessageHooks;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Hub;

public sealed class MessageHookTests
{
    [Test]
    public async Task M7_an_each_send_hook_of_IMessage_records_each_send_of_S1_one_time_with_its_outcome_across_two_pipelines()
    {
        MessageLog log = new MessageLog();
        await using TestBus bus = TestBus.Start(
            [new HubModule(), new MessageHooksModule()],
            services => services.AddSingleton(log),
            new PipelineBuilder(typeof(ICommand<>)).Where<IHandler, IBuy>(),
            new PipelineBuilder<BuyCrate>().Where<IHandler, IAudit>());

        Envelope<Crate> bought = await bus.Send(new BuyCrate(2));
        Envelope<Crate> refused = await bus.Send(new BuyCrate(0));

        Assert.That(bought.Value, Is.EqualTo(new Crate(2)));
        Assert.That(refused.Error, Is.EqualTo(new Error("crate.count", "Buy one crate or more.")));
        Assert.That(log.All, Is.EqualTo(new[] { "record:CrateSpent:ok", "record:BuyCrate:ok", "record:BuyCrate:crate.count" }));
        Assert.That(bus.Lines, Is.EqualTo(new[] { "audit:2", "buy:2", "spent:20" }));
    }
}

public sealed class HubModule: Module;

public sealed record Crate(int Count);

public interface IBuy;

public interface IAudit;

public sealed record BuyCrate(int Count): Command<Crate>;

public sealed record CrateSpent(int Gold): Message;

public sealed class CrateSpentReaction(Lines lines): Reaction<CrateSpent>
{
    public override Task<Result> HandleAsync(IEnvelope<CrateSpent> envelope)
    {
        lines.Add($"spent:{envelope.Message.Gold}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class CheckCrate: Validator<BuyCrate>
{
    public override Error? Validate(IEnvelope<BuyCrate> envelope)
    {
        return envelope.Message.Count > 0 ? null : new Error("crate.count", "Buy one crate or more.");
    }
}

public sealed class AuditCrate(Lines lines): Reaction<BuyCrate>, IAudit
{
    public override Task<Result> HandleAsync(IEnvelope<BuyCrate> envelope)
    {
        lines.Add($"audit:{envelope.Message.Count}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class BuyCrateResponder(Lines lines, IBus bus): Responder<BuyCrate, Crate>, IBuy
{
    public override async Task<Result<Crate>> HandleAsync(IEnvelope<BuyCrate> envelope)
    {
        lines.Add($"buy:{envelope.Message.Count}");
        await bus.Send(new CrateSpent(envelope.Message.Count * 10));
        return new Crate(envelope.Message.Count);
    }
}
