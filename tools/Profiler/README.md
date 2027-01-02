# ABox.Profiler

`ABox.Profiler` shows where a .NET app uses its time: the slowest methods, the number of calls and the call tree. The app and its DLLs do not change. The profiler is a tool of this repository, not a package.

## How it works

```text
.NET event        a method compiles, a call ends, a call continues after a wait, an object is allocated
  → Listener      accepts the event or not
  → call tree     finds the path: the method and all its callers
  → Metric        calculates and keeps a value for the path
  → Reporter      reads the metrics and adds its section to the report
```

- The profiler uses the official profiling interface and the task events of .NET. The library Silhouette connects C# to the interface.
- .NET compiles a method, and the listeners decide if the profiler measures it. A method that they do not accept has no added cost.
- Only the metrics that a reporter reads are active.
- The counts and the callers are exact. The times change a little in each run.

## Start

```bash
dotnet run --project tools/Profiler/Runner -- --assemblies "ABox.;Shop" -- dotnet Shop.dll
```

The runner shows the report at the end, and gives the exit code of the app.

To build the profiler, you need the C++ tools: the C++ workload of Visual Studio on Windows, or `clang` and `zlib1g-dev` on Linux. Only x64 has the assembly stub that .NET calls.

## Options

A list has `;` between its values.

| Option | Values | Default |
|---|---|---|
| `--assemblies` | Prefixes of assembly names | `ABox.` |
| `--listeners` | Names of listeners | `entry-points;named-methods` |
| `--names` | Parts of method names, for `named-methods` | None |
| `--reporters` | Names of reporters | `slowest-methods;slowest-paths;waits` |
| `--start` | `on` or `off` | `on` |
| `--output` | A folder. Each run makes a subfolder | `artifacts/profile` |

### Listeners

| Name | Accepts |
|---|---|
| `entry-points` | Public methods of public types, and methods that implement an interface or override a base method. Not a property or a constructor with less than 16 bytes of compiled code |
| `named-methods` | Methods with one of the texts of `--names` in their full name, private methods included |
| `all-methods` | All methods |
| `slow-calls` | Calls of 1 ms or more |

One listener that accepts a method is sufficient. The time of a method that is not measured goes to the measured method that calls it.

### Reporters

| Name | Section in the report |
|---|---|
| `slowest-methods` | The 20 methods with the most own time, their calls and their longest call |
| `slowest-paths` | The call tree, with the paths that have 1% or more of the time |
| `waits` | The 20 methods that wait the longest at an `await` |
| `all-paths` | All paths, with tabs between the columns |
| `allocations` | The 20 methods that allocate the most memory |
| `outliers` | Calls that take more than 10 times the average of their path and more than 50 microseconds |
| `each-call` | The name of a `.calls.tsv` file with one line for each call |

`each-call` makes a large file. Use it with `slow-calls`, or with `--listeners named-methods --names <text>`.

## Change the measurement in a running app

The runner shows the path of the control file at the start. Write one line to this file:

| Line | Result |
|---|---|
| `on` | Measures the methods that the listeners accept |
| `on ABox.Messages.Pipelines Orders` | Uses these texts as `--names` |
| `off` | Stops and writes a report with the totals since the start of the app |

## Extend

To add a behavior, create one class in `Core/Features/`. To remove it, delete the class. The profiler finds the classes, and the option name comes from the class name: `SlowCalls` is `slow-calls`. Put `[Default]` on a listener or a reporter that runs when the option is absent.

### Listener

A listener decides if one kind of event is accepted. If no listener is active for a kind of event, all its events are accepted.

```csharp
internal sealed class LargeObjects: Listener<ObjectAllocated>
{
    public override bool Accepts(in ObjectAllocated found)
    {
        return found.Bytes > 85_000;
    }
}
```

| Event | When |
|---|---|
| `MethodCompiled` | One time for each method, before its first call |
| `CallEnded` | A call ends, or a part of an `async` call between two waits |
| `CallContinued` | An `async` call continues after a wait |
| `ObjectAllocated` | The app allocates an object |

### Metric

A metric has one value for each path. The value is a struct or a number.

```csharp
internal sealed class LargestObjects: Metric<ObjectAllocated, long>
{
    protected override void Record(in ObjectAllocated found, ref long value)
    {
        value = Math.Max(value, found.Bytes);
    }

    protected override void Merge(ref long into, in long from)
    {
        into = Math.Max(into, from);
    }
}
```

`Merge` joins the values of two threads, or of two paths.

### Reporter

A reporter gets its metrics in the constructor. This also makes them active.

```csharp
internal sealed class ObjectSizes(LargestObjects objects): Reporter
{
    public override void Write(CallTree tree, TextWriter writer)
    {
        foreach(CallPath path in tree.Paths.OrderByDescending(path => objects.Of(path)).Take(10))
            writer.WriteLine($"{objects.Of(path)}  {path}");
    }
}
```

### Event

A new kind of event is a change to the kernel:

1. Add its type to `Core/Kernel/Events/`.
2. Override its callback in `RuntimeCallback`, or read it in `TaskEvents`.
3. Record it in `CallRecorder`, in a `Feed` of its type.

## Limits

- **Time:** each measured call has a fixed cost, below 0.1 microseconds, and each wait costs some microseconds. An app with very many small calls becomes much slower. For real times, use `dotnet-trace` in a separate run.
- **First wait:** the first `await` that waits includes the time in which .NET starts its task events, about 60 ms.
- **Total time:** it is the own time of the path and all paths below it. It does not include the time of a wait. Work on many threads can give more time than the run.
- **Blocked thread:** the own time of a call includes the time that it blocks its thread. So `<Main>`, which blocks for an `async` `Main`, has a long own time.
- **Callers after a wait:** a call that started to wait before the command `on` has the caller `(caller not known, after a wait)`. If its method is not measured, the methods that it calls have no caller.
- **Code with no `await`:** the code of `ContinueWith`, and of a `Task.Run` that nobody awaits, has no caller. This is also true for a method with a pooled `ValueTask` builder.
- **Iterators:** the code of an iterator has the name `Method~resume`.
- **Report:** if something kills the app, there is no report. The command `off` writes one before the end.
- **Start:** the profiler loads when the app starts. It cannot connect to an app that runs without it.
- **Precompiled assemblies:** the profiler does not see the methods of an assembly that has ReadyToRun code.
- **Change of names:** calls that run at that moment can have an incomplete path.

## Folders

The profiler has the shape of a VSA app: each feature has its own folder, and the kernel has no feature code.

| Folder | Contains |
|---|---|
| `Core/` | The native library that .NET loads. `RuntimeCallback` receives the events |
| `Core/Features/Selection/` | The listeners that select the methods |
| `Core/Features/Times/` | Calls and times |
| `Core/Features/Async/` | Waits |
| `Core/Features/Memory/` | Allocations |
| `Core/Features/SpecialCalls/` | Outliers, slow calls and the file of each call |
| `Core/Kernel/{Events,Listeners,Metrics,Reporters}/` | The base types of the features |
| `Core/Kernel/Parts/` | Finds and makes the listeners, metrics and reporters |
| `Core/Kernel/Calls/` | The call tree, and the connection of `async` calls |
| `Core/Kernel/Methods/` | The facts of each method |
| `Core/Kernel/Control/` | Start and stop in a running app |
| `Core/Kernel/Runtime/` | The connection to .NET: hooks, assembly stubs, task events |
| `Runner/` | The command that starts an app with the profiler and shows the report |

A reporter can read a metric of another feature. The kernel never uses a feature.

## Test

```bash
dotnet test --solution tools/Profiler/ABox.Profiler.slnx
```
