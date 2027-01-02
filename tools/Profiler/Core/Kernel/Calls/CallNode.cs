using System.Runtime.InteropServices;

namespace ABox.Profiler.Kernel.Calls;

internal unsafe struct CallNode
{
    public const int Root = -1;
    public const int UnknownCaller = -2;

    public int Method;
    public CallNode* Parent;
    public CallNode* FirstChild;
    public CallNode* NextSibling;

    public static CallNode* Create(int method, CallNode* parent, int valuesSize)
    {
        CallNode* node = (CallNode*)NativeMemory.AllocZeroed((nuint)(sizeof(CallNode) + valuesSize));
        node->Method = method;
        node->Parent = parent;
        return node;
    }

    public static byte* Values(CallNode* node)
    {
        return (byte*)(node + 1);
    }

    public static CallNode* Child(CallNode* parent, int method, int valuesSize)
    {
        CallNode* first = parent->FirstChild;
        return first != null && first->Method == method ? first : FindOrAdd(parent, method, valuesSize);
    }

    public static void Free(CallNode* node)
    {
        for(CallNode* child = node->FirstChild; child != null;)
        {
            CallNode* next = child->NextSibling;
            Free(child);
            child = next;
        }

        NativeMemory.Free(node);
    }

    private static CallNode* FindOrAdd(CallNode* parent, int method, int valuesSize)
    {
        CallNode* found = TakeLaterChild(parent, method);
        if(found == null)
            found = Create(method, parent, valuesSize);
        found->NextSibling = parent->FirstChild;
        parent->FirstChild = found;
        return found;
    }

    private static CallNode* TakeLaterChild(CallNode* parent, int method)
    {
        for(CallNode* before = parent->FirstChild; before != null; before = before->NextSibling)
        {
            CallNode* node = before->NextSibling;
            if(node == null || node->Method != method)
                continue;
            before->NextSibling = node->NextSibling;
            return node;
        }

        return null;
    }
}
