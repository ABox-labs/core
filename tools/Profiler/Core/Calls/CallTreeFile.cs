using System.Text;
using ABox.Profiler.Methods;
using ABox.Profiler.Metrics;

namespace ABox.Profiler.Calls;

internal sealed unsafe class CallTreeFile(Metric[] metrics, MethodNames names)
{
    public void Write(string path)
    {
        string[] all = names.All();
        if(all.Length == 0)
            return;
        CallNode* root = CallTree.Merged();
        using(StreamWriter writer = new(path, false, new UTF8Encoding(false)) { NewLine = "\n" })
        {
            writer.WriteLine($"#path\t{string.Join('\t', metrics.SelectMany(metric => metric.Columns))}");
            writer.WriteLine($"#mismatches {CallTree.Mismatches} threads {CallTree.Threads}");
            for(int id = 0; id < all.Length; id++)
                writer.WriteLine($"N\t{id}\t{all[id]}");
            WriteChildren(writer, root, "");
        }

        CallTree.Free(root);
    }

    private void WriteChildren(StreamWriter writer, CallNode* parent, string path)
    {
        for(CallNode* node = parent->FirstChild; node != null; node = node->NextSibling)
        {
            string nodePath = $"{path}/{node->Method}";
            writer.Write($"T\t{nodePath}");
            foreach(Metric metric in metrics.Where(metric => metric.Columns.Length > 0))
                writer.Write($"\t{metric.Write(CallNode.Numbers(node) + metric.Node)}");
            writer.WriteLine();
            WriteChildren(writer, node, nodePath);
        }
    }
}
