namespace Serialization.Tests;

using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using ABox.TypeScan;
using ABox.Messages.Contracts;
using ABox.Messages.Handlers;
using ABox.Serialization;

public sealed class SerializerTests {
    static readonly TypesOf types = new(new TypeScope([typeof(SerializerTests).Assembly], [typeof(SerializerTests).Namespace!], []));

    [Test]
    public void A_concrete_type_binds_text_values() {
        var order = Serializer().FromJson<Order>("""{"count": "2", "loud": "true", "size": "large"}""");

        Assert.That(order.Value, Is.EqualTo(new Order(2, true, Size.Large)));
    }

    [TestCase("shop/buy")]
    [TestCase("buy")]
    public void A_key_finds_the_type_of_a_base(string key) {
        var message = Serializer().FromJson<IMessage>(new Serialized(key, """{"count": 3}"""));

        Assert.That(message.Value, Is.EqualTo(new BuyMessage(3)));
    }

    [Test]
    public void An_unknown_key_is_not_found() {
        var message = Serializer().FromJson<IMessage>(new Serialized("shop/sell", null));

        Assert.That(message.Error?.Code, Is.EqualTo("message.not_found"));
    }

    [Test]
    public void Two_types_with_one_key_are_ambiguous() {
        var message = Serializer().FromJson<IMessage>(new Serialized("pay", null));

        Assert.That(message.Error?.Code, Is.EqualTo("message.ambiguous"));
    }

    [TestCase("""{"loud": true}""")]
    [TestCase("""{"count": "many"}""")]
    public void A_missing_or_bad_value_is_not_valid(string json) {
        var order = Serializer().FromJson<Order>(json);

        Assert.That(order.Error?.Code, Is.EqualTo("value.not_valid"));
    }

    [Test]
    public void A_flags_enum_takes_a_list_and_a_guid_takes_its_text() {
        var item = Guid.NewGuid();

        var buy = Serializer().FromJson<Buy>($$"""{"item": "{{item}}", "colors": "Red, Blue"}""");

        Assert.That(buy.Value, Is.EqualTo(new Buy(item, Colors.Red | Colors.Blue)));
    }

    [Test]
    public void A_null_for_a_value_type_is_not_valid() {
        var order = Serializer().FromJson<Order>("""{"count": null}""");

        Assert.That(order.Error?.Code, Is.EqualTo("value.not_valid"));
    }

    [Test]
    public void A_handler_of_an_abstract_command_makes_each_derived_command_a_candidate() {
        var circle = Serializer().FromJson<ICommand>(new Serialized("circle", """{"radius": 2}"""));

        Assert.That(circle.Value, Is.EqualTo(new CircleCommand(2)));
    }

    [Test]
    public void A_converter_of_the_type_scan_changes_a_step() {
        var money = Serializer().FromJson<Money>("12.50 EUR");

        Assert.That(money.Value, Is.EqualTo(new Money(12.50m, "EUR")));
    }

    static ISerializer Serializer() =>
        new ServiceCollection().AddTypeScan(types.Scope).AddBus().AddSerializer(types).BuildServiceProvider()
            .GetRequiredService<ISerializer>();

    public enum Size {
        Small,
        Large,
    }

    public interface IMessage;

    public sealed record Order(int Count, bool Loud = false, Size Size = Size.Small);

    public sealed record BuyMessage(int Count) : IMessage {
        public static string Group => "shop";
    }

    public sealed record PayMessage : IMessage {
        public static string Group => "shop";
    }

    public sealed record OtherPayMessage : IMessage {
        public static string Name => "pay";
    }

    public sealed record Money(decimal Amount, string Currency);

    [Flags]
    public enum Colors {
        None = 0,
        Red = 1,
        Blue = 2,
    }

    public sealed record Buy(Guid Item, Colors Colors = Colors.None);

    public abstract record ShapeCommand : ICommand<ShapeResponse>;

    public sealed record CircleCommand(int Radius) : ShapeCommand;

    public sealed record ShapeResponse : IResponse;

    public sealed class ShapeHandler : IHandler<ShapeCommand, ShapeResponse> {
        public TriggerScope? Scope => null;

        public int Priority => 0;

        public Task<Result<ShapeResponse>> HandleAsync(IEnvelope<ShapeCommand> envelope) =>
            Task.FromResult<Result<ShapeResponse>>(new ShapeResponse());
    }

    sealed class MoneyConverter : Converter<Money> {
        protected override Result<JsonNode> GetValues(Type type, SerializerContext context) {
            var parts = ((string)context.Content!).Split(' ');
            return new JsonObject {
                ["amount"] = decimal.Parse(parts[0], CultureInfo.InvariantCulture),
                ["currency"] = parts[1],
            };
        }
    }
}
