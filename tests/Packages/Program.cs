using ABox.Messages;
using ABox.Messages.Bus;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using ABox.Serialization;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;
using Shop;

TypeScope scope = new([typeof(Buy).Assembly], ["Shop"], []);
ServiceCollection services = new();
services.AddTypeScan(scope);
services.AddSerializer(new TypesOf(scope));
services.AddPipeline(new PipelineBuilder(typeof(ICommand<>)));

await using ServiceProvider provider = services.BuildServiceProvider();
await using AsyncServiceScope request = provider.CreateAsyncScope();

Result<ICommand> command = request.ServiceProvider.GetRequiredService<ISerializer>()
    .FromJson<ICommand>(new Serialized("shop/buy", """{ "count": 3 }"""));
Result<Receipt> receipt = await request.ServiceProvider.GetRequiredService<IBus>().Send((Buy)command.Value);

Console.WriteLine(receipt.Value);
return receipt is { IsSuccess: true, Value.Total: 30 } ? 0 : 1;

namespace Shop
{
    public sealed record Receipt(int Total);

    public sealed record Buy(int Count): Command<Receipt>;

    public sealed class BuyHandler: Handler<Buy, Receipt>
    {
        public override Task<Result<Receipt>> HandleAsync(IEnvelope<Buy> envelope)
        {
            return Task.FromResult<Result<Receipt>>(new Receipt(envelope.Message.Count * 10));
        }
    }
}
