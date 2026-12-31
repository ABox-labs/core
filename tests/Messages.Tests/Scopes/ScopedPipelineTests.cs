using ABox.Composition.Installers;
using ABox.Messages;
using ABox.Messages.Bus;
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

        Envelope<Unit> result = await Send(a);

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

    private static ServiceProvider Services(PipelineBuilder pipeline, Action<IServiceCollection>? more = null)
    {
        IServiceCollection services = new ServiceCollection()
            .AddTypeScan(Module.ScopeOf(new ScopedPipelineModule()))
            .Install<MessagesInstaller>()
            .AddSingleton<Lines>()
            .AddScoped<ScopeName>()
            .AddPipeline(pipeline);
        more?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static IServiceScope Scope(IServiceProvider services, string name)
    {
        IServiceScope scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ScopeName>().Name = name;
        return scope;
    }

    private static Task<Envelope<Unit>> Send(IServiceScope scope)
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

public sealed class TickReaction(Lines lines, ScopeName scope): Reaction<Tick>
{
    public override Task<Result> HandleAsync(IEnvelope<Tick> envelope)
    {
        lines.Add($"react:{scope.Name}");
        return Task.FromResult(Result.Success);
    }
}
