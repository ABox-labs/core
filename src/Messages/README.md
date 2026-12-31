# ABox.Messages

`ABox.Messages` sends a typed message to its handlers in one process. Validators and hooks run around the handlers, and the sender gets an `Envelope`. The library also has a catalog of all messages of the app.

## How it works

```text
bus.Send(message)
  → the message goes into an envelope
  → the router finds the handlers and their pipelines
  → each pipeline runs: validators → before hooks → handlers → after hooks
  → the sender gets an Envelope: the value, an Error or an Exception
```

- The type scan (`ABox.Types`) finds the handlers, validators and hooks. You do not register them.
- A message with a response has one responder. All other handlers of the message are reactions.
- If no pipeline of the app takes a handler, the default pipeline runs it, after the pipelines of the app.
- Each scope has its own bus, pipelines and runners. A send reaches only the handlers of its scope.

## Folders

Each folder is one concept. The base types are in the folder, and the details are in its subfolders.

| Folder | Contains | Subfolders |
|---|---|---|
| `Messages/` | The kinds of message, their key and effect | None |
| `Envelopes/` | One message on its way: state, stage, services | `Results/`: `Result`, `Error` |
| `Behaviours/` | The base of the code in a pipeline | `Hooks/`, `Validators/` |
| `Handlers/` | The code that does the work | `Lookup/`: finds the handlers of a message |
| `Pipelines/` | Runs the behaviours for one message type | `Filters/`, `Stages/` |
| `Bus/` | Sends a message on its route | `Routes/`, `Scopes/` |
| `Catalog/` | The list of all messages | None |

The root folder has `MessagesInstaller` and the pipeline methods for `IServiceCollection`.

## Start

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

An app that uses `ABox.Composition` needs no setup. `Detect()` finds `MessagesInstaller`, which adds all services of the library:

```csharp
await using OwnedScope root = new CompositionRoot()
    .Detect()
    .Build(new MicrosoftBridge());
```

A host that does not use the root adds the type scan and the installer:

```csharp
services.AddTypeScan(new TypeScope([typeof(Buy).Assembly], ["Shop"], []));
services.Install<MessagesInstaller>();
```

```csharp
Envelope<Receipt> receipt = await bus.Send(new Buy(3));
```

Get `IBus` from a dependency injection scope.

## Features

### Two kinds of message

A caller outside the app can send a `Command`. A `Message` stays in the app, and its response is optional.

```csharp
public sealed record StockChanged(int Count): Message;

public sealed record CountStock: Message<int>;
```

A type that cannot use these base records implements `IMessage` or `ICommand`.

### Effect

Hosts and mappers use the effect of a message. Override it if the default is not correct.

```csharp
public sealed record ListStock: Command<int>
{
    public override Effect Effect => Effect.Read;
}
```

- The default effect is `Write`.
- It must be a fixed value. If it depends on the data of the message, the catalog throws an error.
- A message cannot have its own data with the name `Effect`. The JSON of a message contains the effect.

### Keys

The service `MessageKeys` makes the key of each message from its type. A message does not contain its key.

The default key is `group/name`, for example `shop/buy` for `Shop.Buy`. The group is the last part of the namespace. The name has no `Command` or `Message` at its end.

To change the key of one message, use `[MessageKey]`:

```csharp
[MessageKey("stock/list")]
public sealed record ListStock: Command<int>;
```

To change the keys of the full app, derive from `MessageKeys` and register it in an installer:

```csharp
public sealed class FeatureKeys: MessageKeys
{
    protected override string KeyOf(Type message)
    {
        return message.Namespace?.Split('.') is [_, "Features", var feature, ..]
            ? $"{KebabCase.Of(feature)}/{NameOf(message)}"
            : base.KeyOf(message);
    }
}

services.AddSingleton<MessageKeys, FeatureKeys>();
```

- `Shop.Features.Tasks.Slices.Create.CreateCommand` now has the key `tasks/create`, not `create/create`.
- `[MessageKey]` is stronger than the service. A derived message does not inherit it.
- The service makes the key of each message type one time.
- If more than one `MessageKeys` is registered, the app uses the last one.

`MessageKeys.Of` gives the key of a message:

```csharp
string key = keys.Of(typeof(Buy));
```

### Message catalog

