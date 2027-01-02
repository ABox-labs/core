namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class EntryPointTests
{
    [Test]
    public void Only_entry_points_are_measured_by_default()
    {
        RecordedReport report = Recording.Run("--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Calls("Times.Run"), Is.EqualTo(1));
            Assert.That(report.Calls("Times.Private"), Is.Zero);
            Assert.That(report.Calls("Times.Spin"), Is.Zero);
        }
    }

    [Test]
    public void The_time_of_a_private_method_goes_to_its_entry_point()
    {
        RecordedReport report = Recording.Run("--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.OwnTime("Times.Run"), Is.InRange(70, 140));
            Assert.That(report.TotalTime("Times.Run") - report.OwnTime("Times.Run"), Is.GreaterThanOrEqualTo(30));
        }
    }

    [Test]
    public void A_method_that_implements_an_interface_is_an_entry_point()
    {
        RecordedReport report = Recording.Run("--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Calls("HiddenPart.Work"), Is.EqualTo(1));
            Assert.That(report.Calls("HiddenPart.KnownWork.IPart.WorkExplicitly"), Is.EqualTo(1));
        }
    }

    [Test]
    public void A_small_property_is_not_an_entry_point()
    {
        RecordedReport report = Recording.Run("--reporters", "all-paths");

        Assert.That(report.Calls("Numbers.set_Count"), Is.Zero);
    }

    [Test]
    public void A_short_method_is_an_entry_point()
    {
        RecordedReport report = Recording.Run("--reporters", "all-paths");

        Assert.That(report.Calls("Times.Other"), Is.EqualTo(1));
    }

    [Test]
    public void A_name_adds_the_private_methods_with_that_text()
    {
        RecordedReport report = Recording.Run("--names", "Times.Private", "--reporters", "all-paths");

        using(Assert.EnterMultipleScope())
        {
            Assert.That(report.Calls("Times.Private"), Is.EqualTo(1));
            Assert.That(report.Calls("Times.Spin"), Is.Zero);
        }
    }
}
