# Architecture

This document says how the projects reference each other, what each library can use, and where code goes. Read it before you add a project, a reference or a package version.

## References

- `Serialization` references `Messages`, and `Messages` references `TypeScan`. A reference never goes in the other direction.
- A library never references AppHost, VSA, Umpire or an app. They use the libraries.

## Target and package versions

- A library has one target: `netstandard2.0`. Unity needs it.
- In the `netstandard2.0` group of `Directory.Packages.props`, keep each version at 8.0 or lower. Unity 6 ships 8.0, and a higher version does not compile there.
- Put a type that `netstandard2.0` does not have in `src/Polyfills/`, as `internal`. Each library compiles that folder.

## Folders

| Path | Content |
|---|---|
| `src/<Name>/` | One library, project `ABox.<Name>.csproj` |
| `src/<Name>/README.md` | How the library works, its folders and its features. The package contains it |
| `src/Directory.Build.props` | Target, version and package data of all libraries |
| `src/Polyfills/` | Types that `netstandard2.0` does not have |
| `tests/<Name>.Tests/` | The tests of one library |
| `tests/Fixtures/` | Assemblies that the scan tests read |
| `tests/Packages/` | An app that uses only the packages |
| `scripts/` | `guidelines.sh`: compares and copies the base files |
| `docs/` | The guides |

## Concepts of `ABox.Messages`

Each folder of `src/Messages/` is one concept. It uses only the concepts in the second column.

| Folder | Uses |
|---|---|
| `Messages/` | None |
| `Envelopes/` | `Messages` |
| `Behaviours/` | `Messages`, `Envelopes` |
| `Handlers/` | `Messages`, `Envelopes`, `Behaviours` |
| `Pipelines/` | `Messages`, `Envelopes`, `Behaviours`, `Handlers` |
| `Catalog/` | `Messages`, `Envelopes`, `Handlers` |
| `Bus/` | All others |

## Build output

- Build output, packages and test results go to `artifacts/`. Generated code goes to `obj/`.
- Git ignores both. Never commit a generated file.
