namespace KnownWork;

public static class Program
{
    public static async Task Main(string[] args)
    {
        if(args.Length > 0)
            Repeat(args[0]);
        else
            await RunOnceAsync();
    }

    private static async Task RunOnceAsync()
    {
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
