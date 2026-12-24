using ABox.Composition;
using ABox.Messages;
using ABox.Messages.Bus;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Installers;

public sealed class MessagesInstallerTests
{
    [Test]
    public async Task The_installer_gives_the_root_a_bus_that_sends()
    {
        ServiceCollection services = new ServiceCollection();
        new CompositionRoot()
            .Install<MessagesInstaller>()
            .Configure(context => context.Services.AddPipeline(new PipelineBuilder<Doubled>().Handlers(typeof(DoubledHandler))))
            .InstallTo(services);
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        Result<int> result = await scope.ServiceProvider.GetRequiredService<IBus>().Send(new Doubled(2));

        Assert.That(result.Value, Is.EqualTo(4));
    }
}

public sealed record Doubled(int Value): Message<int>;

public sealed class DoubledHandler: Handler<Doubled, int>
{
    public override Task<Result<int>> HandleAsync(IEnvelope<Doubled> envelope)
    {
        return Task.FromResult<Result<int>>(envelope.Message.Value * 2);
    }
}
