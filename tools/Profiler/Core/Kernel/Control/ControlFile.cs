namespace ABox.Profiler.Kernel.Control;

internal sealed class ControlFile(string path, string output, Measurement measurement, Log log)
{
    private static readonly TimeSpan interval = TimeSpan.FromMilliseconds(50);

    private string last = "";
    private int part;

    public void Watch()
    {
        Thread thread = new(ReadForever) { IsBackground = true, Name = "ABox.Profiler" };
        thread.Start();
    }

    private void ReadForever()
    {
        while(true)
        {
            string command = Read();
            if(command.Length > 0 && command != last)
                Run(command);
            Thread.Sleep(interval);
        }
    }

    private string Read()
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : "";
        }
        catch(IOException)
        {
            return "";
        }
    }

    private void Run(string command)
    {
        last = command;
        string[] words = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if(words[0] == "on")
        {
            measurement.Resume(words[1..]);
        }
        else if(words[0] == "off")
        {
            part++;
            measurement.Pause($"{output}.{part}.txt");
        }
        else
        {
            log.Write($"unknown command: {command}");
        }
    }
}
