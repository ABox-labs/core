namespace ABox.Profiler.Kernel.Calls;

internal sealed unsafe class CallPath(int index, string method, CallPath? caller, byte* values)
{
    public int Index { get; } = index;

    public string Method { get; } = method;

    public CallPath? Caller { get; } = caller;

    public int Depth { get; } = caller is null ? 0 : caller.Depth + 1;

    public int Callees { get; set; }

    public byte* Values { get; } = values;

    public override string ToString()
    {
        return Caller is null ? Method : $"{Caller} > {Method}";
    }
}
