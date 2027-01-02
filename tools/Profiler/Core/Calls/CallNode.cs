using System.Runtime.InteropServices;

namespace ABox.Profiler.Calls;

internal unsafe struct CallNode
{
    public const int Root = -1;

    public int Method;
    public CallNode* FirstChild;
    public CallNode* NextSibling;

    public static CallNode* Create(int method, int size)
    {
        CallNode* node = (CallNode*)NativeMemory.AllocZeroed((nuint)size);
        node->Method = method;
        return node;
    }

    public static long* Numbers(CallNode* node)
    {
        return (long*)(node + 1);
    }

    public static CallNode* Child(CallNode* parent, int method, int size)
    {
        CallNode* first = parent->FirstChild;
        return first != null && first->Method == method ? first : FindOrAdd(parent, method, size);
    }

    private static CallNode* FindOrAdd(CallNode* parent, int method, int size)
    {
        CallNode* found = TakeLaterChild(parent, method);
        if(found == null)
            found = Create(method, size);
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
