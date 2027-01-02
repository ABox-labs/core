using System.Runtime.CompilerServices;

namespace ABox.Profiler.Features.SpecialCalls;

[InlineArray(Kept)]
internal struct SlowestCalls
{
    private const int Kept = 5;

    private SpecialCall first;

    public void Keep(in SpecialCall call)
    {
        Span<SpecialCall> calls = this;
        int shortest = 0;
        for(int i = 1; i < calls.Length; i++)
        {
            if(calls[i].Own < calls[shortest].Own)
                shortest = i;
        }

        if(call.Own > calls[shortest].Own)
            calls[shortest] = call;
    }
}
