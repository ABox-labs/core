# ABox.Profiler

`ABox.Profiler` shows where a .NET app uses its time: the slowest methods, the number of calls and the call tree. The app and its DLLs do not change. The profiler is a tool of this repository, not a package.

## How it works

```text
Runner      starts the app with the environment variables of the profiler
  → .NET    loads the profiler and calls it at the start and the end of each measured method
  → Core    adds each call to the totals of its path in the call tree
  → file    at the end, one file for each process
```

- The profiler uses the official profiling interface of .NET. The library Silhouette connects C# to it.
- When .NET compiles a method, the profiler selects if it measures the method. A method that it does not measure has no added cost.
- The counts and the callers are exact, and they are the same in each run. The times change a little.

## Start

```bash
dotnet run --project tools/Profiler/Runner -- --assemblies "ABox.;Shop" -- dotnet Shop.dll
```

The runner shows the slowest methods and the call tree, and gives the exit code of the app.

To build the profiler, you need the C++ tools: the C++ workload of Visual Studio on Windows, or `clang` and `zlib1g-dev` on Linux. Only x64 has the assembly stub that .NET calls.

## Options

| Option | Values | Default |
|---|---|---|
| `--assemblies` | Prefixes of assembly names, with `;` between them | `ABox.` |
| `--methods` | `entry`, `all` or `none` | `entry` |
| `--detail` | Parts of method names, with `;` between them | None |
| `--metrics` | `outliers`, `longest`, `allocations`, `calls`, with `;` between them | None |
| `--start` | `on` or `off` | `on` |
| `--output` | A folder. Each run makes a subfolder | `artifacts/profile` |

## Features

### Measure only entry points

With `--methods entry`, the profiler measures each public method of a public type, and each method that implements an interface or overrides a base method. The time of a private method goes to the entry point that calls it.

A property or a constructor with less than 16 bytes of compiled code is not an entry point.

### Add detail for one part

`--detail` also measures each method that has the text in its full name, private methods included:

```bash
dotnet run --project tools/Profiler/Runner -- --detail ABox.Messages.Pipelines -- dotnet Shop.dll
```

With `--methods none`, the profiler measures only these methods.

### Change the measurement in a running app

The runner shows the path of the control file at the start. Write one line to this file:

| Line | Result |
|---|---|
| `on` | Measures the methods of `--methods` |
| `on ABox.Messages.Pipelines Orders` | Also measures the methods with one of these texts |
| `off` | Stops and writes a file with the totals since the start of the app |

### Record special cases or each call

- `outliers`: the calls that take more than 10 times the average of their path and more than 50 microseconds. The file has the number of these calls, and the 5 slowest with their start times.
- `calls`: also writes one record of 40 bytes for each call, to a `.calls` file. Use it with `--methods none` and `--detail`, because 80 million calls make a file of 3.2 GB.

### Add a metric

A metric is one class in `Core/Metrics/` and one line in `MetricList`. It has some numbers for each path, and the call tree keeps them:

```csharp
internal sealed unsafe class Longest(): Metric(1)
{
    public override string[] Columns => ["longest_ms"];

    public override void Leave(in Call call, long* node, long* frame)
    {
        node[0] = Math.Max(node[0], call.Total);
    }
}
```

`Merge` joins the numbers of two threads, and `Write` makes the text of the columns.

## Output file

`profile-<process>.tsv` has tabs between the columns:

| Line | Content |
|---|---|
| `#path` | The names of the columns |
| `#mismatches` | The ends of calls that had no correct start. The value must be 0 if you did not change the measurement in the run |
| `N` | The number, the assembly and the name of a method |
| `T` | A path of method numbers, and its values |

## Limits

- **Time:** each measured call has a fixed cost, below 0.1 microseconds. An app with very many small calls becomes much slower. For real times, use `dotnet-trace` in a separate run.
- **Waits:** the time of a call includes the time that it waits. So `<Main>`, which waits for an `async` `Main`, has a long own time.
- **`async`:** the code of an `async` method has the name `Method~resume`. After an `await`, it has no caller.
- **Start:** the profiler loads when the app starts. It cannot connect to an app that runs without it.
- **Precompiled assemblies:** the profiler does not see the methods of an assembly that has ReadyToRun code.
- **Change of detail:** calls that run at that moment can have an incomplete path.

## Folders

| Folder | Contains |
|---|---|
| `Core/` | The native library that .NET loads: `Listener` receives the events |
| `Core/Hooks/` | The assembly stubs, and the flag that adds hooks to a method |
| `Core/Methods/` | The facts of each method, and the rule that selects it |
| `Core/Calls/` | The call tree and its file |
| `Core/Metrics/` | The metrics |
| `Core/Control/` | Start, stop and detail in a running app |
| `Runner/` | The command that starts an app with the profiler, and the report |

## Test

```bash
dotnet test --solution tools/Profiler/ABox.Profiler.slnx
```
