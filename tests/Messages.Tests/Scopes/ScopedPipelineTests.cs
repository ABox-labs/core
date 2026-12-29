using ABox.Messages;
using ABox.Messages.Bus;
using ABox.Messages.Bus.Scopes;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Scopes.ScopedPipeline;

public sealed class ScopedPipelineTests
{
    [Test]
    public async Task A_runner_uses_the_scoped_services_of_its_scope_and_stays_for_all_sends_of_the_scope()
    {
        await using ServiceProvider services = Services(new PipelineBuilder<Tick>().Runner<CountRunner>());
        using IServiceScope a = Scope(services, "a");
        using IServiceScope b = Scope(services, "b");

        await Send(a);
        await Send(a);
        await Send(b);

        Assert.That(Lines(services), Is.EqualTo(new[] { "run:a:1", "react:a", "run:a:2", "react:a", "run:b:1", "react:b" }));
    }

    [Test]
    public async Task A_runner_can_have_the_bus_in_its_constructor()
    {
        await using ServiceProvider services = Services(new PipelineBuilder<Tick>().Runner<BusRunner>());
        using IServiceScope a = Scope(services, "a");

        Result result = await Send(a);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task The_scope_disposes_a_runner_that_the_app_registers()
    {
        await using ServiceProvider services = Services(
            new PipelineBuilder<Tick>().Runner<CountRunner>(), more => more.AddScoped<CountRunner>());

        using(IServiceScope a = Scope(services, "a"))
        {
            await Send(a);
        }

        Assert.That(Lines(services), Is.EqualTo(new[] { "run:a:1", "react:a", "dispose:a" }));
    }

    [Test]
    public async Task AcrossScopes_uses_the_runner_of_the_other_scope()
    {
        await using ServiceProvider services = Services(new PipelineBuilder<Tick>().Runner<CountRunner>().AcrossScopes());
        using IServiceScope a = Scope(services, "a", "ann");
        using IServiceScope b = Scope(services, "b", "ann");

        await Send(a);
        await services.GetRequiredService<Reactions>().WaitAsync(2);

        Assert.That(Lines(services), Is.EqualTo(new[] { "run:a:1", "react:a", "run:b:1", "react:b" }));
    }

    [Test]
    public async Task AcrossScopes_reaches_only_the_scopes_of_the_user_of_the_sender()
    {
        await using ServiceProvider services = Services(new PipelineBuilder<Tick>().AcrossScopes());
        using IServiceScope sender = Scope(services, "sender", "ann");
        using IServiceScope tab = Scope(services, "tab", "ann");
        using IServiceScope other = Scope(services, "other", "bob");

        await Send(sender);
        await services.GetRequiredService<Reactions>().WaitAsync(2);
        await Task.Delay(100);

        Assert.That(Lines(services), Is.EqualTo(new[] { "react:sender", "react:tab" }));
    }

    [Test]
    public async Task AcrossScopes_reaches_no_other_scope_if_the_sender_did_not_join()
    {
        await using ServiceProvider services = Services(new PipelineBuilder<Tick>().AcrossScopes());
        using IServiceScope sender = Scope(services, "sender");
        using IServiceScope joined = Scope(services, "joined", "ann");
        using IServiceScope single = Scope(services, "single");

        await Send(sender);
        await Task.Delay(100);

        Assert.That(Lines(services), Is.EqualTo(new[] { "react:sender" }));
    }

    [TestCase("")]
    [TestCase(null)]
    public async Task JoinRouter_with_no_user_fails(string? user)
    {
        await using ServiceProvider services = Services(new PipelineBuilder<Tick>());
        using IServiceScope scope = Scope(services, "a");

        Assert.That(() => scope.ServiceProvider.JoinRouter(user!), Throws.ArgumentException);
    }

    private static ServiceProvider Services(PipelineBuilder pipeline, Action<IServiceCollection>? more = null)
    {
        IServiceCollection services = new ServiceCollection()
            .AddTypeScan(Module.ScopeOf(new ScopedPipelineModule()))
            .AddSingleton<Lines>()
            .AddSingleton<Reactions>()
            .AddScoped<ScopeName>()
            .AddPipeline(pipeline);
        more?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static IServiceScope Scope(IServiceProvider services, string name, string? user = null)
    {
        IServiceScope scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ScopeName>().Name = name;
        if(user is not null)
        {
            scope.ServiceProvider.JoinRouter(user);
        }
        return scope;
    }

    private static Task<Result> Send(IServiceScope scope)
    {
        return scope.ServiceProvider.GetRequiredService<IBus>().Send(new Tick());
    }

    private static IReadOnlyList<string> Lines(IServiceProvider services)
    {
        return services.GetRequiredService<Lines>().All;
    }
}

public sealed class ScopedPipelineModule: Module;

public sealed class ScopeName
{
    public string Name { get; set; } = "";
}

public sealed class Reactions
{
    private readonly SemaphoreSlim done = new(0);

    public void Add()
    {
        done.Release();
    }

    public async Task WaitAsync(int count)
    {
        for(int i = 0; i < count; i++)
        {
            Assert.That(await done.WaitAsync(TimeSpan.FromSeconds(5)), Is.True);
        }
    }
}

public sealed class CountRunner(Lines lines, ScopeName scope): IRunner, IDisposable
{
    private int count;

    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        lines.Add($"run:{scope.Name}:{++count}");
        return run(envelope);
    }

    public void Dispose()
    {
        lines.Add($"dispose:{scope.Name}");
    }
}

public sealed class BusRunner(IBus bus): IRunner
{
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        return bus is null ? Task.CompletedTask : run(envelope);
    }
}

public sealed record Tick: Message;

public sealed class TickReaction(Lines lines, ScopeName scope, Reactions reactions): Reaction<Tick>
{
    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope)
    {
        lines.Add($"react:{scope.Name}");
        reactions.Add();
        return Task.FromResult(Result.Success);
    }
}
