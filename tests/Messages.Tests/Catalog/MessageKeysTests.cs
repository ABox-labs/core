using ABox.Composition.Installers;
using ABox.Messages;
using ABox.Messages.Catalog;
using ABox.Messages.Messages;
using Messages.Tests.Catalog.Keys;
using Messages.Tests.Catalog.Keys.Features.Notebook.Slices.Count;
using Messages.Tests.Catalog.Keys.Features.Notebook.Slices.Create;
using Messages.Tests.Catalog.Keys.Features.Tasks.Slices.Remove;
using Microsoft.Extensions.DependencyInjection;
using CreateTaskCommand = Messages.Tests.Catalog.Keys.Features.Tasks.Slices.Create.CreateCommand;

namespace Messages.Tests.Catalog;

public sealed class MessageKeysTests
{
    private static readonly TestCaseData[] keys = [
        new TestCaseData(typeof(CreateCommand), "notebook/create").SetArgDisplayNames("Command"),
        new TestCaseData(typeof(CreateTaskCommand), "tasks/create").SetArgDisplayNames("Command with the same name"),
        new TestCaseData(typeof(CountMessage), "notebook/count").SetArgDisplayNames("Request"),
        new TestCaseData(typeof(CreatedMessage), "notebook/created").SetArgDisplayNames("Event"),
        new TestCaseData(typeof(StartedMessage), "keys/started").SetArgDisplayNames("Default key"),
        new TestCaseData(typeof(RemoveCommand), "tasks/delete").SetArgDisplayNames("Attribute on the message"),
        new TestCaseData(typeof(RemoveAllCommand), "tasks/remove-all").SetArgDisplayNames("Attribute on the base message"),
    ];

    [TestCaseSource(nameof(keys))]
    public async Task A_replaced_key_service_and_the_catalog_give_the_same_key(Type message, string key)
    {
        await using TestBus bus = TestBus.Start(new KeysModule());

        Assert.That(bus.Services.GetRequiredService<MessageKeys>().Of(message), Is.EqualTo(key));
        Assert.That(
            bus.Services.GetRequiredService<MessageCatalog>().All.Single(entry => entry.Message == message).Key,
            Is.EqualTo(key));
    }

    [Test]
    public async Task A_key_service_that_is_registered_after_the_installer_replaces_the_default()
    {
        await using TestBus bus = TestBus.Start(
            [new KeysModule()], services => services.Install<MessagesInstaller>().AddSingleton<MessageKeys, FeatureKeys>());

        Assert.That(bus.Services.GetRequiredService<MessageKeys>(), Is.TypeOf<FeatureKeys>());
    }
}
