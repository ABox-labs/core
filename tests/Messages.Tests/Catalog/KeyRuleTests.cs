using System.Text.Json;
using ABox.Messages.Catalog;
using ABox.Messages.Messages;
using KeyRules;
using KeyRules.Features.Notebook.Slices.Count;
using KeyRules.Features.Notebook.Slices.Create;
using KeyRules.Features.Tasks.Slices.Remove;
using Messages.Tests.Catalog.Shop;
using Microsoft.Extensions.DependencyInjection;
using CreateTaskCommand = KeyRules.Features.Tasks.Slices.Create.CreateCommand;

namespace Messages.Tests.Catalog;

public sealed class KeyRuleTests
{
    private static readonly TestCaseData[] keys = [
        new TestCaseData(new CreateCommand(), "notebook/create").SetArgDisplayNames("Command"),
        new TestCaseData(new CreateTaskCommand(), "tasks/create").SetArgDisplayNames("Command with the same name"),
        new TestCaseData(new CountMessage(), "notebook/count").SetArgDisplayNames("Request"),
        new TestCaseData(new CreatedMessage(), "notebook/created").SetArgDisplayNames("Event"),
    ];

    [TestCaseSource(nameof(keys))]
    public void A_key_rule_makes_the_key_of_each_kind_of_message(IMessage message, string key)
    {
        Assert.That(message.Key, Is.EqualTo(key));
    }

    [Test]
    public void An_override_of_the_key_is_stronger_than_the_rule()
    {
        Assert.That(new RemoveCommand().Key, Is.EqualTo("tasks/delete"));
    }

    [Test]
    public void A_rule_can_keep_the_default_key()
    {
        Assert.That(new StartedMessage().Key, Is.EqualTo("key-rules/started"));
    }

    [Test]
    public void A_rule_does_not_change_the_keys_of_another_assembly()
    {
        Assert.That(new BuyItemCommand(1).Key, Is.EqualTo("shop/buy-item"));
    }

    [Test]
    public async Task The_catalog_has_the_keys_of_the_rule()
    {
        await using TestBus bus = TestBus.Start(new KeyRulesModule());

        Assert.That(
            bus.Services.GetRequiredService<MessageCatalog>().All.Select(entry => entry.Key),
            Is.EquivalentTo(new[]
            {
                "key-rules/started", "notebook/create", "notebook/created", "notebook/count", "tasks/create", "tasks/delete",
            }));
    }

    [Test]
    public void The_json_of_a_message_has_the_key_of_the_rule()
    {
        JsonElement json = JsonSerializer.SerializeToElement(new CreateTaskCommand());

        Assert.That(json.GetProperty(nameof(IMessage.Key)).GetString(), Is.EqualTo("tasks/create"));
    }
}