`MessageCatalog` is a service. Each entry has the key, the effect, the message type, the response type and `HasHandler`.

```csharp
IEnumerable<MessageEntry> commands = catalog.Of<ICommand>();
Result<MessageEntry> entry = catalog.Find("shop/buy");
```

If two messages have the same key, the catalog throws an error.

### Results and errors

A handler returns a value or an `Error`. The conversion to `Result` is automatic.

```csharp
public sealed class CountStockHandler: Handler<CountStock, int>
{
    public override Task<Result<int>> HandleAsync(IEnvelope<CountStock> envelope)
    {
        return Task.FromResult<Result<int>>(new Error("stock.closed", "The stock is closed."));
    }
}
```

`Send` gives an `Envelope<T>`. It is a union of the value, an `Error` and an `Exception`. With C# 15, a `switch` reads the three cases, and the compiler gives a warning if one is missing:

```csharp
string text = await bus.Send(new CountStock()) switch
{
    int count => $"{count} in stock",
    Error error => error.Message,
    Exception exception => $"Failed: {exception.Message}",
};
```

- If a handler, a validator, a hook or a runner throws, the send does not throw. It gives the exception.
- A canceled send throws `OperationCanceledException`.
- The send also throws if the code is wrong: a null message, a type that is not a message, or two responders for one message.
- `Source` has the data of the run, for example its state and `HandlerExceptions`.
- A message with no response gives an `Envelope<Unit>`.
- If the value can be null, add a `null` arm to the `switch`.
- With an older C# version, read `IsSuccess`, `Value`, `Error` and `Exception`.

### Validators and hooks

A validator can reject the message. A before hook can also change it, and an after hook reads the result.

```csharp
public sealed class CountCheck: Validator<Buy>
{
    public override Error? Validate(IEnvelope<Buy> envelope)
    {
        return envelope.Message.Count > 0 ? null : new Error("buy.count", "Buy one or more.");
    }
}

public sealed class LimitCount: BeforeHook<Buy>
{
    public override Task<Buy> BeforeAsync(IEnvelope<Buy> envelope)
    {
        return Task.FromResult(envelope.Message with { Count = Math.Min(envelope.Message.Count, 5) });
    }
}

public sealed class LogEachMessage(MessageKeys keys): AfterHook<IMessage>
{
    public override TriggerScope? Scope => TriggerScope.EachMessage;

    public override Task AfterAsync(IEnvelope<IMessage> envelope, IMessageResult outcome)
    {
        Console.WriteLine($"{keys.Of(envelope.Message.GetType())}: {outcome.IsSuccess}");
        return Task.CompletedTask;
    }
}
```

- The type parameter selects the messages. `IMessage` selects all of them.
- `Scope` says how frequently the code runs: for each handler, each pipeline or each message. The default is each handler.
- `Priority` sets the order. The highest runs first.

### Pipelines

Add a pipeline to give one type of message its own rules.

```csharp
services.AddPipeline(new PipelineBuilder(typeof(ICommand<>)).StopOnThrow(ThrowStop.Message));
```

| Method | Effect |
|---|---|
| `Where`, `Filter` | Select the behaviours or messages of the pipeline |
| `Handlers` | Lists the handlers that the pipeline takes |
| `Scope` | Sets the default `Scope` of the validators and hooks |
| `StopOnThrow` | Sets what an exception in a handler stops |
| `SetPriority` | Sets the order between pipelines |
| `Runner` | Sets the code that starts the run |
| `FromOriginal` | Starts from the message before the hooks |

`AddDefaultPipeline` replaces the default pipeline, and `WithoutDefaultPipeline` removes it. If the default pipeline is removed, each handler of a message needs a pipeline. If one has none, the send gives the error `message.no_handler` and runs no handler.

### Runners

A runner starts the run of a pipeline, for example through a queue. Each scope makes its own runner at the first send, so the constructor can use scoped services. If the runner needs `Dispose`, register it as a scoped service.

```csharp
public sealed class OneAtATime: IRunner, IDisposable
{
    private readonly SemaphoreSlim gate = new(1);

    public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        await gate.WaitAsync();
        try
        {
            await run(envelope);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        gate.Dispose();
    }
}

services.AddScoped<OneAtATime>();
services.AddPipeline(new PipelineBuilder<Buy>().Runner<OneAtATime>());
```
