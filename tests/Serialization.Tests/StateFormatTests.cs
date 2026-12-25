using System.Text.Json.Serialization;
using ABox.Messages;
using ABox.Messages.Envelopes.Results;
using ABox.Serialization;
using ABox.Serialization.Converters;
using ABox.Serialization.Converters.Json;
using ABox.Types;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;

namespace Serialization.Tests;

public sealed class StateFormatTests
{
    private static readonly TypesOf types = new(new TypeScope([typeof(StateFormatTests).Assembly], [typeof(StateFormatTests).Namespace!], []));

    private static readonly ISerializer serializer = new ServiceCollection()
        .AddTypeScan(types.Scope).AddBus().AddSerializer(types)
        .BuildServiceProvider().GetRequiredService<ISerializer>();

    [Test]
    public void A_public_constructor_gets_the_saved_values()
    {
        Note note = Again(new Note(7, null));

        Assert.That((note.Id, note.Text), Is.EqualTo((7, (string?)null)));
    }

    [Test]
    public void A_private_constructor_and_private_setters_keep_the_values()
    {
        Invoice invoice = Again(Invoice.Create(7, "Ana"));

        Assert.That((invoice.Id, invoice.Name), Is.EqualTo((7, "Ana")));
    }

    [Test]
    public void A_factory_method_with_a_public_empty_constructor_keeps_the_id()
    {
        Product product = Again(Product.Create(7, "Pen"));

        Assert.That((product.Id, product.Name), Is.EqualTo((7, "Pen")));
    }

    [Test]
    public void A_property_with_no_setter_keeps_its_value()
    {
        Basket basket = new();
        basket.Lines.Add(new Line("Pen", Size.Large));

        Assert.That(Again(basket).Lines, Is.EqualTo(new[] { new Line("Pen", Size.Large) }));
    }

    [Test]
    public void A_private_setter_of_a_base_class_keeps_its_value()
    {
        Assert.That(Again(new Child().At(3)).Position, Is.EqualTo(3));
    }

    [Test]
    public void A_struct_with_private_setters_keeps_its_values()
    {
        Assert.That(Again(new Holder(Point.At(3))).Point.X, Is.EqualTo(3));
    }

    [Test]
    public void A_computed_property_and_an_ignored_property_are_not_in_the_text()
    {
        string json = Write(new Total(2) { Cache = "x" });

        Assert.That(json.Replace("\r", ""), Is.EqualTo("{\n  \"count\": 2\n}\n"));
        Assert.That(Again(new Total(2)).Twice, Is.EqualTo(4));
    }

    [Test]
    public void A_missing_property_keeps_its_default_value()
    {
        Result<Product> product = serializer.From<Product, StateFormat>("""{ "id": 7 }""");

        Assert.That((product.Value.Id, product.Value.Name), Is.EqualTo((7, "None")));
    }

    [Test]
    public void A_damaged_text_is_not_valid()
    {
        Assert.That(serializer.From<Note, StateFormat>("""{ "id": 7, "te""").Error?.Code, Is.EqualTo("value.not_valid"));
    }

    [Test]
    public void A_field_with_no_property_stops_the_write()
    {
        Assert.That(() => Write(new Cart()), Throws.TypeOf<InvalidDataException>().With.Message.Contains("'items'"));
    }

    [Test]
    public void A_constructor_parameter_with_no_property_stops_the_write()
    {
        Assert.That(() => Write(new Renamed("Pen")), Throws.TypeOf<InvalidDataException>().With.Message.Contains("'text'"));
    }

    [Test]
    public void Two_public_constructors_with_parameters_stop_the_write()
    {
        Assert.That(() => Write(new Pair(1)), Throws.TypeOf<InvalidDataException>().With.Message.Contains("one public constructor"));
    }

    [Test]
    public void An_abstract_type_stops_the_write()
    {
        Assert.That(() => Write<Entity>(new Note(7, "a")), Throws.TypeOf<InvalidDataException>().With.Message.Contains("abstract"));
    }

    [Test]
    public void The_json_format_does_not_set_a_private_setter()
    {
        Assert.That(serializer.FromJson<Product>("""{ "id": 7 }""").Value.Id, Is.Zero);
    }

    private static string Write<T>(T value)
    {
        return (string)serializer.To<T, StateFormat>(value);
    }

    private static T Again<T>(T value)
    {
        return serializer.From<T, StateFormat>(Write(value)).Value;
    }

    public enum Size
    {
        Small,
        Large,
    }

    public abstract class Entity
    {
        public int Id { get; protected set; }
    }

    public sealed class Note: Entity
    {
        public Note(int id, string? text)
        {
            Id = id;
            Text = text;
        }

        public string? Text { get; }
    }

    public sealed class Invoice: Entity
    {
        private Invoice()
        {
        }

        public string Name { get; private set; } = "";

        public static Invoice Create(int id, string name)
        {
            return new Invoice { Id = id, Name = name };
        }
    }

    public sealed class Product: Entity
    {
        public string Name { get; set; } = "None";

        public static Product Create(int id, string name)
        {
            return new Product { Id = id, Name = name };
        }
    }

    public sealed record Line(string Name, Size Size);

    public sealed class Basket
    {
        public List<Line> Lines { get; } = [];
    }

    public class Parent
    {
        public int Position { get; private set; }

        protected void MoveTo(int position)
        {
            Position = position;
        }
    }

    public sealed class Child: Parent
    {
        public Child At(int position)
        {
            MoveTo(position);
            return this;
        }
    }

    public struct Point
    {
        public int X { get; private set; }

        public static Point At(int x)
        {
            return new Point { X = x };
        }
    }

    public sealed record Holder(Point Point);

    public sealed record Total(int Count)
    {
        public int Twice => Count * 2;

        [JsonIgnore]
        public string? Cache { get; set; }
    }

    public sealed class Cart: Entity
    {
        private readonly List<string> items = ["Pen"];

        public int Count => items.Count;
    }

    public sealed class Renamed(string text)
    {
        public string Name { get; } = text;
    }

    public sealed class Pair
    {
        public Pair(int first)
        {
            First = first;
        }

        public Pair(int first, int second)
        {
            First = first + second;
        }

        public int First { get; }
    }
}
