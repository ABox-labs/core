namespace Profiler.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class RunningAppTests
{
    [Test]
    public void The_command_on_starts_to_measure_a_running_app()
    {
        using Recording recording = Recording.StartRepeating("--start", "off");
        recording.Command("on");

        RecordedReport report = recording.Stop();

        Assert.That(report.Calls("Numbers.CallPrivate"), Is.GreaterThan(10));
    }

    [Test]
    public void The_command_on_with_a_text_adds_private_methods()
    {
        using Recording recording = Recording.StartRepeating();
        recording.Command("on Numbers.Hidden");

        RecordedReport report = recording.Stop();

        Assert.That(report.Calls("Numbers.Hidden"), Is.GreaterThan(10));
    }

    [Test]
    public void The_command_on_with_no_text_removes_the_added_methods()
    {
        using Recording recording = Recording.StartRepeating("--names", "Numbers.Hidden");
        recording.Command("on");

        RecordedReport report = recording.Stop();

        Assert.That(report.Calls("Numbers.Hidden"), Is.LessThan(report.Calls("Numbers.CallPrivate") * 0.9));
    }
}
