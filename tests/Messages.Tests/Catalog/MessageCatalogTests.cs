using ABox.Messages.Catalog;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using Messages.Tests.Catalog.SameKey;
using Messages.Tests.Catalog.Shop;
using Messages.Tests.Catalog.StoredEffect;
using Messages.Tests.Catalog.StoredKey;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Catalog;

public sealed class MessageCatalogTests
{
    [Test]
    public async Task The_catalog_lists_each_message_with_its_key_effect_response_and_handler()
    {
        await using TestBus bus = TestBus.Start(new ShopModule());

        Assert.That(CatalogOf(bus).All, Is.EquivalentTo(new[]
        {
            new MessageEntry("shop/buy-item", Effect.Write, typeof(BuyItemCommand), typeof(int), true),
            new MessageEntry("stock/list", Effect.Read, typeof(ListStockCommand), typeof(int), false),
            new MessageEntry("shop/stock-changed", Effect.Write, typeof(StockChangedMessage), null, true),
        }));
    }

    [Test]
    public async Task The_catalog_gives_the_messages_of_one_kind()
    {
        await using TestBus bus = TestBus.Start(new ShopModule());

        Assert.That(
            CatalogOf(bus).Of<ICommand>().Select(entry => entry.Message),
            Is.EquivalentTo(new[] { typeof(BuyItemCommand), typeof(ListStockCommand) }));
    }

    [Test]
    public async Task The_catalog_finds_a_message_by_its_key_in_any_letter_case()
    {
        await using TestBus bus = TestBus.Start(new ShopModule());

        Result<MessageEntry> found = CatalogOf(bus).Find("Stock/List");

        Assert.That(found.Value.Message, Is.EqualTo(typeof(ListStockCommand)));
    }

    [Test]
    public async Task An_unknown_key_gives_an_error_with_the_known_keys()
    {
        await using TestBus bus = TestBus.Start(new ShopModule());

        Result<MessageEntry> found = CatalogOf(bus).Find("shop/sell");

        Assert.That(found.Error, Is.EqualTo(new Error(
            "message.not_found",
            "No message has the key 'shop/sell'. The keys are: shop/buy-item, shop/stock-changed, stock/list.")));
    }

    [Test]
    public async Task Two_messages_with_one_key_throw()
    {
        await using TestBus bus = TestBus.Start(new SameKeyModule());

        InvalidOperationException? error = Assert.Throws<InvalidOperationException>(() => CatalogOf(bus));

        Assert.That(error!.Message, Does.StartWith("Two messages have the key 'same-key/ring'"));
    }

    [Test]
    public async Task A_key_that_depends_on_the_data_throws()
    {
        await using TestBus bus = TestBus.Start(new StoredKeyModule());

        InvalidOperationException? error = Assert.Throws<InvalidOperationException>(() => CatalogOf(bus));

        Assert.That(error!.Message, Does.StartWith($"The Key of {typeof(Named).FullName} depends on the data of the message"));
    }

    [Test]
    public async Task An_effect_that_the_message_stores_throws()
    {
        await using TestBus bus = TestBus.Start(new StoredEffectModule());

        InvalidOperationException? error = Assert.Throws<InvalidOperationException>(() => CatalogOf(bus));

        Assert.That(error!.Message, Does.StartWith($"The Effect of {typeof(Erased).FullName} depends on the data of the message"));
    }

    private static MessageCatalog CatalogOf(TestBus bus)
    {
        return bus.Services.GetRequiredService<MessageCatalog>();
    }
}
