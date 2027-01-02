# Architecture

This document says how the projects reference each other, what each library can use, and where code goes. Read it before you add a project, a reference or a package version.

## References

- `Serialization` references `Messages`, `Composition` and `Types`. `Messages` references `Composition` and `Types`. A reference never goes in the other direction.
- `Composition` references `Types`, and the root registers the type scan. So `Types` has no installer.
- A library that needs setup has one installer in its root folder, so `Detect()` finds it. Its reference to `Composition` has `PrivateAssets="none"`, so each app gets the generator.
- An installer registers all services of its library on `IServiceCollection`. Do not make a wrapper for `IServiceCollection`, or a method such as `AddBus` that does the work of the installer.
- `Composition` references no container. Each container has its own bridge project in `src/Composition/Bridges/`.
- A library never references AppHost, VSA, Umpire or an app. They use the libraries.

## Tools

- A tool in `tools/` is not a package, and no library references it. Its target is the one of the repository, not `netstandard2.0`.
- The profiler has its own solution, `tools/Profiler/ABox.Profiler.slnx`, because its build needs the C++ tools. So the build of the libraries does not need them.
- The profiler has the folders of a VSA app: `Features/` and `Kernel/`. It does not reference `ABox.Vsa`, because `ABox.Vsa` uses the libraries of this repository. A feature uses the kernel, and the kernel never uses a feature.
- The workflow `profiler.yml` tests the profiler on Linux and Windows when its files change.

## Target and package versions

- A library has one target: `netstandard2.0`. Unity needs it.
- In the `netstandard2.0` group of `Directory.Packages.props`, keep each version at 8.0 or lower. Unity 6 ships 8.0, and a higher version does not compile there.
- Put a type that `netstandard2.0` does not have in `src/Polyfills/`, as `internal`. Each library compiles that folder.

## Add a container

1. Make the project `src/Composition/Bridges/<Container>/`. Its target must be `netstandard2.0`, so select a version of the container that has it.
2. Reference `Core` with `PrivateAssets="none"`. If not, an app with only the bridge does not get the generator.
3. Derive from `ContainerBridge`. A bridge only calls the container: do not write container logic in it. If the container can replace services in a child scope, also override `CreateChild`.
4. Add the bridge to the fixtures of `ContainerTests`, so all container tests run on it. If it overrides `CreateChild`, add tests for it to `ReplacementTests`.
5. Write the `README.md` of the project.

## Folders

| Path | Content |
|---|---|
| `src/<Name>/` | One library, project `ABox.<Name>.csproj` |
| `src/<Name>/README.md` | How the library works, its folders and its features. The package contains it |
| `src/Composition/Core/` | The library `ABox.Composition`, with one folder for each concept |
| `src/Composition/Bridges/<Container>/` | The bridge from `ABox.Composition` to one container |
| `src/Composition/Generators/` | The generator that lists the references with installers. It ships in `ABox.Composition` |
| `src/Directory.Build.props` | Target, version and package data of all libraries |
| `src/Polyfills/` | Types that `netstandard2.0` does not have |
| `tools/Profiler/` | The profiler: a native library, and a runner that starts an app with it. It is not a package |
| `tests/<Name>.Tests/` | The tests of one library |
| `tests/Fixtures/` | Assemblies that the scan tests read |
| `tests/Packages/` | An app that uses only the packages |
| `scripts/` | `version.sh`: calculates the next version. `compatibility.sh`: compares the API with the last release |
| `docs/` | The guides |

## Build output

- Build output, packages and test results go to `artifacts/`. Generated code goes to `obj/`.
- Git ignores both. Never commit a generated file.
