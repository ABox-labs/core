using ABox.Profiler.Kernel.Methods;

namespace ABox.Profiler.Kernel.Calls;

internal sealed unsafe class CallTree: IDisposable
{
    private const string UnknownCaller = "(caller not known, after a wait)";

    private readonly CallNode* root;
    private readonly MethodNames names;
    private readonly List<CallPath> paths = new();

    public CallTree(CallNode* root, MethodNames names)
    {
        this.root = root;
        this.names = names;
        AddCallees(root, null);
    }

    public IReadOnlyList<CallPath> Paths => paths;

    public IEnumerable<IGrouping<string, CallPath>> Methods => paths.GroupBy(path => path.Method);

    public IEnumerable<CallPath> WithCallees(CallPath path)
    {
        return paths.Skip(path.Index).Take(path.Callees + 1);
    }

    public void Dispose()
    {
        CallNode.Free(root);
    }

    private void AddCallees(CallNode* parent, CallPath? caller)
    {
        for(CallNode* node = parent->FirstChild; node != null; node = node->NextSibling)
        {
            string method = node->Method == CallNode.UnknownCaller ? UnknownCaller : names.Of(node->Method);
            CallPath path = new(paths.Count, method, caller, CallNode.Values(node));
            paths.Add(path);
            AddCallees(node, path);
            path.Callees = paths.Count - path.Index - 1;
        }
    }
}
