using ABox.Messages;
using ABox.Serialization;
using ABox.Serialization.Converters;
using ABox.Types;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;

namespace Serialization.Tests;

public sealed class RoundTripTests
{
    private static readonly TypesOf types = new(new TypeScope([typeof(RoundTripTests).Assembly], [typeof(RoundTripTests).Namespace!], []));

    private static readonly ISerializer serializer = new ServiceCollection()
        .AddTypeScan(types.Scope).AddBus().AddSerializer(types)
        .BuildServiceProvider().GetRequiredService<ISerializer>();

    [Test]
    public void A_public_constructor_gets_the_values()
    {
        Note note = Again(new Note(7, "Milk"));

        Assert.That((note.Id, note.Text), Is.EqualTo((7, "Milk")));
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
        basket.Lines.Add("Pen");

        Assert.That(Again(basket).Lines, Is.EqualTo(new[] { "Pen" }));
    }

    [Test]
    public void A_private_setter_of_a_base_class_keeps_its_value()
    {
        Assert.That(Again(new Child().At(3)).Position, Is.EqualTo(3));
    }

    [Test]
    public void A_computed_property_does_not_stop_the_read()
    {
        Assert.That(Again(new Total(2)).Twice, Is.EqualTo(4));
    }

    private static T Again<T>(T value)
    {
        return serializer.FromJson<T>(serializer.ToJson(value)).Value;
    }

    public abstract class Entity
    {
        public int Id { get; protected set; }
    }

    public sealed class Note: Entity
    {
        public Note(int id, string text)
        {
            Id = id;
            Text = text;
        }

        public string Text { get; }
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
        public string Name { get; set; } = "";

        public static Product Create(int id, string name)
        {
            return new Product { Id = id, Name = name };
        }
    }

    public sealed class Basket
    {
        public List<string> Lines { get; } = [];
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

    public sealed record Total(int Count)
    {
        public int Twice => Count * 2;
    }
}
