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
            .Build(new AutofacBridge(builder => builder.RegisterType<FakeClock>().As<Clock>()));

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<FakeClock>());
    }
}
