# Vocabulary

This document gives the one term for each concept of the core libraries. Read it before you name a type, a project or a folder, and before you write a document.

## Rules

- Use one term for each concept, in code and in documents.
- If a concept has no term here, add the term before you use it.
- If you change a term, change it in the code and the documents in the same PR.

## Type scan

| Term | Meaning |
|---|---|
| Type scope | The assemblies and namespaces of an app, and the types that close open generics |
| Type scan | The search of a type scope for the implementations of a base type |
| Generics | The generic types: to read them, and to close them with arguments |
| Close argument | A type that the scan puts in an open generic type. The scope names it, or `[AutoClose]` marks it |

## Composition

| Term | Meaning |
|---|---|
| Installer | The entry of a module, a package or an app: it registers the services |
| Composition root | The place where an app detects its installers and builds its container |
| Bridge | The connection from the composition root to one container |
| Child scope | A scope below the root or another scope, with its own scoped services |

## Messages

| Term | Meaning |
|---|---|
| Message | The typed input of a handler |
| Command | A message that a caller outside the app can send |
| Key | The text name of a message or another type: `group/name` |
| Key service | `MessageKeys`, which makes the key of each message from its type or its `[MessageKey]` |
| Effect | What a message does to the data: read, write or delete |
| Catalog | The list of all messages of an app, with their keys and effects |
| Handler | A class that does the work of a message |
| Responder | A handler that returns the response of the message |
| Reaction | A handler that returns no response |
| Envelope | One message on its way: its state, stage, services and result |
| Send | To give a message to the bus. Do not use "publish" for a message |
| Bus | Sends a message on its route |
| Route | The pipelines of one message, in their order. Each pipeline is one step |
| Pipeline | The handlers, validators and hooks that run for one message type |
| Runner | Code that starts the run of a pipeline |
| Stage | A part of a pipeline run: validate, before hooks, handle, after hooks |
| Validator | Code that can reject a message before the hooks |
| Hook | Code that runs before or after the handlers |
| Behaviour | A handler, a validator or a hook |

## Profiler

| Term | Meaning |
|---|---|
| Profiler | The native library that .NET calls at the start and the end of each measured method |
| Runner | The command that starts an app with the profiler. In `ABox.Messages`, a runner is a different concept |
| Entry point | A public method of a public type, or a method that implements an interface or overrides a base method |
| Path | A method and all its callers |
| Call tree | All paths of an app, with the totals of each path |
| Own time | The time of a call without the measured methods that it calls |
| Listener | Decides if the profiler accepts an event of .NET |
| Metric | Calculates and keeps a value for each path |
| Reporter | Reads metrics and adds a section to the report |
| Part | A listener, a metric or a reporter |
| Feed | The active listeners and metrics of one kind of event |
| Wait | The time in which an `async` call does not run, because it waits for a task |
| Continuation | The code of an `async` call that runs after a wait |
| Outlier | A call that takes much more time than the average of its path |
| Hook | In the profiler: the code that .NET runs at the start or the end of a method |

## Serialization

| Term | Meaning |
|---|---|
| Converter | Finds a type by its key and binds its values |
| Format | Reads and writes the content, for example JSON |
| Base file | A file with rules that is the same in all ABox repositories. `ABox-labs/template` is its home |
