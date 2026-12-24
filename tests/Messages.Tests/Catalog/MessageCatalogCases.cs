using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;

namespace Messages.Tests.Catalog.Shop
{
    public sealed class ShopModule: Module;

    public sealed record BuyItemCommand(int Count): Command<int>;

    public sealed record ListStockCommand: Command<int>
    {
        public override string Key => "stock/list";

        public override Effect Effect => Effect.Read;
    }

    public sealed record StockChangedMessage: Message;

    public sealed class BuyItemHandler: Handler<BuyItemCommand, int>
    {
        public override Task<Result<int>> HandleAsync(IEnvelope<BuyItemCommand> envelope)
        {
            return Task.FromResult<Result<int>>(envelope.Message.Count);
        }
    }

    public sealed class StockChangedReaction: Handler<StockChangedMessage>
    {
        public override Task<Result> HandleAsync(IEnvelope<StockChangedMessage> envelope)
        {
            return Task.FromResult(Result.Success);
        }
    }
}

namespace Messages.Tests.Catalog.SameKey
{
    public sealed class SameKeyModule: Module;

    public sealed record RingCommand: Command<int>;

    public sealed record RingMessage: Message;
}

namespace Messages.Tests.Catalog.StoredKey
{
    public sealed class StoredKeyModule: Module;

    public sealed record Named(string Text): Message
    {
        public override string Key => Text.ToLowerInvariant();
    }
}

namespace Messages.Tests.Catalog.StoredEffect
{
    public sealed class StoredEffectModule: Module;

    public sealed record Erased: Message
    {
        public override Effect Effect { get; } = Effect.Delete;
    }
}
