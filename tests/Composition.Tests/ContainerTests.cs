using ABox.Composition;
using ABox.Composition.Autofac;
using ABox.Composition.Containers;
using ABox.Composition.Microsoft;
using ABox.Composition.Scopes;
using ABox.Composition.Services;
using Composition.Tests.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Composition.Tests;

[TestFixture(typeof(MicrosoftBridge))]
[TestFixture(typeof(AutofacBridge))]
public sealed class ContainerTests<TBridge> where TBridge : ContainerBridge, new()
{
    [Test]
    public void The_last_registration_wins()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddSingleton<Clock>();
            services.AddSingleton<Clock, FakeClock>();
        });

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<FakeClock>());
    }

    [Test]
    public void A_factory_takes_values_and_services()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddSingleton<Clock>();
            services.AddFactory<string, Card>();
            services.AddFactory<string, int, Card>();
        });

        Card card = root.Services.GetRequiredService<Func<string, Card>>()("hello");
        Card sized = root.Services.GetRequiredService<Func<string, int, Card>>()("hello", 3);

        Assert.That(card.Clock, Is.SameAs(root.Services.GetRequiredService<Clock>()));
        Assert.That((card.Title, sized.Size), Is.EqualTo(("hello", 3)));
    }

    [Test]
    public void A_child_shares_the_singletons_of_its_parent()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddSingleton<Clock>();
            services.AddSingleton<Clock, FakeClock>();
            services.AddKeyedSingleton<Clock>("wall");
        });
        using OwnedScope child = root.CreateChild();

        Assert.That(child.Services.GetServices<Clock>(), Is.EqualTo(root.Services.GetServices<Clock>()));
        Assert.That(child.Services.GetRequiredKeyedService<Clock>("wall"), Is.SameAs(root.Services.GetRequiredKeyedService<Clock>("wall")));
    }

    [Test]
    public void A_child_works_with_the_logging_of_the_platform()
    {
        using OwnedScope root = Root(services => services.AddLogging());
        using OwnedScope child = root.CreateChild();

        Assert.That(child.Services.GetRequiredService<ILogger<Clock>>(), Is.Not.Null);
    }

    [Test]
    public void A_child_disposes_its_scoped_services_and_not_the_shared_ones()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddSingleton<Connection>();
            services.AddScoped<Session>();
        });
        OwnedScope child = root.CreateChild();
        Connection connection = child.Services.GetRequiredService<Connection>();
        Session session = child.Services.GetRequiredService<Session>();

        child.Dispose();

        Assert.That(session.IsDisposed, Is.True);
        Assert.That(connection.IsDisposed, Is.False);
    }

    [Test]
    public async Task A_child_can_dispose_an_async_service()
    {
        await using OwnedScope root = Root(services => services.AddScoped<AsyncSession>());
        OwnedScope child = root.CreateChild();
        AsyncSession session = child.Services.GetRequiredService<AsyncSession>();

        await child.DisposeAsync();

        Assert.That(session.IsDisposed, Is.True);
    }

    private static OwnedScope Root(Action<IServiceCollection> configure)
    {
        return new CompositionRoot().Configure(configure).Build(new TBridge());
    }
}
