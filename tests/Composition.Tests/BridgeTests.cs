using ABox.Composition;
using ABox.Composition.Autofac;
using ABox.Composition.Scopes;
using Autofac;
using Composition.Tests.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Composition.Tests;

public sealed class BridgeTests
{
    [Test]
    public void The_app_can_configure_Autofac_directly()
    {
        using OwnedScope root = new CompositionRoot()
            .UseContainer(new AutofacBridge(builder => builder.RegisterType<FakeClock>().As<Clock>()))
            .Build();

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<FakeClock>());
    }

    [Test]
    public void A_root_with_no_container_stops_the_build()
    {
        Assert.That(new CompositionRoot().Build, Throws.InvalidOperationException.With.Message.StartsWith("The root has no container."));
    }

    [Test]
    public void A_root_shows_its_container_to_a_host()
    {
        AutofacBridge bridge = new AutofacBridge();

        Assert.That(new CompositionRoot().ContainerBridge, Is.Null);
        Assert.That(new CompositionRoot().UseContainer(bridge).ContainerBridge, Is.SameAs(bridge));
    }
}
