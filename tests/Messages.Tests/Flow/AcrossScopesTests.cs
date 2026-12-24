using ABox.Messages;
using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Bus;
using ABox.Messages.Bus.Scopes;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Flow.AcrossScopes;

public sealed class AcrossScopesTests
{
    private static readonly TimeSpan wait = TimeSpan.FromSeconds(5);

    [Test]
    public async Task F6_AcrossScopes_runs_the_local_run_again_in_each_joined_scope_with_its_hooks()
    {
        using ServiceProvider services = new ServiceCollection()
            .AddTypeScan(Module.ScopeOf(new AcrossModule()))
            .AddSingleton<Lines>()
            .AddSingleton(new HookCount(3))
            .AddScoped<ScopeName>()
            .AddPipeline(new PipelineBuilder<Tock>().AcrossScopes())
            .BuildServiceProvider();
        using IServiceScope a = services.CreateScope();
        using IServiceScope b = services.CreateScope();
        using IServiceScope c = services.CreateScope();
        using IDisposable joinedA = Join(a, "a");
        using IDisposable joinedB = Join(b, "b");
        using IDisposable joinedC = Join(c, "c");

        Result result = await a.ServiceProvider.GetRequiredService<IBus>().Send(new Tock());
        await services.GetRequiredService<HookCount>().Reached.WaitAsync(wait);

        IReadOnlyList<string> lines = services.GetRequiredService<Lines>().All;
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(lines.Take(2), Is.EqualTo(new[] { "react:a", "hook:a" }));
        Assert.That(lines.Where(l => l.EndsWith(":b", StringComparison.Ordinal)), Is.EqualTo(new[] { "react:b", "hook:b" }));
        Assert.That(lines.Where(l => l.EndsWith(":c", StringComparison.Ordinal)), Is.EqualTo(new[] { "react:c", "hook:c" }));
        Assert.That(lines, Has.Count.EqualTo(6));
    }

    private static IDisposable Join(IServiceScope scope, string name)
    {
        scope.ServiceProvider.GetRequiredService<ScopeName>().Name = name;
        return scope.ServiceProvider.JoinRouter();
    }
}

public sealed class AcrossModule: Module;

public sealed class ScopeName
{
    public string Name { get; set; } = "";
}

public sealed class HookCount(int expected)
{
    private readonly TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int count;

    public Task Reached => reached.Task;

    public void Add()
    {
        if(Interlocked.Increment(ref count) == expected)
        {
            reached.TrySetResult();
        }
    }
}

public sealed record Tock: Message;

public sealed class TockReaction(Lines lines, ScopeName scope): Reaction<Tock>
{
    public override Task<Result> HandleAsync(IEnvelope<Tock> envelope)
    {
        lines.Add($"react:{scope.Name}");
        return Task.FromResult(Result.Success);
    }
}

public sealed class TockAfter(Lines lines, ScopeName scope, HookCount count): AfterHook<Tock>
{
    public override TriggerScope? Scope => TriggerScope.EachPipeline;

    public override Task AfterAsync(IEnvelope<Tock> envelope, IMessageResult outcome)
    {
        lines.Add($"hook:{scope.Name}");
        count.Add();
        return Task.CompletedTask;
    }
}
