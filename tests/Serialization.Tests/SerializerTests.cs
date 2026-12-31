using System.Globalization;
using System.Text.Json.Nodes;
using ABox.Composition.Installers;
using ABox.Messages;
using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Serialization;
using ABox.Serialization.Converters;
using ABox.Types;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;

namespace Serialization.Tests;

public sealed class SerializerTests
{
    private static readonly TypesOf types = new(new TypeScope([typeof(SerializerTests).Assembly], [typeof(SerializerTests).Namespace!], []));

    [Test]
    public void A_concrete_type_binds_text_values()
    {
        Result<Order> order = Serializer().FromJson<Order>("""{"count": "2", "loud": "true", "size": "large"}""");

        Assert.That(order.Value, Is.EqualTo(new Order(2, true, Size.Large)));
    }

    [TestCase("shop/buy")]
    [TestCase("buy")]
    public void A_key_finds_the_type_of_a_base(string key)
    {
        Result<ITicket> ticket = Serializer().FromJson<ITicket>(new Serialized(key, """{"count": 3}"""));

        Assert.That(ticket.Value, Is.EqualTo(new BuyTicket(3)));
    }

    [Test]
    public void An_unknown_key_is_not_found()
    {
        Result<ITicket> ticket = Serializer().FromJson<ITicket>(new Serialized("shop/sell", null));

        Assert.That(ticket.Error?.Code, Is.EqualTo("ticket.not_found"));
    }

    [Test]
    public void Two_types_with_one_key_are_ambiguous()
    {
        Result<ITicket> ticket = Serializer().FromJson<ITicket>(new Serialized("pay", null));

        Assert.That(ticket.Error?.Code, Is.EqualTo("ticket.ambiguous"));
    }

    [TestCase("tests/buy")]
    [TestCase("buy")]
    public void The_catalog_key_finds_a_message(string key)
    {
        Result<IMessage> message = Serializer().FromJson<IMessage>(new Serialized(key, """{"count": 3}"""));

        Assert.That(message.Value, Is.EqualTo(new BuyMessage(3)));
    }

    [Test]
    public void A_replaced_key_service_changes_the_keys_of_the_messages()
    {
        ISerializer serializer = Serializer(new ServiceCollection().AddSingleton<MessageKeys, TillKeys>());

        Assert.That(serializer.Find<IMessage>("till/pay").Value, Is.EqualTo(typeof(PayMessage)));
        Assert.That(serializer.Find<IMessage>("tests/pay").Error?.Code, Is.EqualTo("message.not_found"));
    }

    [TestCase("""{"loud": true}""")]
    [TestCase("""{"count": "many"}""")]
    public void A_missing_or_bad_value_is_not_valid(string json)
    {
        Result<Order> order = Serializer().FromJson<Order>(json);

        Assert.That(order.Error?.Code, Is.EqualTo("value.not_valid"));
    }

    [Test]
    public void A_flags_enum_takes_a_list_and_a_guid_takes_its_text()
    {
        Guid item = Guid.NewGuid();

        Result<Buy> buy = Serializer().FromJson<Buy>($$"""{"item": "{{item}}", "colors": "Red, Blue"}""");

        Assert.That(buy.Value, Is.EqualTo(new Buy(item, Colors.Red | Colors.Blue)));
    }

    [Test]
    public void A_null_for_a_value_type_is_not_valid()
    {
        Result<Order> order = Serializer().FromJson<Order>("""{"count": null}""");

        Assert.That(order.Error?.Code, Is.EqualTo("value.not_valid"));
    }

    [Test]
    public void A_handler_of_an_abstract_command_makes_each_derived_command_a_candidate()
    {
        Result<ICommand> circle = Serializer().FromJson<ICommand>(new Serialized("circle", """{"radius": 2}"""));

        Assert.That(circle.Value, Is.EqualTo(new CircleCommand(2)));
    }

    [Test]
    public void A_converter_of_the_type_scan_changes_a_step()
    {
        Result<Money> money = Serializer().FromJson<Money>("12.50 EUR");

        Assert.That(money.Value, Is.EqualTo(new Money(12.50m, "EUR")));
    }

    private static ISerializer Serializer(IServiceCollection? services = null)
    {
        return (services ?? new ServiceCollection()).AddTypeScan(types.Scope).Install<MessagesInstaller>().Install<SerializationInstaller>().BuildServiceProvider()
            .GetRequiredService<ISerializer>();
    }

    public enum Size
    {
        Small,
        Large,
    }

    public interface ITicket;

    public sealed record Order(int Count, bool Loud = false, Size Size = Size.Small);

    public sealed record BuyTicket(int Count): ITicket
    {
        public static string Group => "shop";
    }

    public sealed record PayTicket: ITicket
    {
        public static string Group => "shop";
    }

    public sealed record OtherPayTicket: ITicket
    {
        public static string Name => "pay";
    }

    public sealed record BuyMessage(int Count): Message;

    public sealed record PayMessage: Message;

    public sealed class TillKeys: MessageKeys
    {
        protected override string KeyOf(Type message)
        {
            return $"till/{NameOf(message)}";
        }
    }

    public sealed class AnyMessageHandler: Handler<IMessage>
    {
        public override Task<Result> HandleAsync(IEnvelope<IMessage> envelope)
        {
            return Task.FromResult(Result.Success);
        }
    }

    public sealed record Money(decimal Amount, string Currency);

    [Flags]
    public enum Colors
    {
        None = 0,
        Red = 1,
        Blue = 2,
    }

    public sealed record Buy(Guid Item, Colors Colors = Colors.None);

    public abstract record ShapeCommand: Command<ShapeResponse>;

    public sealed record CircleCommand(int Radius): ShapeCommand;

    public sealed record ShapeResponse;

    public sealed class ShapeHandler: IHandler<ShapeCommand, ShapeResponse>
    {
        public TriggerScope? Scope => null;

        public int Priority => 0;

        public Task<Result<ShapeResponse>> HandleAsync(IEnvelope<ShapeCommand> envelope)
        {
            return Task.FromResult<Result<ShapeResponse>>(new ShapeResponse());
        }
    }

    private sealed class MoneyConverter: Converter<Money>
    {
        protected override Result<JsonNode> GetValues(Type type, SerializerContext context)
        {
            string[] parts = ((string)context.Content!).Split(' ');
            return new JsonObject
            {
                ["amount"] = decimal.Parse(parts[0], CultureInfo.InvariantCulture),
                ["currency"] = parts[1],
            };
        }
    }
}
