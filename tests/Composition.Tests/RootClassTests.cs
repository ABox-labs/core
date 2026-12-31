using ABox.Composition;
using ABox.Composition.Microsoft;
using ABox.Composition.Scopes;
using Composition.Tests.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Composition.Tests;

public sealed class RootClassTests
{
    [Test]
    public void An_app_can_write_its_own_root_class()
    {
        using OwnedScope root = new ClockRoot().Build(new MicrosoftBridge());

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<FakeClock>());
    }

    [Test]
    public void The_entry_point_can_change_the_root_of_an_app()
    {
        using OwnedScope root = new ClockRoot().Configure(services => services.AddSingleton<Clock>()).Build(new MicrosoftBridge());

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<Clock>());
    }

    private sealed class ClockRoot: CompositionRoot
    {
        public ClockRoot()
        {
            Configure(services => services.AddSingleton<Clock, FakeClock>());
        }
    }
}
