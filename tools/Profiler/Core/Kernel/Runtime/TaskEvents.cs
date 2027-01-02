using System.Runtime.InteropServices;
using ABox.Profiler.Kernel.Calls;
using Silhouette;

namespace ABox.Profiler.Kernel.Runtime;

internal sealed unsafe class TaskEvents(AsyncCalls calls)
{
    private const string Provider = "System.Threading.Tasks.TplEventSource";
    private const ulong AsyncCausalityOperation = 0x8;
    private const ulong AsyncCausalitySynchronousWork = 0x20;
    private const uint Informational = 4;
    private const int OperationBegin = 14;
    private const int OperationEnd = 15;
    private const int WorkBegin = 17;
    private const int WorkEnd = 18;
    private const int Execution = 2;
    private const string AsyncMethod = "Async: ";

    public static void Listen(ICorProfilerInfo12 info)
    {
        fixed(char* name = Provider)
        {
            COR_PRF_EVENTPIPE_PROVIDER_CONFIG provider = new()
            {
                ProviderName = name,
                Keywords = AsyncCausalityOperation | AsyncCausalitySynchronousWork,
                LoggingLevel = Informational,
            };
            info.EventPipeStartSession([provider], false).ThrowIfFailed();
        }
    }

    public void Receive(int id, ReadOnlySpan<byte> data)
    {
        int number = BitConverter.ToInt32(data);
        if(id == OperationBegin && IsAsyncMethod(data[sizeof(int)..]))
            calls.StartFirstWait(number);
        else if(id == OperationEnd)
            calls.Complete(number);
        else if(id == WorkBegin && BitConverter.ToInt32(data[sizeof(int)..]) == Execution)
            calls.Continue(number);
        else if(id == WorkEnd && number == Execution)
            calls.EndPart();
    }

    private static bool IsAsyncMethod(ReadOnlySpan<byte> name)
    {
        return MemoryMarshal.Cast<byte, char>(name).StartsWith(AsyncMethod);
    }
}
