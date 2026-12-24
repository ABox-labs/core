#!/usr/bin/env bash
# Packs the libraries into artifacts/feed, then restores and runs a small app that uses only these packages.
# Usage: tests/Packages/check.sh [version]
set -euo pipefail

root=$(cd "$(dirname "$0")/../.." && pwd)
version=${1:-0.0.0-check}
feed="$root/artifacts/feed"
app=$(mktemp -d)
trap 'rm -rf "$app"' EXIT

rm -rf "$feed"
find "$root/src" -name "*.csproj" | sort | while read -r project; do
  dotnet pack "$project" -c Release -o "$feed" -p:Version="$version" < /dev/null
done

# The app runs outside the repository, so no build file of the repository applies to it.
# It has its own package folder, so a package from an earlier run is never used.
cp "$root/tests/Packages/Program.cs" "$root/tests/Packages/Packages.csproj" "$app"
cd "$app"
cat > nuget.config <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="core" value="$feed" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="core"><package pattern="ABox.*" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
NUGET_PACKAGES="$app/packages" dotnet run -p:CoreVersion="$version"
