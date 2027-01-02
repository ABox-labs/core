using ABox.Profiler.Runner;
using ABox.Profiler.Runner.Reports;

RunOptions? options = RunOptions.Parse(args);
if(options is null)
{
    Console.Error.WriteLine("Usage: [--assemblies <prefixes>] [--methods entry|all|none] [--detail <texts>] [--metrics <names>] [--start on|off] [--output <folder>] -- <command>");
    return 2;
}

ProfiledProcess process = new(options);
Console.Error.WriteLine($"Control file: {process.ControlFile}");
int exitCode = await process.RunAsync();
string[] files = Directory.GetFiles(options.Output, "*.tsv");
if(files.Length == 0)
    Console.Error.WriteLine("The profiler wrote no file. Check that the command is a .NET app, and that --assemblies has its assemblies.");
foreach(string file in files.Order())
    new Report(CallTree.Read(file)).Write(Console.Out);
return exitCode;
