using ABox.Composition;
using ABox.Composition.Autofac;
using ABox.Composition.Microsoft;
using ABox.Composition.Scopes;
using ABox.Composition.Services;
using Composition.Tests.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Composition.Tests;

public sealed class ReplacementTests
{
    [Test]
    public void A_factory_uses_the_services_of_its_scope()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddScoped<Clock>();
            services.AddFactory<string, Card>();
        });
        using OwnedScope child = root.CreateChild(services => services.AddScoped<Clock, FakeClock>());

        Assert.That(child.Services.GetRequiredService<Func<string, Card>>()("hello").Clock, Is.TypeOf<FakeClock>());
    }

    [Test]
    public void A_child_replaces_a_service_only_for_itself()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddScoped<Clock>();
            services.AddScoped<Page>();
        });
        using OwnedScope child = root.CreateChild(services => services.AddScoped<Clock, FakeClock>());

        Assert.That(child.Services.GetRequiredService<Page>().Clock, Is.TypeOf<FakeClock>());
        Assert.That(root.Services.GetRequiredService<Page>().Clock, Is.TypeOf<Clock>());
    }

    [Test]
    public void The_replacement_applies_in_the_scopes_below_a_child()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddScoped<Clock>();
            services.AddScoped<Page>();
        });
        using OwnedScope child = root.CreateChild(services => services.AddScoped<Clock, FakeClock>());
        using OwnedScope grandchild = child.Services.GetRequiredService<Scope>().CreateChild();
        using IServiceScope standard = child.Services.CreateScope();

        Assert.That(grandchild.Services.GetRequiredService<Page>().Clock, Is.TypeOf<FakeClock>());
        Assert.That(standard.ServiceProvider.GetRequiredService<Page>().Clock, Is.TypeOf<FakeClock>());
        Assert.That(standard.ServiceProvider.GetRequiredService<Page>(), Is.Not.SameAs(child.Services.GetRequiredService<Page>()));
    }

    [Test]
    public void A_child_disposes_its_own_services_and_not_the_shared_ones()
    {
        using OwnedScope root = Root(services =>
        {
            services.AddSingleton<Connection>();
            services.AddScoped<Clock>();
        });
        OwnedScope child = root.CreateChild(services => services.AddSingleton<Session>());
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
    public void The_Microsoft_container_cannot_replace_services_in_a_child()
    {
        using OwnedScope root = new CompositionRoot().Build(new MicrosoftBridge());

        Assert.That(() => root.CreateChild(services => services.AddSingleton<Clock>()),
            Throws.TypeOf<NotSupportedException>().With.Message.StartsWith("The container of MicrosoftBridge cannot replace services in a child scope."));
    }

    private static OwnedScope Root(Action<IServiceCollection> configure)
    {
        return new CompositionRoot().Configure(configure).Build(new AutofacBridge());
    }
}
