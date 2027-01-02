using System.Globalization;

namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class ExtensionTests
{
    [Test]
    public void The_default_report_has_the_default_reporters()
    {
        RecordedReport report = Recording.Run();

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Section("slowest-methods"), Is.Not.Empty);
            Assert.That(report.Section("slowest-paths"), Is.Not.Empty);
            Assert.That(report.Section("waits"), Has.Some.EndsWith("KnownWork.Times.RunAsync"));
        }
    }

    [Test]
    public void A_reporter_starts_the_metric_that_it_reads()
    {
        RecordedReport report = Recording.Run("--reporters", "allocations");

        string line = report.Section("allocations").Single(line => line.EndsWith("KnownWork.Numbers.Allocate", StringComparison.Ordinal));
        Assert.That(int.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture), Is.EqualTo(1000));
    }

    [Test]
    public void A_listener_refuses_the_calls_that_it_does_not_accept()
    {
        RecordedReport report = Recording.Run("--listeners", "entry-points;slow-calls", "--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Calls("Times.Run"), Is.EqualTo(1));
            Assert.That(report.Calls("Numbers.CatchFault"), Is.LessThan(10));
        }
    }

    [Test]
    public void Outliers_are_the_calls_that_are_much_slower_than_their_path()
    {
        RecordedReport report = Recording.RunWith(["outlier"], "--reporters", "outliers");

        string line = report.Section("outliers").Single(line => line.EndsWith("KnownWork.Times.Sometimes", StringComparison.Ordinal));
        Assert.That(line.Trim(), Does.StartWith("1 "));
    }

    [Test]
    public void Each_call_has_its_own_line_in_the_file_of_calls()
    {
        RecordedReport report = Recording.RunFor("*.calls.tsv", [], "--listeners", "named-methods", "--names", "Numbers.Throw", "--reporters", "each-call");

        Assert.That(report.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries), Has.Length.EqualTo(10).And.All.Contains("KnownWork.Numbers.Throw"));
    }

    [Test]
    public void A_name_that_does_not_exist_gives_the_names_to_use()
    {
        RecordedReport report = Recording.RunFor("*.log", [], "--reporters", "nothing");

        Assert.That(report.Text, Does.Contain("'nothing' does not exist").And.Contain("slowest-paths"));
    }
}
