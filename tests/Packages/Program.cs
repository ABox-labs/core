using ABox.Messages.Contracts;
using ABox.Messages.Handlers;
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
Result<Receipt> receipt = await request.ServiceProvider.GetRequiredService<IBus>().Publish((Buy)command.Value);

Console.WriteLine(receipt.Value);
return receipt is { IsSuccess: true, Value.Total: 30 } ? 0 : 1;

namespace Shop
{
    public sealed record Receipt(int Total): IResponse;

    public sealed record Buy(int Count): ICommand<Receipt>;

    public sealed class BuyHandler: Handler<Buy, Receipt>
    {
        public override Task<Result<Receipt>> HandleAsync(IEnvelope<Buy> envelope)
        {
            return Task.FromResult<Result<Receipt>>(new Receipt(envelope.Message.Count * 10));
        }
    }
}
