using ABox.Types;
using ABox.Types.Generics;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;

[assembly: AutoClose(typeof(int))]

namespace Types.Tests;

public sealed class AutoCloseTests
{
    [TestCase(typeof(Marked))]
    [TestCase(typeof(MarkedValue))]
    [TestCase(typeof(BelowMarkedClass))]
    [TestCase(typeof(BelowMarkedInterface))]
    [TestCase(typeof(int))]
    public void A_marked_type_closes_an_open_implementation(Type argument)
    {
        Assert.That(ClosedStores(), Does.Contain(typeof(Store<>).MakeGenericType(argument)));
    }

    [TestCase(typeof(NotMarked))]
    [TestCase(typeof(MarkedBase))]
    [TestCase(typeof(IMarked))]
    public void A_type_that_is_not_marked_or_not_concrete_closes_nothing(Type argument)
    {
        Assert.That(ClosedStores(), Does.Not.Contain(typeof(Store<>).MakeGenericType(argument)));
    }

    [Test]
    public void A_marked_type_that_does_not_meet_the_constraints_closes_nothing()
    {
        IEnumerable<Type> shelves = Types().Of(typeof(IShelf)).Select(found => found.Implementation);

        Assert.That(shelves, Is.EquivalentTo(new[] { typeof(Shelf<>), typeof(Shelf<BelowMarkedInterface>) }));
    }

    [Test]
    public void A_type_that_the_scope_names_and_a_mark_give_one_closed_type()
    {
        IEnumerable<Type> closed = Types(typeof(Marked)).Of(typeof(IStore<>)).Select(found => found.Implementation);

        Assert.That(closed.Count(type => type == typeof(Store<Marked>)), Is.EqualTo(1));
    }

    [Test]
    public void The_closed_service_of_a_marked_type_resolves()
    {
        using ServiceProvider provider = new ServiceCollection()
            .AddTypeScan(Scope())
            .AddTypesOf(typeof(IStore<>), ServiceLifetime.Singleton)
            .BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IStore<Marked>>(), Is.InstanceOf<Store<Marked>>());
    }

    private static IEnumerable<Type> ClosedStores()
    {
        return Types().Of(typeof(IStore<>)).Select(found => found.Implementation);
    }

    private static TypesOf Types(params Type[] closeArguments)
    {
        return new TypesOf(Scope(closeArguments));
    }

    private static TypeScope Scope(params Type[] closeArguments)
    {
        return new TypeScope([typeof(AutoCloseTests).Assembly], [], closeArguments);
    }

    public interface IStore<T>;

    public sealed class Store<T>: IStore<T>;

    public interface IShelf;

    public sealed class Shelf<T>: IShelf where T : IMarked;

    [AutoClose]
    public sealed class Marked;

    [AutoClose]
    public readonly struct MarkedValue;

    [AutoClose]
    public abstract class MarkedBase;

    public sealed class BelowMarkedClass: MarkedBase;

    [AutoClose]
    public interface IMarked;

    public sealed class BelowMarkedInterface: IMarked;

    public sealed class NotMarked;
}
