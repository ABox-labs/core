using ABox.Composition.Installers;
using ABox.Messages;
using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Bus;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.Types;
using ABox.Types.Scan;
using Messages.Tests.Flow.HookAndHandler.Both;
using Messages.Tests.Flow.HookAndHandler.Fare;
using Messages.Tests.Flow.HookAndHandler.Listed;
using Messages.Tests.Flow.HookAndHandler.Silent;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Flow
{
    public sealed class HookAndHandlerTests
    {
        [Test]
        public async Task F1_a_default_pipeline_of_the_consumer_runs_after_the_reached_pipeline_also_with_a_higher_priority()
        {
            await using TestBus bus = TestBus.Start(
                [new FareModule()],
                services => services.AddDefaultPipeline(new PipelineBuilder<IMessage>().SetPriority(5)),
                new PipelineBuilder<Fared>().Where<IHandler, IFareSeen>());

            Envelope<int> result = await bus.Send(new Fared());

            Assert.That(result.Value, Is.EqualTo(3));
            Assert.That(bus.Lines, Is.EqualTo(new[] { "FaredSeen", "FaredResponder" }));
        }

        [Test]
        public async Task R5_a_message_with_no_handler_runs_no_hook_and_gives_the_no_handler_error()
        {
            await using TestBus bus = TestBus.Start(new SilentModule());

            Envelope<int> result = await bus.Send(new Unanswered());

            Assert.That(result.Error?.Code, Is.EqualTo("message.no_handler"));
            Assert.That(bus.Lines, Is.Empty);
        }

        [Test]
        public async Task M4_a_class_that_is_a_hook_and_a_handler_runs_as_both()
        {
            await using TestBus bus = TestBus.Start(new BothModule(), new PipelineBuilder<Chimed>());

            await bus.Send(new Chimed());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "hook:Chimed", "handle:Chimed" }));
        }

        [Test]
        public async Task A_built_pipeline_with_a_listed_handler_runs_only_that_handler_and_a_pipeline_with_no_list_runs_each_scanned_handler()
        {
            await using TestBus bus = TestBus.Start(new ListedModule());
            Pipeline listed = new PipelineBuilder<Twice>().Handlers(typeof(FirstTwice)).Build(bus.Services);
            Pipeline scanned = new PipelineBuilder<Twice>().Build(bus.Services);

            await listed.SendAsync(new Twice());
            await scanned.SendAsync(new Twice());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "first", "first", "second" }));
        }

        [Test]
        public async Task A_bus_with_a_listed_handler_and_an_empty_type_scan_runs_the_listed_handler()
        {
            Lines lines = new Lines();
            await using ServiceProvider provider = new ServiceCollection()
                .AddTypeScan(new TypeScope([], [], []))
                .Install<MessagesInstaller>()
                .AddSingleton(lines)
                .AddPipeline(new PipelineBuilder<Twice>().Handlers(typeof(FirstTwice)))
                .BuildServiceProvider();
            await using AsyncServiceScope scope = provider.CreateAsyncScope();

            Envelope<Unit> result = await scope.ServiceProvider.GetRequiredService<IBus>().Send(new Twice());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(lines.All, Is.EqualTo(new[] { "first" }));
        }
    }
}

namespace Messages.Tests.Flow.HookAndHandler.Fare
{
    public sealed class FareModule: Module;

    public interface IFareSeen;

    public sealed record Fared: Message<int>;

    public sealed class FaredResponder(Lines lines): Responder<Fared, int>
    {
        public override Task<Result<int>> HandleAsync(IEnvelope<Fared> envelope)
        {
            lines.Add(nameof(FaredResponder));
            return Task.FromResult<Result<int>>(3);
        }
    }

    public sealed class FaredSeen(Lines lines): Reaction<Fared>, IFareSeen
    {
        public override Task<Result> HandleAsync(IEnvelope<Fared> envelope)
        {
            lines.Add(nameof(FaredSeen));
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Flow.HookAndHandler.Silent
{
    public sealed class SilentModule: Module;

    public sealed record Unanswered: Message<int>;

    public sealed class UnansweredBefore(Lines lines): BeforeHook<Unanswered>
    {
        public override Task<Unanswered> BeforeAsync(IEnvelope<Unanswered> envelope)
        {
            lines.Add(nameof(UnansweredBefore));
            return Task.FromResult(envelope.Message);
        }
    }

    public sealed class UnansweredAfter(Lines lines): AfterHook<Unanswered>
    {
        public override TriggerScope? Scope => TriggerScope.EachMessage;

        public override Task AfterAsync(IEnvelope<Unanswered> envelope, IMessageResult outcome)
        {
            lines.Add(nameof(UnansweredAfter));
            return Task.CompletedTask;
        }
    }
}

namespace Messages.Tests.Flow.HookAndHandler.Both
{
    public sealed class BothModule: Module;

    public sealed record Chimed: Message;

    public sealed class ChimedHookAndHandler(Lines lines): BeforeHook<Chimed>, IHandler<Chimed>
    {
        public override Task<Chimed> BeforeAsync(IEnvelope<Chimed> envelope)
        {
            lines.Add("hook:Chimed");
            return Task.FromResult(envelope.Message);
        }

        public Task<Result> HandleAsync(IEnvelope<Chimed> envelope)
        {
            lines.Add("handle:Chimed");
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Flow.HookAndHandler.Listed
{
    public sealed class ListedModule: Module;

    public sealed record Twice: Message;

    public sealed class SecondTwice(Lines lines): Reaction<Twice>
    {
        public override Task<Result> HandleAsync(IEnvelope<Twice> envelope)
        {
            lines.Add("second");
            return Task.FromResult(Result.Success);
        }
    }

    public sealed class FirstTwice(Lines lines): Reaction<Twice>
    {
        public override int Priority => 1;

        public override Task<Result> HandleAsync(IEnvelope<Twice> envelope)
        {
            lines.Add("first");
            return Task.FromResult(Result.Success);
        }
    }
}
