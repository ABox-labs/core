using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.TypeScan;
using Messages.Tests.Scopes.Order.Bow;
using Messages.Tests.Scopes.Order.Hum;
using Messages.Tests.Scopes.Order.Lyre;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Scopes;

public sealed class ScopeOrderTests
{
    [Test]
    public async Task T6_each_send_hooks_of_one_priority_run_nearest_type_first_also_from_a_later_pipeline()
    {
        await using TestBus bus = TestBus.Start(
            new LyreModule(),
            new PipelineBuilder<Lyre>().Where<IAfterHook, IWideMark>(),
            new PipelineBuilder<ILyre>());

        await bus.Send(new Lyre());

        Assert.That(bus.Lines, Is.EqualTo(new[] { "a", "b", "near", "wide" }));
    }

    [Test]
    public async Task T7_typed_after_hooks_of_a_command_skip_the_reactions_and_get_the_responder_outcome_in_each_scope()
    {
        await using TestBus bus = TestBus.Start(new HumModule(), new PipelineBuilder(typeof(ICommand<>)));

        Result<Hummed> result = await bus.Send(new Hum());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(bus.Lines, Is.EqualTo(new[] {
            "fail", "responder", "typed:Success", "ok", "pipe:Success", "send:Success" }));
    }

    [Test]
    public async Task T6_a_pipeline_run_alone_puts_an_each_send_hook_of_a_higher_priority_before_an_each_pipeline_hook()
    {
        using ServiceProvider services = Services(new BowModule());

        await new PipelineBuilder<Bow>().Build(services).SendAsync(new Bow());

        Assert.That(services.GetRequiredService<Lines>().All, Is.EqualTo(new[] { "send:5", "pipe:0", "ok" }));
    }

    private static ServiceProvider Services(Module module)
    {
        return new ServiceCollection()
            .AddTypeScan(Module.ScopeOf(module))
            .AddSingleton<Lines>()
            .BuildServiceProvider();
    }
}
