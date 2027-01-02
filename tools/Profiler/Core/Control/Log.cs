namespace ABox.Profiler.Control;

internal sealed class Log(string path)
{
    public void Write(string line)
    {
        File.AppendAllText(path, $"{line}\n");
    }
}
