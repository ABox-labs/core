# Guidelines of all repositories

This document says which rules all ABox repositories share, and how to change them. Read it before you change a base file, or when the job `guidelines` fails in a repository.

## Base files

A base file is the same in each repository. This repository is its home, and the others have a copy.

| File | Content |
|---|---|
| `.editorconfig` | The format and style rules |
| `docs/code.md` | The C# rules, the reuse and the platform use |
| `docs/agents.md` | How to write `AGENTS.md` and the documents |

`scripts/guidelines.sh` holds the list. Each other document describes only its own repository.

## Change a rule

1. Change the base file here, in its own PR, and merge it.
2. In each other repository, copy the base files: `../core/scripts/guidelines.sh copy .`
3. Correct the code that breaks the rule, and open a PR.

The job `guidelines` in the CI of each repository compares its copies with `main` of this repository. After step 1, it fails in each repository until step 3.

## Exceptions

- **Format or style:** put an `.editorconfig` in the subfolder, with a comment that gives the reason. Do not set `root` in it.
- **C# rule:** put it in `docs/architecture.md` of the repository, with the reason.

If two repositories need the same exception, change the base file.
