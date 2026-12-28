# ABox.Types

`ABox.Types` has the utilities for types. The scan finds the types of an app by their base type and registers them as services. The generics part closes open generic types, for example `Store<T>` to `Store<Book>`, and it also works without a scan.

## How it works

```text
TypeScope                 the assemblies, namespaces and close arguments of the app
  → TypesOf               finds the implementations of a base type, one time for each base
  → AddTypesOf(base)      registers each implementation in IServiceCollection
```

- The scan finds each class that is not abstract, in all assemblies of the scope. Private and nested classes are included.
- The namespaces do not limit the scan. They tell other code which types are types of the app: `scope.InNamespaces(type)`.
- If an assembly has a type that does not load, the scan continues with the other types.

## Folders

| Folder | Contains | Subfolders |
|---|---|---|
| `Scan/` | The type scope and the scan: `TypeScope`, `TypesOf`, `LoadedTypes` | `Implementations/`: the types that the scan finds |
| `Generics/` | Reads and closes generic types: `ClosedBase`, `OpenGenerics`, `AutoCloseAttribute` | None |

The root folder has `AddTypeScan` and `AddTypesOf`, the setup methods for `IServiceCollection`.

## Start

```csharp
namespace Shop;

public interface IRule;

public sealed class MaxCount: IRule;

public sealed class NoGifts: IRule;
```

```csharp
services.AddTypeScan(new TypeScope([typeof(IRule).Assembly], ["Shop"], []));
services.AddTypesOf<IRule>();
```

```csharp
IEnumerable<IRule> rules = provider.GetServices<IRule>(); // MaxCount, NoGifts
```

Call `AddTypeScan` one time, before `AddTypesOf`. If not, the call throws an error. If the app uses `ABox.Composition`, the composition root calls `AddTypeScan`.

## Features

### Register all implementations of a base

The base is a class or an interface. The default lifetime is `Scoped`.

```csharp
services.AddTypesOf<IRule>(ServiceLifetime.Singleton);
```

- Each implementation is also a service of its own type. `IRule` and `MaxCount` give the same `MaxCount` object in one scope.
- A second call for the same base has no effect.

### Register a generic base

Each implementation is registered for its closed base.

```csharp
public interface IPrice<T>;

public sealed class BookPrice: IPrice<Book>;
```

```csharp
services.AddTypesOf(typeof(IPrice<>));

IPrice<Book> price = provider.GetRequiredService<IPrice<Book>>(); // BookPrice
```

### Close open generic implementations

The third parameter of `TypeScope` has the close arguments. The scan closes each open implementation with each argument that meets its constraints.

```csharp
public sealed class Book: IProduct;

public sealed class Store<T>: IStore<T> where T: IProduct;
```

```csharp
services.AddTypeScan(new TypeScope([typeof(Book).Assembly], ["Shop"], [typeof(Book)]));
services.AddTypesOf(typeof(IStore<>));

IStore<Book> store = provider.GetRequiredService<IStore<Book>>(); // Store<Book>
```

To close over a type of the app, mark it with `[AutoClose]`. The scan then uses it as a close argument, and the scope does not name it.

```csharp
[AutoClose]
public interface IProduct;

public sealed class Book: IProduct; // closes Store<T>
```

- The mark is on a class, a struct, a base class or an interface. Each concrete type below it is a close argument.
- For a type that you cannot mark, use the assembly: `[assembly: AutoClose(typeof(int))]`.
- The assembly of the mark must be in the scope.

### Find types without services

```csharp
TypesOf types = new(scope);

foreach(ServiceImplementation found in types.Of(typeof(IPrice<>)))
{
    Console.WriteLine($"{found.Service} → {found.Implementation}"); // IPrice<Book> → BookPrice
}

IReadOnlyList<Type> all = types.Declared; // each class that is not abstract and not open
```

### Read and close generic types

`ClosedBase` finds the closed form of a generic base. `OpenGenerics` closes a definition and explains a failure.

```csharp
ClosedBase.InterfaceOf(typeof(BookPrice), typeof(IPrice<>));       // IPrice<Book>

OpenGenerics.Close(typeof(Store<>), [typeof(Book)]);               // Store<Book>
OpenGenerics.Close(typeof(Store<>), [typeof(string)]);             // null
OpenGenerics.Unmet(typeof(Store<>), [typeof(string)]);             // "String does not meet the constraints of T: IProduct"
OpenGenerics.Unify(typeof(Store<>), typeof(IStore<Book>));         // Store<Book>
OpenGenerics.NameOf(typeof(Store<>));                              // "Shop.Store<T>"
```

| `ClosedBase` method | Looks in |
|---|---|
| `Of` | The base classes |
| `OfSelfOrBase` | The type and its base classes |
| `InterfaceOf` | The interfaces |
