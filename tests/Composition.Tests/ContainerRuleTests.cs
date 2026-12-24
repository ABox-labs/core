using ABox.Composition;
using ABox.Composition.Autofac;
using ABox.Composition.Containers;
using ABox.Composition.Microsoft;
using ABox.Composition.Scopes;
using Autofac;
using Composition.Tests.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Composition.Tests;

public sealed class ContainerRuleTests
{
    [Test]
    public void An_installer_can_configure_the_builder_of_the_container()
    {
        using OwnedScope root = Root(new AutofacBridge()).Build();

        Assert.That(root.Services.GetRequiredService<Clock>(), Is.TypeOf<FakeClock>());
    }

    [Test]
    public void A_rule_for_a_different_container_stops_the_build()
    {
        Assert.That(Root(new MicrosoftBridge()).Build,
            Throws.InvalidOperationException.With.Message.StartsWith("An installer configures the container builder Autofac.ContainerBuilder,"));
    }

    [Test]
    public void A_rule_stops_InstallTo()
    {
        Assert.That(() => Root(new AutofacBridge()).InstallTo(new ServiceCollection()),
            Throws.InvalidOperationException.With.Message.EndsWith("but InstallTo has no container. Use UseContainer and Build."));
    }

    [Test]
    public void A_root_with_no_container_stops_the_build()
    {
        Assert.That(new CompositionRoot().Build, Throws.InvalidOperationException.With.Message.StartsWith("The root has no container."));
    }

    [Test]
    public void The_Microsoft_container_does_not_copy_an_open_generic_singleton_to_a_child()
    {
        using OwnedScope root = new CompositionRoot()
            .Configure(context => context.Services.AddSingleton(typeof(Box<>)))
            .UseContainer(new MicrosoftBridge())
            .Build();

        Assert.That(() => root.CreateChild(), Throws.InvalidOperationException.With.Message.Contains("cannot share the open generic singleton"));
    }

    private static CompositionRoot Root(ContainerBridge container)
    {
        return new CompositionRoot()
            .Configure(context => context.ConfigureContainer<ContainerBuilder>(builder => builder.RegisterType<FakeClock>().As<Clock>()))
            .UseContainer(container);
    }
}
