using System.Globalization;

namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class AsyncCallTests
{
    private const int CallsOfEachCaller = 2000;

    [TestCase("own")]
    [TestCase("shared")]
    [TestCase("yield")]
    [TestCase("channel")]
    public void Calls_at_the_same_time_keep_their_callers_after_a_wait(string wait)
    {
        RecordedReport report = Recording.RunWith(["callers", wait], "--listeners", "all-methods", "--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(Callers(report, "MarkLeft"), Is.EqualTo(new[] { "KnownWork.Callers.Left > KnownWork.Callers.Work 2000" }));
            Assert.That(Callers(report, "MarkRight"), Is.EqualTo(new[] { "KnownWork.Callers.Right > KnownWork.Callers.Work 2000" }));
            Assert.That(report.Calls("Callers.Work"), Is.EqualTo(2 * CallsOfEachCaller));
            Assert.That(report.HasNoMismatches, Is.True);
        }
    }

    [Test]
    public void Entry_points_keep_their_callers_after_the_wait_of_a_private_method()
    {
        RecordedReport report = Recording.RunWith(["callers", "yield"], "--reporters", "all-paths");

        Assert.That(Callers(report, "MarkLeft"), Is.EqualTo(new[] { "KnownWork.Callers.Left 2000" }));
    }

    [TestCase("none")]
    [TestCase("before")]
    [TestCase("after")]
    public void A_chain_has_one_path_for_each_position_of_the_wait(string wait)
    {
        RecordedReport report = Recording.RunWith(["chain", wait], "--listeners", "all-methods", "--reporters", "all-paths");

        Assert.That(report.Paths.Where(path => path.Path.Contains("Chain.") && !path.Path.EndsWith("ctor", StringComparison.Ordinal)).Select(path => $"{Short(path.Path)} {path.Calls}"), Is.EquivalentTo(new[]
        {
            "A 1",
            "A > B 1",
            "A > B > C 1",
            "A > B > C > D 1",
            "A > B > C > D > E 1",
            "A > B > C > F 1",
        }));
    }

    [Test]
    public void The_time_after_a_wait_goes_to_the_method_that_waited()
    {
        RecordedReport report = Recording.Run("--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Calls("Times.RunAsync"), Is.EqualTo(1));
            Assert.That(report.OwnTime("Times.RunAsync"), Is.InRange(60, 120));
        }
    }

    [Test]
    public void The_time_of_each_wait_is_counted_one_time()
    {
        RecordedReport report = Recording.RunWith(["waits"], "--reporters", "waits");

        string[] cells = report.Section("waits").Single(line => line.EndsWith("KnownWork.Times.WaitTwice", StringComparison.Ordinal)).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        using(Assert.EnterMultipleScope())
        {
            Assert.That(cells[1], Is.EqualTo("2"));
            Assert.That(double.Parse(cells[0], CultureInfo.InvariantCulture), Is.InRange(190, 290));
        }
    }

    private static string[] Callers(RecordedReport report, string method)
    {
        return report.Paths
            .Where(path => path.Path.EndsWith($".{method}", StringComparison.Ordinal))
            .Select(path => $"{path.Path[path.Path.IndexOf("KnownWork.Callers.", StringComparison.Ordinal)..path.Path.LastIndexOf(" > ", StringComparison.Ordinal)]} {path.Calls}")
            .ToArray();
    }

    private static string Short(string path)
    {
        return string.Join(" > ", path.Split(" > ").Where(method => method.Contains("Chain.")).Select(method => method[^1]));
    }
}
