# Release

This document says how the packages get a version and reach nuget.org. Read it before you change a version or `.github/workflows/publish.yml`.

- All packages have one version. `Version` in `src/Directory.Build.props` is its base.
- Each merge to `main` publishes the next preview: `<Version>-preview.<n>`.
- To publish a version by hand, push a tag `v<version>`.
