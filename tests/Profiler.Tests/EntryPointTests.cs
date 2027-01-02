namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class EntryPointTests
{
    [Test]
    public void Only_entry_points_are_measured_by_default()
    {
        RecordedTree tree = Recording.Run();

        using(Assert.EnterMultipleScope())
        {
            Assert.That(tree.Calls("Times.Run"), Is.EqualTo(1));
            Assert.That(tree.Calls("Times.Private"), Is.Zero);
            Assert.That(tree.Calls("Times.Spin"), Is.Zero);
        }
    }

    [Test]
    public void The_time_of_a_private_method_goes_to_its_entry_point()
    {
        RecordedTree tree = Recording.Run();

        using(Assert.EnterMultipleScope())
        {
            Assert.That(tree.Sum("Times.Run", "own_ms"), Is.InRange(70, 140));
            Assert.That(tree.Sum("Times.Run", "total_ms") - tree.Sum("Times.Run", "own_ms"), Is.GreaterThanOrEqualTo(30));
        }
    }

    [Test]
    public void A_method_that_implements_an_interface_is_an_entry_point()
    {
        RecordedTree tree = Recording.Run();

        using(Assert.EnterMultipleScope())
        {
            Assert.That(tree.Calls("HiddenPart.Work"), Is.EqualTo(1));
            Assert.That(tree.Calls("HiddenPart.KnownWork.IPart.WorkExplicitly"), Is.EqualTo(1));
        }
    }

    [Test]
    public void A_small_property_is_not_an_entry_point()
    {
        RecordedTree tree = Recording.Run();

        Assert.That(tree.Calls("Numbers.set_Count"), Is.Zero);
    }

    [Test]
    public void A_short_method_is_an_entry_point()
    {
        RecordedTree tree = Recording.Run();

        Assert.That(tree.Calls("Times.Other"), Is.EqualTo(1));
    }

    [Test]
    public void The_code_after_an_await_has_the_name_of_its_method()
    {
        RecordedTree tree = Recording.Run();

        using(Assert.EnterMultipleScope())
        {
            Assert.That(tree.Calls("Times.RunAsync"), Is.EqualTo(1));
            Assert.That(tree.Calls("Times.RunAsync~resume"), Is.EqualTo(2));
            Assert.That(tree.Sum("Times.RunAsync~resume", "own_ms"), Is.InRange(60, 120));
        }
    }

    [Test]
    public void Detail_adds_the_private_methods_with_that_text()
    {
        RecordedTree tree = Recording.Run("--detail", "Times.Private");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(tree.Calls("Times.Private"), Is.EqualTo(1));
            Assert.That(tree.Calls("Times.Spin"), Is.Zero);
        }
    }
}
