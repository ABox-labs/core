# ABox core libraries

Small, generic .NET libraries for apps that find their types with a scan and send messages in one process. Each library is one package. The target is `netstandard2.0`, so the libraries also load in Unity.

| Package | Contains | Uses |
|---|---|---|
| `ABox.Types` | Utilities for types: the type scan, and the close of open generics | DI abstractions |
| `ABox.Messages` | Messages, `Result`, `Error`, the bus with pipelines, and the message catalog | `ABox.Composition`, `ABox.Types` |
| `ABox.Composition` | Installers, the composition root that detects them, factories and child scopes | `ABox.Types` |
| `ABox.Composition.Microsoft` | The bridge to the Microsoft container | `ABox.Composition` |
| `ABox.Composition.Autofac` | The bridge to Autofac | `ABox.Composition` |
| `ABox.Serialization` | Finds a type by its key and binds its values from JSON | `ABox.Messages`, `ABox.Composition`, `ABox.Types` |

## Use

A message and its handler need only `ABox.Messages`:

```csharp
public sealed record Receipt(int Total);

public sealed record Buy(int Count): Command<Receipt>;

public sealed class BuyHandler: Handler<Buy, Receipt>
{
    public override Task<Result<Receipt>> HandleAsync(IEnvelope<Buy> envelope)
    {
        return Task.FromResult<Result<Receipt>>(new Receipt(envelope.Message.Count * 10));
    }
}
```

The app builds a composition root, as "Compose an app" shows. The root detects the installers of the ABox libraries. The one of `ABox.Messages` adds the bus:

```csharp
Envelope<Receipt> receipt = await bus.Send(new Buy(3));
```

The [README of `ABox.Messages`](https://github.com/ABox-labs/core/blob/main/src/Messages/README.md) shows how it works, its folders and its features.

### Serializer

The serializer finds a type by its key, `group/name` or `name`. For a message, it uses the key of the catalog. It finds only messages that have a handler.

For each other type, the group is the static `Group` property. If the type has none, the group is the last part of the nearest scope namespace, or else of the namespace of the type.

### Compose an app

A module, a package or an app registers its services in an installer. The app detects the installers and selects the container:

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .Build(new MicrosoftBridge());
```

The README of each package has the features and the folders: [ABox.Composition](https://github.com/ABox-labs/core/blob/main/src/Composition/Core/README.md), [ABox.Composition.Microsoft](https://github.com/ABox-labs/core/blob/main/src/Composition/Bridges/Microsoft/README.md) and [ABox.Composition.Autofac](https://github.com/ABox-labs/core/blob/main/src/Composition/Bridges/Autofac/README.md).

The full app, with the serializer, is `tests/Packages/Program.cs` in the [repository](https://github.com/ABox-labs/core).

## Get the packages

All packages have the same version. [nuget.org](https://www.nuget.org/packages/ABox.Messages) has the releases from `main` and the previews from `dev`. To use a preview, give its full version.

## Build and test

1. Install the .NET 11 SDK and the .NET 10 runtime.
2. Run the tests: `dotnet test --solution ABox.Core.slnx`.
3. Pack the libraries and run an app that uses only the packages: `tests/Packages/check.sh`.

## Change the code

Start with [AGENTS.md](AGENTS.md). It is the index of the guides in `docs/`.
