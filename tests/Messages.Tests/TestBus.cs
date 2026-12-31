using ABox.Composition.Installers;
using ABox.Messages;
using ABox.Messages.Bus;
using ABox.Messages.Envelopes;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests;

public sealed class TestBus: IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly AsyncServiceScope scope;

    private TestBus(ServiceProvider provider)
    {
        this.provider = provider;
        scope = provider.CreateAsyncScope();
    }

    public IBus Bus => Services.GetRequiredService<IBus>();

    public IReadOnlyList<string> Lines => Services.GetRequiredService<Lines>().All;

    public IServiceProvider Services => scope.ServiceProvider;

    public static TestBus Start(Module module, params PipelineBuilder[] pipelines)
    {
        return Start([module], pipelines);
    }

    public static TestBus Start(IReadOnlyList<Module> modules, params PipelineBuilder[] pipelines)
    {
        return Start(modules, _ => { }, pipelines);
    }

    public static TestBus Start(IReadOnlyList<Module> modules, Action<IServiceCollection> more, params PipelineBuilder[] pipelines)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddTypeScan(Module.ScopeOf(modules));
        foreach(Module module in modules)
        {
            module.Configure(services);
        }
        services.AddSingleton<Lines>();
        foreach(PipelineBuilder pipeline in pipelines)
        {
            services.AddPipeline(pipeline);
        }
        more(services);
        services.Install<MessagesInstaller>();
        return new TestBus(services.BuildServiceProvider());
    }

    public Task<Envelope<Unit>> Send(IMessage message)
    {
        return Bus.Send(message);
    }

    public Task<Envelope<TResponse>> Send<TResponse>(IMessage<TResponse> message)
    {
        return Bus.Send(message);
    }

    public async ValueTask DisposeAsync()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
    }
}
