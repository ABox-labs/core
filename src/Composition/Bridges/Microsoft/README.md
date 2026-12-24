# ABox.Composition.Microsoft

The bridge from `ABox.Composition` to the Microsoft container, `Microsoft.Extensions.DependencyInjection`.

## How it works

`MicrosoftBridge` is the only class. It calls `BuildServiceProvider`, and the Microsoft container does all the other work.

## Folders

The project has one class in its root, and no subfolders.

## Start

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .UseContainer(new MicrosoftBridge())
    .Build();
```

## Features

### Check the services at the start

```csharp
new MicrosoftBridge(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true })
```

## Limit

The Microsoft container cannot replace services in a child scope. `CreateChild()` works, but `CreateChild(services => ...)` stops with a `NotSupportedException`. If the app needs it, use `ABox.Composition.Autofac`.
