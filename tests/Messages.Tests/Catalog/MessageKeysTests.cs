using ABox.Messages;
using ABox.Messages.Catalog;
using ABox.Messages.Messages;
using Messages.Tests.Catalog.Keys;
using Messages.Tests.Catalog.Keys.Features.Notebook.Slices.Count;
using Messages.Tests.Catalog.Keys.Features.Notebook.Slices.Create;
using Messages.Tests.Catalog.Keys.Features.Tasks.Slices.Remove;
using Messages.Tests.Catalog.StoredNullKey;
using Microsoft.Extensions.DependencyInjection;
using CreateTaskCommand = Messages.Tests.Catalog.Keys.Features.Tasks.Slices.Create.CreateCommand;

namespace Messages.Tests.Catalog;

public sealed class MessageKeysTests
{
    private static readonly TestCaseData[] keys = [
        new TestCaseData(new CreateCommand(), "notebook/create").SetArgDisplayNames("Command"),
        new TestCaseData(new CreateTaskCommand(), "tasks/create").SetArgDisplayNames("Command with the same name"),
        new TestCaseData(new CountMessage(), "notebook/count").SetArgDisplayNames("Request"),
        new TestCaseData(new CreatedMessage(), "notebook/created").SetArgDisplayNames("Event"),
        new TestCaseData(new StartedMessage(), "keys/started").SetArgDisplayNames("Default key"),
        new TestCaseData(new RemoveCommand(), "tasks/delete").SetArgDisplayNames("Override in the message"),
    ];

    [TestCaseSource(nameof(keys))]
    public async Task A_replaced_key_service_and_the_catalog_give_the_same_key(IMessage message, string key)
    {
        await using TestBus bus = TestBus.Start(new KeysModule());

        Assert.That(bus.Services.GetRequiredService<MessageKeys>().Of(message), Is.EqualTo(key));
        Assert.That(
            bus.Services.GetRequiredService<MessageCatalog>().All.Single(entry => entry.Message == message.GetType()).Key,
            Is.EqualTo(key));
    }

    [Test]
    public async Task A_key_service_that_is_registered_after_the_bus_replaces_the_default()
    {
        await using TestBus bus = TestBus.Start(
            [new KeysModule()], services => services.AddBus().AddSingleton<MessageKeys, FeatureKeys>());

        Assert.That(bus.Services.GetRequiredService<MessageKeys>(), Is.TypeOf<FeatureKeys>());
    }

    [Test]
    public async Task A_key_that_is_only_the_data_of_the_message_throws()
    {
        await using TestBus bus = TestBus.Start(new StoredNullKeyModule());

        InvalidOperationException? error = Assert.Throws<InvalidOperationException>(
            () => bus.Services.GetRequiredService<MessageCatalog>());

        Assert.That(error!.Message, Does.StartWith($"The Key of {typeof(Titled).FullName} depends on the data of the message"));
    }
}
