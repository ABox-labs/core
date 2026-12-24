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
| Close argument | A type that the scan puts in an open generic type |

## Composition

| Term | Meaning |
|---|---|
| Installer | The entry of a module, a package or an app: it registers the services |
| Composition root | The place where an app detects its installers, selects its container and builds it |
| Bridge | The connection from the composition root to one container |
| Child scope | A scope that can replace services only for itself and the scopes below it |

## Messages

| Term | Meaning |
|---|---|
| Message | The typed input of a handler |
| Command | A message that a caller outside the app can send |
| Handler | A class that does the work of a message |
| Responder | A handler that returns the response of the message |
| Reaction | A handler that returns no response |
| Envelope | One message on its way: its state, stage, services and result |
| Bus | Finds the pipelines of a message and runs them |
| Pipeline | The handlers, validators and hooks that run for one message type |
| Validator | Code that can reject a message before the hooks |
| Hook | Code that runs before or after the handlers |
| Behaviour | A handler, a validator or a hook |

## Serialization

| Term | Meaning |
|---|---|
| Key | The text name of a type: `group/name` or `name` |
| Converter | Finds a type by its key and binds its values |
| Format | Reads and writes the content, for example JSON |
| Base file | A file with rules that is the same in all ABox repositories. This repository is its home |
