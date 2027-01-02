namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class CallCountTests
{
    [Test]
    public void Each_call_of_each_method_is_counted()
    {
        RecordedReport report = Recording.Run("--listeners", "all-methods", "--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Calls("Numbers.Fibonacci"), Is.EqualTo(21891));
            Assert.That(report.Calls("Numbers.Throw"), Is.EqualTo(10));
            Assert.That(report.Calls("Numbers.set_Count"), Is.EqualTo(11));
            Assert.That(report.HasNoMismatches, Is.True);
        }
    }

    [Test]
    public void Two_runs_give_the_same_tree()
    {
        string[] first = Recording.Run("--listeners", "all-methods", "--reporters", "all-paths").Shape();
        string[] second = Recording.Run("--listeners", "all-methods", "--reporters", "all-paths").Shape();

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void A_method_after_a_caught_exception_keeps_its_caller()
    {
        RecordedReport report = Recording.Run("--listeners", "all-methods", "--reporters", "all-paths");

        Assert.That(report.Paths.Select(path => path.Path), Has.Some.EndsWith("RunOnceAsync > KnownWork.Numbers.Allocate"));
    }
}
