namespace Messages.Tests;

using ABox.Messages.Contracts;
using ABox.Messages.Handlers;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;

// A small app around the bus: a container with the types of the modules, and one scope.
public sealed class TestBus : IAsyncDisposable {
    readonly ServiceProvider provider;
    readonly AsyncServiceScope scope;

    TestBus(ServiceProvider provider) {
        this.provider = provider;
        scope = provider.CreateAsyncScope();
    }

    public IBus Bus => Services.GetRequiredService<IBus>();

    public IReadOnlyList<string> Lines => Services.GetRequiredService<Lines>().All;

    public IServiceProvider Services => scope.ServiceProvider;

    public static TestBus Start(Module module, params PipelineBuilder[] pipelines) => Start([module], pipelines);

    public static TestBus Start(IReadOnlyList<Module> modules, params PipelineBuilder[] pipelines) =>
        Start(modules, _ => { }, pipelines);

    public static TestBus Start(IReadOnlyList<Module> modules, Action<IServiceCollection> more, params PipelineBuilder[] pipelines) {
        var services = new ServiceCollection();
        services.AddTypeScan(Module.ScopeOf(modules));
        foreach (var module in modules) {
            module.Configure(services);
        }
        services.AddSingleton<Lines>();
        foreach (var pipeline in pipelines) {
            services.AddPipeline(pipeline);
        }
        more(services);
        services.AddBus();
        var provider = services.BuildServiceProvider();
        try {
            provider.GetRequiredService<Pipelines>().CheckStart();
        } catch {
            provider.Dispose();
            throw;
        }
        return new TestBus(provider);
    }

    public Task<Result> Publish(IMessage message) => Bus.Publish(message);

    public Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message) => Bus.Publish(message);

    public async ValueTask DisposeAsync() {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
    }
}
