using ABox.Messages.Contracts;
using ABox.Messages.Handlers;
using ABox.Serialization;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;
using Shop;

var scope = new TypeScope([typeof(Buy).Assembly], ["Shop"], []);
var services = new ServiceCollection();
services.AddTypeScan(scope);
services.AddSerializer(new TypesOf(scope));
services.AddPipeline(new PipelineBuilder(typeof(ICommand<>)));

await using var provider = services.BuildServiceProvider();
await using var request = provider.CreateAsyncScope();

var command = request.ServiceProvider.GetRequiredService<ISerializer>()
    .FromJson<ICommand>(new Serialized("shop/buy", """{ "count": 3 }"""));
var receipt = await request.ServiceProvider.GetRequiredService<IBus>().Publish((Buy)command.Value);

Console.WriteLine(receipt.Value);
return receipt is { IsSuccess: true, Value.Total: 30 } ? 0 : 1;

namespace Shop {
    public sealed record Receipt(int Total) : IResponse;

    public sealed record Buy(int Count) : ICommand<Receipt>;

    public sealed class BuyHandler : IHandler<Buy, Receipt> {
        public TriggerScope? Scope => null;

        public int Priority => 0;

        public Task<Result<Receipt>> HandleAsync(IEnvelope<Buy> envelope) =>
            Task.FromResult<Result<Receipt>>(new Receipt(envelope.Message.Count * 10));
    }
}
