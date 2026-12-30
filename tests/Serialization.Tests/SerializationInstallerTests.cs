using System.Text.Json;
using ABox.Composition;
using ABox.Composition.Installers;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Serialization;
using ABox.Serialization.Converters;
using ABox.Serialization.Converters.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Serialization.Tests;

public sealed class SerializationInstallerTests
{
    [Test]
    public void The_installer_gives_the_root_a_serializer_that_reads_the_type_scan()
    {
        ISerializer serializer = Serializer(new CompositionRoot().Install<TestsInstaller>().Install<SerializationInstaller>());

        Result<IMessage> message = serializer.FromJson<IMessage>(new Serialized("tests/pay", null));

        Assert.That(message.Value, Is.EqualTo(new SerializerTests.PayMessage()));
    }

    [Test]
    public void The_format_that_an_app_registers_after_the_installer_wins()
    {
        JsonFormat compact = new JsonFormat(writeOptions: new JsonSerializerOptions());
        ISerializer serializer = Serializer(new CompositionRoot()
            .Install<SerializationInstaller>()
            .Configure(context => context.Services.AddSingleton<IFormat>(compact)));

        Assert.That(serializer.ToJson(new Point(1)), Is.EqualTo("""{"X":1}""" + "\n"));
    }

    private static ISerializer Serializer(CompositionRoot root)
    {
        ServiceCollection services = new ServiceCollection();
        root.InstallTo(services);
        return services.BuildServiceProvider().GetRequiredService<ISerializer>();
    }

    public sealed record Point(int X);

    public sealed class TestsInstaller: Installer
    {
        protected override void Install(InstallContext context)
        {
        }
    }
}
