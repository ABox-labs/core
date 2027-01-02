namespace ABox.Profiler.Kernel.Control;

internal sealed class Log(string path)
{
    public void Write(string line)
    {
        File.AppendAllText(path, $"{line}\n");
    }
}
