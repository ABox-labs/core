# Guidelines of all repositories

This document says which rules all ABox repositories share, and how to change them. Read it before you change a base file.

## Base files

A base file is the same in each repository. This repository is its home, and the others have a copy.

| File | Content |
|---|---|
| `.editorconfig` | The format and style rules |
| `docs/code.md` | The C# rules, the library folders, the reuse and the platform use |
| `docs/agents.md` | How to write `AGENTS.md` and the documents |

`scripts/guidelines.sh` holds the list. Each other document describes only its own repository.

## Change a rule

1. Change the base file here.
2. In each other repository, copy the base files in its next normal PR: `../core/scripts/guidelines.sh copy .`
3. In the same PR, correct the code that breaks the rule.

Do not open a PR only to copy the base files. The copies can differ until then. To see the difference, run `scripts/guidelines.sh check <folder>`.

## Exceptions

- **Format or style:** put an `.editorconfig` in the subfolder, with a comment that gives the reason. Do not set `root` in it.
- **C# rule:** put it in `docs/architecture.md` of the repository, with the reason.

If two repositories need the same exception, change the base file.
