# ABox.Composition

Each module, package or app registers its services in one installer. The composition root finds the installers, and gives the services to the container that the entry point selects.

`ABox.Composition` has no container. The container makes and disposes all services.

## How it works

```
Build:     generator → writes the list of references with installers
Start:     Detect → reads the list → runs each Installer → IServiceCollection
Container: Build(bridge) → BuildServiceProvider or Autofac
```

## Folders

| Folder | Content |
|---|---|
| Root | `CompositionRoot`, the start of each app |
| `Installers/` | `Installer`, and the order of the installs |
| `Installers/Detection/` | Reads the list of the generator |
| `Services/` | `AddFactory` |
| `Scopes/` | `Scope` and `OwnedScope`, for child scopes |
| `Containers/` | `ContainerBridge`, the base of each bridge |
| `../Generators/` | The generator, which ships in this package |

## Start

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .Build(new MicrosoftBridge());

Shop shop = root.Services.GetRequiredService<Shop>();
```

The bridges are separate packages: `ABox.Composition.Microsoft` and `ABox.Composition.Autofac`.

## Features

### Register services

```csharp
public sealed class ShopInstaller: Installer
{
    protected override void Install(IServiceCollection services)
    {
        services.AddSingleton<Clock>();
        services.AddScoped<Orders, FileOrders>();
        services.AddTransient<Report>();
        services.AddLogging();
    }
}
```

An installer uses the standard `IServiceCollection` of .NET, and registers everything that its library needs. The last registration of a service wins.

### Make an object with values

```csharp
services.AddFactory<string, Card>();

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
    .Configure(services => services.AddSingleton<Clock, FakeClock>());
```

- `Install` adds an installer, and first the installers of the libraries that its assembly references.
- `Without` leaves one out.
- `Configure` runs after all installers, so it can replace a service.
- Each installer installs one time. An installer does not install another one: `Install` finds the references and their order.

The root also registers the type scan of `ABox.Types`, so do not call `AddTypeScan`.

### Write a root class for an app

```csharp
public sealed class ShopRoot: CompositionRoot
{
    public ShopRoot()
    {
        Detect(typeof(ShopRoot).Assembly);
        Without<DemoInstaller>();
    }
}

await using OwnedScope root = new ShopRoot().Build(new MicrosoftBridge());
```

The entry point makes the root and selects the container. Nothing searches for a root class.

### Use the container of a host

```csharp
new CompositionRoot().Detect().InstallTo(builder.Services);
```

The host builds its own container, so this needs no bridge. `Scope` is not available there.

A host that does not use the root can add one installer. `Install` adds the installers of the references first, as in the root. If an installer reads the type scan, add the scan before the installer:

```csharp
builder.Services.AddTypeScan(scope).Install<ShopInstaller>();
```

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
await using OwnedScope child = scope.CreateChild(services => services.AddScoped<Clock, FakeClock>());
```

The Microsoft container has no such function, so this call stops with a `NotSupportedException`.

### Connect another container

Derive from `ContainerBridge` and call the container in `Build`. If the container can replace services in a child scope, also override `CreateChild`.
