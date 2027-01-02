namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class CallCountTests
{
    [Test]
    public void Each_call_of_each_method_is_counted()
    {
        RecordedTree tree = Recording.Run("--methods", "all");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(tree.Calls("Numbers.Fibonacci"), Is.EqualTo(21891));
            Assert.That(tree.Calls("Numbers.Throw"), Is.EqualTo(10));
            Assert.That(tree.Calls("Numbers.set_Count"), Is.EqualTo(11));
            Assert.That(tree.Mismatches, Is.Zero);
        }
    }

    [Test]
    public void Two_runs_give_the_same_tree()
    {
        string[] first = Recording.Run("--methods", "all").Shape();
        string[] second = Recording.Run("--methods", "all").Shape();

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void A_method_after_a_caught_exception_keeps_its_caller()
    {
        RecordedTree tree = Recording.Run("--methods", "all");

        Assert.That(tree.Paths.Select(path => path.Path), Has.Some.EndsWith("RunOnceAsync~resume > KnownWork.Numbers.Allocate"));
    }

    [Test]
    public void Allocations_are_counted_for_the_method_that_makes_them()
    {
        RecordedTree tree = Recording.Run("--metrics", "allocations");

        Assert.That(tree.Sum("Numbers.Allocate", "objects"), Is.EqualTo(1000));
    }
}
