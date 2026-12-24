# ABox core libraries

Small, generic .NET libraries for apps that find their types with a scan and send messages in one process. Each library is one package. The target is `netstandard2.0`, so the libraries also load in Unity.

| Package | Contains | Uses |
|---|---|---|
| `ABox.TypeScan` | Type scope, type scan, close of open generics | DI abstractions |
| `ABox.Messages` | Message contracts, `Result`, `Error`, and the bus with pipelines | `ABox.TypeScan` |
| `ABox.Composition` | Installers, the composition root that detects them, factories and child scopes | `ABox.TypeScan` |
| `ABox.Composition.Microsoft` | The bridge to the Microsoft container | `ABox.Composition` |
| `ABox.Composition.Autofac` | The bridge to Autofac | `ABox.Composition` |
| `ABox.Serialization` | Finds a type by its key and binds its values from JSON | `ABox.Messages`, `ABox.TypeScan` |

## Use

A message and its handler need only `ABox.Messages`:

```csharp
public sealed record Receipt(int Total): IResponse;

public sealed record Buy(int Count): ICommand<Receipt>;

public sealed class BuyHandler: Handler<Buy, Receipt>
{
    public override Task<Result<Receipt>> HandleAsync(IEnvelope<Buy> envelope)
    {
        return Task.FromResult<Result<Receipt>>(new Receipt(envelope.Message.Count * 10));
    }
}
```

`Handler` gives `Scope` and `Priority` their defaults. If a message has several handlers, override `Priority` to set their order. A class that has another base class can implement `IHandler` itself.

The app gives the scan its assemblies and namespaces, and adds a pipeline:

```csharp
services.AddTypeScan(new TypeScope([typeof(Buy).Assembly], ["Shop"], []));
services.AddPipeline(new PipelineBuilder(typeof(ICommand<>)));

Result<Receipt> receipt = await bus.Publish(new Buy(3));
```

A handler returns a value or an `Error`. The conversion to `Result<T>` makes an `Error` a failed result, also when `T` is `object`.

The bus checks the messages at the first publish. To change the level of a check, register a `MessageChecks` instance as a service.

The serializer finds a type by its key, `group/name` or `name`. The group is the static `Group` property of the type. If the type has none, the group is the last part of the nearest scope namespace, or else of the namespace of the type.

### Compose an app

A module, a package or an app registers its services in an installer. The app detects the installers and selects the container:

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .UseContainer(new MicrosoftBridge())
    .Build();
```

The README of each package has the features and the folders: [ABox.Composition](https://github.com/ABox-labs/core/blob/main/src/Composition/Core/README.md), [ABox.Composition.Microsoft](https://github.com/ABox-labs/core/blob/main/src/Composition/Bridges/Microsoft/README.md) and [ABox.Composition.Autofac](https://github.com/ABox-labs/core/blob/main/src/Composition/Bridges/Autofac/README.md).

The full app, with the serializer, is `tests/Packages/Program.cs` in the [repository](https://github.com/ABox-labs/core).

## Get the packages

All packages have the same version. A merge to `main` that can change a package publishes a preview to [nuget.org](https://www.nuget.org/packages/ABox.Messages).

## Build and test

1. Install the .NET 10 SDK.
2. Run the tests: `dotnet test --solution ABox.Core.slnx`.
3. Pack the libraries and run an app that uses only the packages: `tests/Packages/check.sh`.

## Change the code

Start with [AGENTS.md](AGENTS.md). It is the index of the guides in `docs/`.
