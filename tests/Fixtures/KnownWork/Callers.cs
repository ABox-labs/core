using System.Threading.Channels;

namespace KnownWork;

public sealed class Callers
{
    private const int CallsOfEachCaller = 2000;

    private readonly TaskCompletionSource shared = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Channel<int> channel = Channel.CreateUnbounded<int>();

    public async Task RunAsync(string wait)
    {
        List<Task> calls = new();
        for(int i = 0; i < CallsOfEachCaller; i++)
        {
            calls.Add(Task.Run(() => Left(wait)));
            calls.Add(Task.Run(() => Right(wait)));
        }

        await Task.Delay(100);
        GC.Collect();
        shared.SetResult();
        for(int i = 0; i < calls.Count; i++)
            channel.Writer.TryWrite(i);
        GC.Collect();
        await Task.WhenAll(calls);
    }

    public async Task Left(string wait)
    {
        await Work(wait, isLeft: true);
    }

    public async Task Right(string wait)
    {
        await Work(wait, isLeft: false);
    }

    public void MarkLeft() { }

    public void MarkRight() { }

    private async Task Work(string wait, bool isLeft)
    {
        await WaitFor(wait);
        if(isLeft)
            MarkLeft();
        else
            MarkRight();
    }

    private async ValueTask WaitFor(string wait)
    {
        if(wait == "own")
            await Task.Delay(Random.Shared.Next(1, 40));
        else if(wait == "shared")
            await shared.Task;
        else if(wait == "channel")
            await channel.Reader.ReadAsync();
        else
            await Task.Yield();
    }
}
