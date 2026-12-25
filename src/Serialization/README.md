# ABox.Serialization

`ABox.Serialization` makes an object from a key and a content, for example `shop/square` and `{ "side": 2 }`. The caller knows only a base type, and the key selects the type. A failure is an `Error` in a `Result`, not an exception.

## How it works

```text
serializer.FromJson<IShape>(new Serialized("shop/square", content))
  → the converter of IShape finds the type for the key
  → the format reads the content into JSON values
  → the converter binds the values to the type
  → the caller gets a Result<IShape>
```

- The type scan (`ABox.Types`) gives the types that a key can select.
- If the requested type is not abstract, it needs no key.
- A converter controls the steps for one type and all types below it. The most specific converter wins.

## Folders

| Folder | Contains | Subfolders |
|---|---|---|
| `Converters/` | `ISerializer`, the converters, and the input of one call | `Json/`: the JSON format and the state format |
| `Keys/` | The keys of types that are not messages, and the errors | None |

The root folder has `SerializationInstaller`, the setup method `AddSerializer`, and the short methods `FromJson`, `ToJson`, `FromState` and `ToState`.

## Start

```csharp
namespace Shop;

public interface IShape;

public sealed record Square(int Side): IShape;
```

An app that uses `ABox.Composition` needs no setup. `Detect()` finds `SerializationInstaller`, which adds the serializer. Without `ABox.Composition`, add it to the services:

```csharp
TypeScope scope = new([typeof(IShape).Assembly], ["Shop"], []);
services.AddTypeScan(scope);
services.AddBus();
services.AddSerializer(new TypesOf(scope));
```

```csharp
Result<IShape> shape = serializer.FromJson<IShape>(new Serialized("shop/square", """{ "side": 2 }"""));
```

`AddBus` comes from `ABox.Messages`. The serializer needs its message catalog.

## Features

### Bind text values

The JSON reader accepts numbers, `true` and `false` as text, and the names of an enum. Property names can have any case.

```csharp
public sealed record Order(int Count, Size Size = Size.Small);
```

```csharp
serializer.FromJson<Order>("""{ "count": "2", "size": "large" }""");
// Order { Count = 2, Size = Large }

serializer.FromJson<Order>("""{ "size": "large" }""");
// Error value.not_valid: Order needs the value 'Count'.
```

A constructor parameter with no default value is required.

### Keys

A type has two keys: `group/name` and `name`. The case of a key has no effect. These rules are for a type that is not a message:

| Part | Default | Override |
|---|---|---|
| Group | Last part of the scope namespace | Static `Group` property |
| Name | Type name, in kebab case | Static `Name` property |

The default name has no base name at its end: for the base `IShape`, `RoundShape` becomes `round`. If no scope namespace contains the type, the group comes from the namespace of the type.

```csharp
public sealed record Circle(int Radius): IShape
{
    public static string Group => "geometry";

    public static string Name => "round";
}
```

```csharp
serializer.FromJson<IShape>(new Serialized("geometry/round", """{ "radius": 2 }"""));
// Circle { Radius = 2 }
```

### Messages

A message uses the key of the message catalog, and the last part of that key. To change it, override `Key` in the message. The static `Group` and `Name` have no effect. The [README of ABox.Messages](https://github.com/ABox-labs/core/blob/main/src/Messages/README.md) gives the key rules.

A key finds only the messages that have a handler.

```csharp
Result<ICommand> command = serializer.FromJson<ICommand>(new Serialized("shop/buy", """{ "count": 3 }"""));
```

### Find a type and limit the choice

`Find` gives only the type. The `accepts` filter limits the types, also in `FromJson`. If one type remains, the key can be `null`.

```csharp
Result<Type> type = serializer.Find<IShape>("square"); // Square

Result<Type> other = serializer.Find<IShape>(null, accepts: type => type != typeof(Square)); // Circle
```

### Write

```csharp
string json = serializer.ToJson(new Order(2, Size.Large));
```

```json
{
  "count": 2,
  "size": "Large"
}
```

The output has no properties with the value `null`, and ends with a line feed.

### Save and read an object again

`JsonFormat` is for input from outside the app, so it does not set a private setter. To save an object and read the same object again, use `ToState` and `FromState`. They use `StateFormat`:

```csharp
public sealed class Invoice
{
    private Invoice()
    {
    }

    public int Id { get; private set; }

    public static Invoice Create(int id)
    {
        return new Invoice { Id = id };
    }
}
```

```csharp
string text = serializer.ToState(Invoice.Create(7));

Result<Invoice> invoice = serializer.FromState<Invoice>(text); // Id = 7
```

- The text has each property with a setter, also a private one, and each `{ get; }` property. It has the `null` values. It does not have computed properties.
- The type needs one public constructor, or a constructor with no parameters, which can be private.
- If the text has no value for a property, the property keeps its default value. Thus a type can get a new property.
- If the text cannot hold the full object, `ToState` and `FromState` throw an `InvalidDataException` that gives the reason. One example is a field that no property covers.
- To leave out a value, use `[JsonIgnore]` on the property, or `[NonSerialized]` on the field.

### Converter for one type

Derive from `Converter<T>` and override one step. The type scan finds the converter, so you do not register it.

```csharp
public sealed class MoneyConverter: Converter<Money>
{
    protected override Result<JsonNode> GetValues(Type type, SerializerContext context)
    {
        string[] parts = ((string)context.Content!).Split(' ');
        return new JsonObject
        {
            ["amount"] = decimal.Parse(parts[0], CultureInfo.InvariantCulture),
            ["currency"] = parts[1],
        };
    }
}
```

```csharp
serializer.FromJson<Money>("12.50 EUR"); // Money { Amount = 12.50, Currency = EUR }
```

| Step | Purpose |
|---|---|
| `GetType` | Selects the type |
| `Candidates` | Lists the types that a key can select |
| `KeysOf` | Gives the keys of one type |
| `GetValues` | Reads the content into JSON values |
| `Bind` | Makes the object from the values |

A converter applies to the type of the call. It does not apply to a property of that type.

### Your own format

Implement `IFormat`. The type scan also finds the formats.

```csharp
public sealed class QueryFormat: IFormat
{
    private static readonly JsonFormat json = new();

    public JsonSerializerOptions ReadOptions => json.ReadOptions;

    public JsonSerializerOptions WriteOptions => json.WriteOptions;

    public JsonNode Read(object? content)
    {
        JsonObject values = new();
        foreach(string pair in ((string)content!).Split('&'))
        {
            string[] parts = pair.Split('=');
            values[parts[0]] = parts[1];
        }
        return values;
    }

    public object Write(JsonNode? node)
    {
        return string.Join("&", node!.AsObject().Select(pair => $"{pair.Key}={pair.Value}"));
    }
}
```

```csharp
serializer.From<Order, QueryFormat>("count=2&size=large"); // Order { Count = 2, Size = Large }
serializer.To<Order, QueryFormat>(new Order(2, Size.Large)); // "count=2&size=Large"
```

To change the JSON options, register your own `JsonFormat`. The last registration wins:

```csharp
services.AddSingleton<IFormat>(new JsonFormat(readOptions: options));
```

### Errors

| Code | Cause |
|---|---|
| `<base>.not_found` | No type has the key |
| `<base>.ambiguous` | Two types have the key |
| `value.not_valid` | The content or a value is not correct |

`<base>` is the name of the base type, for example `shape.not_found` for `IShape`.
