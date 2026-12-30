# ABox.Composition.Autofac

The bridge from `ABox.Composition` to Autofac.

## How it works

`AutofacBridge` is the only class. It calls the adapter `Autofac.Extensions.DependencyInjection`, and Autofac does all the other work.

| Call | Autofac |
|---|---|
| `Build()` | `AutofacServiceProviderFactory` |
| `CreateChild()` | `CreateScope` of the adapter |
| `CreateChild(services => ...)` | `BeginLifetimeScope` with the replacements |

## Folders

The project has one class in its root, and no subfolders.

## Start

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .Build(new AutofacBridge());
```

## Features

### Use the functions of Autofac

```csharp
new AutofacBridge(builder => builder.RegisterModule<AuditModule>())
```

The lambda gets the `ContainerBuilder` after all installers.

### Replace services in a child scope

```csharp
await using OwnedScope child = root.CreateChild(services => services.AddScoped<Clock, FakeClock>());
```

The replacement applies to the child and to the scopes below it.
