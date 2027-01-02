using System.Text;
using ABox.Profiler.Kernel.Events;
using Silhouette;

namespace ABox.Profiler.Kernel.Methods;

internal sealed class MethodReader(ICorProfilerInfo3 info)
{
    private const int SmallCodeSize = 16;
    private const string CompilerServices = "System.Runtime.CompilerServices.";

    private const string AsyncMethod = "AsyncStateMachineAttribute";

    private static readonly string[] iterators =
    [
        "IteratorStateMachineAttribute",
        "AsyncIteratorStateMachineAttribute",
    ];

    public MethodFacts Read(ModuleId module, MdMethodDef token)
    {
        using ComPtr<IMetaDataImport> pointer = info.GetModuleMetaDataImport(module, CorOpenFlags.ofRead).ThrowIfFailed().Wrap();
        IMetaDataImport import = pointer.Value;
        MethodPropsWithName method = import.GetMethodProps(token).ThrowIfFailed();
        return OfStateMachine(import, method) ?? new MethodFacts(Describe(import, method) with { IsSmallMember = IsMember(method) && IsSmall(module, token) });
    }

    private static MethodCompiled Describe(IMetaDataImport import, MethodPropsWithName method)
    {
        string name = method.Name;
        string separator = ".";
        bool isVisible = true;
        bool isGenerated = false;
        MdTypeDef? next = method.Class;
        while(next is { } type)
        {
            TypeDefPropsWithName props = import.GetTypeDefProps(type).ThrowIfFailed();
            name = props.TypeName + separator + name;
            separator = "+";
            isGenerated |= props.TypeName.StartsWith('<');
            isVisible &= IsPublic(props.TypeDefFlags);
            next = Outer(import, type);
        }

        return new MethodCompiled(name, !isGenerated && IsEntryPoint(method, isVisible), false);
    }

    private static bool IsEntryPoint(MethodPropsWithName method, bool isVisible)
    {
        bool isPublic = (method.Attributes & MethodFlags.AccessMask) == MethodFlags.Public;
        bool isVirtual = (method.Attributes & MethodFlags.Virtual) != 0;
        bool isExplicitImplementation = isVirtual && !isPublic && method.Name.LastIndexOf('.') > 0;
        return (isPublic && (isVisible || isVirtual)) || isExplicitImplementation;
    }

    private static bool IsPublic(CorTypeAttr flags)
    {
        uint visibility = (uint)flags & MethodFlags.TypeVisibilityMask;
        return visibility is MethodFlags.PublicType or MethodFlags.PublicNestedType;
    }

    private static MdTypeDef? Outer(IMetaDataImport import, MdTypeDef type)
    {
        HResult<MdTypeDef> outer = import.GetNestedClassProps(type);
        return outer.Error.IsOK && outer.Result.Value != 0 ? outer.Result : null;
    }

    private static bool IsMember(MethodPropsWithName method)
    {
        string name = method.Name[(method.Name.LastIndexOf('.') + 1)..];
        return name is "ctor" or "cctor"
            || ((method.Attributes & MethodFlags.SpecialName) != 0 && (name.StartsWith("get_") || name.StartsWith("set_")));
    }

    private unsafe bool IsSmall(ModuleId module, MdMethodDef token)
    {
        HResult<ILFunctionBody> body = info.GetILFunctionBody(module, token);
        if(!body.Error.IsOK)
            return false;
        byte* header = (byte*)body.Result.MethodHeader;
        bool hasTinyHeader = (header[0] & 3) == 2;
        int size = hasTinyHeader ? header[0] >> 2 : *(int*)(header + 4);
        return size < SmallCodeSize;
    }

    private static MethodFacts? OfStateMachine(IMetaDataImport import, MethodPropsWithName method)
    {
        if(method.Name != "MoveNext")
            return null;
        string machine = import.GetTypeDefProps(method.Class).ThrowIfFailed().TypeName;
        int end = machine.LastIndexOf(">d", StringComparison.Ordinal);
        if(!machine.StartsWith('<') || end < 0 || Outer(import, method.Class) is not { } outer)
            return null;
        byte[] name = Encoding.UTF8.GetBytes(machine);
        foreach(MdMethodDef candidate in Named(import, outer, machine[1..end]))
        {
            MethodCompiled original = Describe(import, import.GetMethodProps(candidate).ThrowIfFailed());
            if(HasStateMachine(import, candidate, AsyncMethod, name))
                return new MethodFacts(original, candidate.Value);
            if(iterators.Any(attribute => HasStateMachine(import, candidate, attribute, name)))
                return new MethodFacts(original with { Name = $"{original.Name}~resume" });
        }

        return null;
    }

    private static bool HasStateMachine(IMetaDataImport import, MdMethodDef method, string attribute, byte[] machine)
    {
        HResult<NativePointer<byte>> data = import.GetCustomAttributeByName(new MdToken(method.Value), CompilerServices + attribute);
        return data.Error.IsOK && data.Result.Length > 0 && data.Result.AsSpan.IndexOf(machine) >= 0;
    }

    private static List<MdMethodDef> Named(IMetaDataImport import, MdTypeDef type, string name)
    {
        HCORENUM cursor = default;
        MdMethodDef[] part = new MdMethodDef[16];
        List<MdMethodDef> methods = new();
        while(import.EnumMethodsWithName(ref cursor, type, name, part, out uint count) && count > 0)
            methods.AddRange(part[..(int)count]);
        import.CloseEnum(cursor);
        return methods;
    }
}
