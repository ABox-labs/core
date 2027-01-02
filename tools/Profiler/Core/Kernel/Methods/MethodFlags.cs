namespace ABox.Profiler.Kernel.Methods;

internal static class MethodFlags
{
    public const uint AccessMask = 0x7;
    public const uint Public = 0x6;
    public const uint Virtual = 0x40;
    public const uint SpecialName = 0x800;
    public const uint TypeVisibilityMask = 0x7;
    public const uint PublicType = 0x1;
    public const uint PublicNestedType = 0x2;
}
