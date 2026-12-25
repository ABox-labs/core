# ABox.Composition

Each module, package or app registers its services in one installer. The composition root finds the installers, and gives the services to the container that the app selects.

`ABox.Composition` has no container. The container makes and disposes all services.

## How it works

```
Build:     generator → writes the list of references with installers
Start:     Detect → reads the list → runs each Installer → IServiceCollection
Container: UseContainer → bridge → BuildServiceProvider or Autofac
```

## Folders

| Folder | Content |
|---|---|
| Root | `CompositionRoot`, the start of each app |
| `Installers/` | `Installer`, its `InstallContext`, and the order of the installs |
| `Installers/Detection/` | Reads the list of the generator |
| `Services/` | `Registrations`, the short methods for services |
| `Scopes/` | `Scope` and `OwnedScope`, for child scopes |
| `Containers/` | `ContainerBridge`, the base of each bridge |
| `../Generators/` | The generator, which ships in this package |

## Start

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .UseContainer(new MicrosoftBridge())
    .Build();

Shop shop = root.Services.GetRequiredService<Shop>();
```

The bridges are separate packages: `ABox.Composition.Microsoft` and `ABox.Composition.Autofac`.

## Features

### Register services

```csharp
public sealed class ShopInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Single<Clock>();
        context.Scoped<Orders, FileOrders>();
        context.Transient<Report>();
        context.Services.AddLogging();
    }
}
```

`Services` is the `IServiceCollection`, for each .NET method that needs one. The last registration of a service wins.

### Make an object with values

```csharp
context.Factory<string, Card>();

public sealed class Deck(Func<string, Card> newCard)
{
    public Card Ace { get; } = newCard("Ace");
}
```

The caller gives the `string`, and the container gives the other constructor parameters. A factory takes one or two values.

### Detect the installers

`Detect()` starts at the entry assembly. If the app is a different assembly, use `Detect(typeof(App).Assembly)`.

The compiler drops a reference that the code does not use, so a search at run time misses libraries. The generator writes the list into each project at build time:

```csharp
[assembly: InstallerReferences("Shop.Billing", "Shop.Orders")]
```

Detection leaves out a library that is not in the output of the app, for example a reference with `ExcludeAssets="runtime"`.

A library installs before the libraries that use it, and the app is last. In one assembly, `Order` comes first, then the name.

### Select the installers

```csharp
new CompositionRoot()
    .Install<ShopInstaller>()
    .Without<DemoInstaller>()
    .Configure(context => context.Single<Clock, FakeClock>());
```

- `Install` adds an installer with no detection.
- `Without` leaves one out.
- `Configure` runs after all installers, so it can replace a service.
- In an installer, `context.Install<T>()` installs another one first. Each installer installs one time.

The root also registers the type scan of `ABox.Types`, so do not call `AddTypeScan`.

### Write a root class for an app

```csharp
public sealed class ShopRoot: CompositionRoot
{
    public ShopRoot()
    {
        Detect(typeof(ShopRoot).Assembly);
        Without<DemoInstaller>();
        UseContainer(new MicrosoftBridge());
    }
}

await using OwnedScope root = new ShopRoot().Build();
```

The entry point makes the root. Nothing searches for a root class.

### Use the container of a host

```csharp
new CompositionRoot().Detect().InstallTo(builder.Services);
```

The host builds its own container, so this needs no bridge. `Scope` is not available there.

A host that can use a bridge reads `ContainerBridge` of the root. It is `null` until the app calls `UseContainer`.

### Make a child scope

```csharp
public sealed class Screen(Scope scope)
{
    public OwnedScope Open()
    {
        return scope.CreateChild();
    }
}
```

A child shares the singletons, and has its own scoped services. The owner disposes it.

With Autofac, a child can also replace services for itself and the scopes below it:

```csharp
await using OwnedScope child = scope.CreateChild(services => services.Scoped<Clock, FakeClock>());
```

The Microsoft container has no such function, so this call stops with a `NotSupportedException`.

### Connect another container

Derive from `ContainerBridge` and call the container in `Build`. If the container can replace services in a child scope, also override `CreateChild`.
