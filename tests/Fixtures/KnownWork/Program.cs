namespace KnownWork;

public static class Program
{
    public static async Task Main(string[] args)
    {
        switch(args)
        {
            case ["callers", string wait]:
                await new Callers().RunAsync(wait);
                break;
            case ["chain", string wait]:
                await new Chain(wait).A();
                break;
            case ["waits"]:
                await Task.Delay(1);
                await new Times().WaitTwice();
                break;
            case ["outlier"]:
                new Times().RunWithOutlier();
                break;
            case [string stopFile]:
                Repeat(stopFile);
                break;
            default:
                await RunOnceAsync();
                break;
        }
    }

    private static async Task RunOnceAsync()
    {
        await Task.Delay(1);
        Numbers numbers = new();
        numbers.Fibonacci(20);
        for(int i = 0; i < 10; i++)
            numbers.CatchFault();
        numbers.Allocate(1000);
        numbers.Count = 1;

        Times times = new();
        times.Run();
        await times.RunAsync();
        IPart part = new HiddenPart();
        part.Work();
        part.WorkExplicitly();
    }

    private static void Repeat(string stopFile)
    {
        Numbers numbers = new();
        while(!File.Exists(stopFile))
        {
            numbers.CallPrivate();
            Thread.Sleep(1);
        }
    }
}
