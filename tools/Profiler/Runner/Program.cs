using ABox.Profiler.Runner;

RunOptions? options = RunOptions.Parse(args);
if(options is null)
{
    Console.Error.WriteLine("Usage: [--assemblies <prefixes>] [--listeners <names>] [--names <texts>] [--reporters <names>] [--start on|off] [--output <folder>] -- <command>");
    return 2;
}

ProfiledProcess process = new(options);
Console.Error.WriteLine($"Control file: {process.ControlFile}");
int exitCode = await process.RunAsync();
string[] files = Directory.GetFiles(options.Output, "*.txt").Where(file => file != process.ControlFile).ToArray();
if(files.Length == 0)
{
    files = Directory.GetFiles(options.Output, "*.log");
    Console.Error.WriteLine("The profiler wrote no report. Check that the command is a .NET app, and that --assemblies has its assemblies.");
}

foreach(string file in files.Order())
    Console.WriteLine(File.ReadAllText(file));
return exitCode;
