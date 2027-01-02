# Testing

This document says how to write a test and how to run the tests. Read it before you add or change a test, and before you open a PR.

## Where tests go

- Each project of `src/` has one test project: `tests/<Project>.Tests/`, for example `Messages.Tests`.
- `Composition.Tests` also has the tests of the bridges and of the generator, because the same tests run on each container.
- `Profiler.Tests` starts the app `tests/Fixtures/KnownWork/`, which has known counts and times.
- A test helper stays in its test project. If a second test project needs it, ask the owner.
- If a test fixture has open handlers or hooks, put it in its own project in `tests/Fixtures/`. The scan of each test reads the full test assembly.

## Write a test

- Test the public API, with one behavior in each test.
- Name a test as a sentence that gives the behavior and the condition, for example `A_message_with_no_handler_gives_an_error`.
- Choose the first test kind that shows the behavior: in process first, the package check last.
- A small, clean test set is better than a large set with failures.

## Run the tests

- Run the tests of the projects that you changed.
- Before a merge to `dev`, run the full test set one time.
- If you changed a project, a package or the public API, run `tests/Packages/check.sh`.

The full test set is `dotnet test --solution ABox.Core.slnx`.

If you changed the profiler, run `dotnet test --solution tools/Profiler/ABox.Profiler.slnx`.
