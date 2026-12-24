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

A module, a package or an app has an installer. It registers its services with short methods:

```csharp
public sealed class ShopInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Single<Clock>();
        context.Factory<string, Card>();
        context.Services.AddPipeline(new PipelineBuilder(typeof(ICommand<>)));
    }
}
```

`Factory<string, Card>()` registers a `Func<string, Card>`. `Services` is the way out for each .NET method that takes an `IServiceCollection`.

The app detects the installers and selects the container:

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .UseContainer(new MicrosoftBridge())
    .Build();
```

- `Detect()` finds the installers of the app and of each reference. A generator in the package writes the list at build time. If the app is not the entry assembly, use `Detect(typeof(App).Assembly)`.
- A library installs before the libraries that use it, and the app is last. In one assembly, `Order` comes first, then the name. The last registration wins.
- Each installer installs one time. `context.Install<T>()` installs another one first, and `Without<T>()` leaves one out.
- `Install<T>()` on the root adds an installer with no detection.
- The root registers the type scan, so do not call `AddTypeScan`.
- `InstallTo(services)` fills the `IServiceCollection` of a host that has its own container.
- `context.ConfigureContainer<ContainerBuilder>(...)` uses a function of one container. If the app uses a different container, the build of the root stops.

A child scope replaces services only for itself. A service can take a `Scope` in its constructor to make one:

```csharp
await using OwnedScope child = scope.CreateChild(services => services.Scoped<Clock, FakeClock>());
```

The Microsoft container cannot share an open generic singleton with a child scope. `CreateChild` then stops with an error, except for the types of `Microsoft.Extensions`, which the child gets again. Autofac has no such limit.

The full app, with the serializer, is `tests/Packages/Program.cs` in the [repository](https://github.com/ABox-labs/core).

## Get the packages

All packages have the same version. A merge to `main` that can change a package publishes a preview to [nuget.org](https://www.nuget.org/packages/ABox.Messages).

## Build and test

1. Install the .NET 10 SDK.
2. Run the tests: `dotnet test --solution ABox.Core.slnx`.
3. Pack the libraries and run an app that uses only the packages: `tests/Packages/check.sh`.

## Change the code

Start with [AGENTS.md](AGENTS.md). It is the index of the guides in `docs/`.
