# Release

This document says how the packages get a version and reach nuget.org. Read it before you change a version or `.github/workflows/publish.yml`.

- All packages have one version. `Version` in `src/Directory.Build.props` is its base.
- A merge to `main` that can change a package publishes the next preview: `<Version>-preview.<n>`. The `paths` of the workflow give the files. A change of documents publishes nothing.
- To publish a version by hand, push a tag `v<version>`.
