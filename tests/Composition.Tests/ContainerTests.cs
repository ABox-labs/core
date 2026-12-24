using ABox.Composition;
using ABox.Composition.Autofac;
using ABox.Composition.Containers;
using ABox.Composition.Installers;
using ABox.Composition.Microsoft;
using ABox.Composition.Scopes;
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
        using OwnedScope root = Root(context =>
        {
            context.Single<Clock>();
            context.Single<Clock, FakeClock>();
        });

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<FakeClock>());
    }

    [Test]
    public void A_factory_takes_values_and_services()
    {
        using OwnedScope root = Root(context =>
        {
            context.Single<Clock>();
            context.Factory<string, Card>();
            context.Factory<string, int, Card>();
        });

        Card card = root.Services.GetRequiredService<Func<string, Card>>()("hello");
        Card sized = root.Services.GetRequiredService<Func<string, int, Card>>()("hello", 3);

        Assert.That(card.Clock, Is.SameAs(root.Services.GetRequiredService<Clock>()));
        Assert.That((card.Title, sized.Size), Is.EqualTo(("hello", 3)));
    }

    [Test]
    public void A_factory_uses_the_services_of_its_scope()
    {
        using OwnedScope root = Root(context =>
        {
            context.Scoped<Clock>();
            context.Factory<string, Card>();
        });
        using OwnedScope child = root.CreateChild(services => services.Scoped<Clock, FakeClock>());

        Assert.That(child.Services.GetRequiredService<Func<string, Card>>()("hello").Clock, Is.TypeOf<FakeClock>());
    }

    [Test]
    public void A_child_replaces_a_service_only_for_itself()
    {
        using OwnedScope root = Root(context =>
        {
            context.Scoped<Clock>();
            context.Scoped<Page>();
        });
        using OwnedScope child = root.CreateChild(services => services.Scoped<Clock, FakeClock>());

        Assert.That(child.Services.GetRequiredService<Page>().Clock, Is.TypeOf<FakeClock>());
        Assert.That(root.Services.GetRequiredService<Page>().Clock, Is.TypeOf<Clock>());
    }

    [Test]
    public void The_replacement_applies_in_the_scopes_below_a_child()
    {
        using OwnedScope root = Root(context =>
        {
            context.Scoped<Clock>();
            context.Scoped<Page>();
        });
        using OwnedScope child = root.CreateChild(services => services.Scoped<Clock, FakeClock>());
        using OwnedScope grandchild = child.Services.GetRequiredService<Scope>().CreateChild();
        using IServiceScope standard = child.Services.CreateScope();

        Assert.That(grandchild.Services.GetRequiredService<Page>().Clock, Is.TypeOf<FakeClock>());
        Assert.That(standard.ServiceProvider.GetRequiredService<Page>().Clock, Is.TypeOf<FakeClock>());
        Assert.That(standard.ServiceProvider.GetRequiredService<Page>(), Is.Not.SameAs(child.Services.GetRequiredService<Page>()));
    }

    [Test]
    public void A_child_shares_the_singletons_of_its_parent()
    {
        using OwnedScope root = Root(context =>
        {
            context.Single<Clock>();
            context.Single<Clock, FakeClock>();
            context.Services.AddKeyedSingleton<Clock>("wall");
        });
        using OwnedScope child = root.CreateChild();

        Assert.That(child.Services.GetServices<Clock>(), Is.EqualTo(root.Services.GetServices<Clock>()));
        Assert.That(child.Services.GetRequiredKeyedService<Clock>("wall"), Is.SameAs(root.Services.GetRequiredKeyedService<Clock>("wall")));
    }

    [Test]
    public void A_child_disposes_its_own_services_and_not_the_shared_ones()
    {
        using OwnedScope root = Root(context =>
        {
            context.Single<Connection>();
            context.Scoped<Clock>();
        });
        OwnedScope child = root.CreateChild(services => services.Single<Session>());
        Connection connection = child.Services.GetRequiredService<Connection>();
        Session session = child.Services.GetRequiredService<Session>();
        using(IServiceScope below = child.Services.CreateScope())
        {
            Assert.That(below.ServiceProvider.GetRequiredService<Session>(), Is.SameAs(session));
        }
        Assert.That(session.IsDisposed, Is.False);

        child.Dispose();

        Assert.That(session.IsDisposed, Is.True);
        Assert.That(connection.IsDisposed, Is.False);
        root.Dispose();
        Assert.That(connection.IsDisposed, Is.True);
    }

    [Test]
    public async Task A_child_can_dispose_an_async_service()
    {
        await using OwnedScope root = Root(context => context.Single<Clock>());
        OwnedScope child = root.CreateChild(services =>
        {
            services.Single<AsyncSession>();
            services.Scoped<Page>();
        });
        AsyncSession session = child.Services.GetRequiredService<AsyncSession>();

        await child.DisposeAsync();

        Assert.That(session.IsDisposed, Is.True);
    }

    [Test]
    public void A_child_works_with_the_logging_of_the_platform()
    {
        using OwnedScope root = Root(context => context.Services.AddLogging());
        using OwnedScope child = root.CreateChild();

        Assert.That(child.Services.GetRequiredService<ILogger<Clock>>(), Is.Not.Null);
    }

    private static OwnedScope Root(Action<InstallContext> configure)
    {
        return new CompositionRoot().Configure(configure).UseContainer(new TBridge()).Build();
    }
}
