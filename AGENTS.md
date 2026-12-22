# ABox core libraries

Read `README.md` for the packages, the build and the tests.

## Rules

- Do not reference AppHost, VSA or an app from a library. They use these libraries.
- Keep the dependency direction: `Serialization` → `Messages` → `TypeScan`.
- Keep `netstandard2.0` as the only target of a library. Unity needs it.
- Do not increase the versions of the `netstandard2.0` group in `Directory.Packages.props` above 8.0. Unity 6 ships 8.0.
- Put types that `netstandard2.0` does not have in `src/Polyfills/`, as `internal`.
- Put a test fixture that has open handlers or hooks in its own project in `tests/Fixtures/`. The scan of each test reads the full test assembly.

## Layout

| Path | Content |
|---|---|
| `src/<Name>/` | One library, project `ABox.<Name>.csproj` |
| `src/Directory.Build.props` | Target, version and package data of all libraries |
| `tests/<Name>.Tests/` | NUnit tests of one library |
| `tests/Fixtures/` | Assemblies that the scan tests read |
| `tests/Packages/` | An app that uses only the packages |
| `.github/workflows/` | `ci.yml` for pull requests, `publish.yml` for `main` and version tags |

## Version

`Version` in `src/Directory.Build.props` is the base of the previews (`<Version>-preview.<n>`). To publish a version by hand, push a tag `v<version>`.
