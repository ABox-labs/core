# ABox core libraries

Small, generic .NET libraries for apps that find their types with a scan and send messages in one process. Each library is one package. The target is `netstandard2.0`, so the libraries also load in Unity.

| Package | Contains | Uses |
|---|---|---|
| `ABox.TypeScan` | Type scope, type scan, close of open generics | DI abstractions |
| `ABox.Messages` | Messages, `Result`, `Error`, the bus with pipelines, and the message catalog | `ABox.TypeScan` |
| `ABox.Serialization` | Finds a type by its key and binds its values from JSON | `ABox.Messages`, `ABox.TypeScan` |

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

A caller outside the app can send a `Command`. Use `Message` for a message that stays in the app.

`Handler` gives `Scope` and `Priority` their defaults. If a message has several handlers, override `Priority` to set their order. A class that has another base class can implement `IHandler` itself.

The app gives the scan its assemblies and namespaces, and adds a pipeline:

```csharp
services.AddTypeScan(new TypeScope([typeof(Buy).Assembly], ["Shop"], []));
services.AddPipeline(new PipelineBuilder(typeof(ICommand<>)));

Result<Receipt> receipt = await bus.Send(new Buy(3));
```

A handler returns a value or an `Error`. The conversion to `Result<T>` makes an `Error` a failed result, also when `T` is `object`.

To find setup errors at the start, get the `SetupDiagnostics` service and call `Check()`. To change the level of a diagnostic, register a `DiagnosticSettings` instance as a service.

### Key and effect

Each message has a key and an effect. The base records give the defaults, and a message overrides them:

```csharp
public sealed record ListStock: Command<Stock>
{
    public override string Key => "stock/list";

    public override Effect Effect => Effect.Read;
}
```

- The default key is `group/name`. The group is the last part of the namespace. The name is the type name without `Command` or `Message` at its end. So `Shop.Buy` has the key `shop/buy`.
- The default effect is `Write`.
- Both are fixed values of the type. If one depends on the data of the message, the catalog throws an error.
- A message cannot have its own data with the name `Key` or `Effect`. The JSON of a message contains the two values.

A type that cannot use the base records implements `IMessage` or `ICommand`, and gives the two values itself.

### Message catalog

The `MessageCatalog` service lists the messages of the type scan, with their key, effect, response type and `HasHandler`:

```csharp
IEnumerable<MessageEntry> commands = catalog.Of<ICommand>();
Result<MessageEntry> entry = catalog.Find("shop/buy");
```

If two messages have the same key, the catalog throws an error. `SetupDiagnostics.Check()` makes the catalog, so this error occurs at the start.

### Serializer

The serializer finds a type by its key, `group/name` or `name`. For a message, it uses the key of the catalog. It finds only messages that have a handler.

For each other type, the group is the static `Group` property. If the type has none, the group is the last part of the nearest scope namespace, or else of the namespace of the type.

The full app, with the serializer, is `tests/Packages/Program.cs` in the [repository](https://github.com/ABox-labs/core).

## Get the packages

All packages have the same version. A merge to `main` that can change a package publishes a preview to [nuget.org](https://www.nuget.org/packages/ABox.Messages).

## Build and test

1. Install the .NET 10 SDK.
2. Run the tests: `dotnet test --solution ABox.Core.slnx`.
3. Pack the libraries and run an app that uses only the packages: `tests/Packages/check.sh`.

## Change the code

Start with [AGENTS.md](AGENTS.md). It is the index of the guides in `docs/`.
