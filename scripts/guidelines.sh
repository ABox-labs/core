#!/usr/bin/env bash
# Compares the base files of a repository with this one, or copies them there. See docs/guidelines.md.
# Usage: scripts/guidelines.sh check|copy <folder of the repository>
set -euo pipefail

files=(.editorconfig docs/agents.md docs/code.md)
core=$(cd "$(dirname "$0")/.." && pwd)
command=${1:-}
folder=${2:-}
if [[ "$command" != check && "$command" != copy ]] || [ ! -d "$folder" ]; then
  echo "Usage: scripts/guidelines.sh check|copy <folder of the repository>" >&2
  exit 2
fi

different=0
for file in "${files[@]}"; do
  if [ "$command" = copy ]; then
    mkdir -p "$(dirname "$folder/$file")"
    cp "$core/$file" "$folder/$file"
  elif ! diff --strip-trailing-cr -u "$folder/$file" "$core/$file"; then
    different=1
  fi
done

if [ "$different" = 1 ]; then
  echo "The base files differ from ABox-labs/core. Change a rule only there, then run: scripts/guidelines.sh copy <folder>" >&2
  exit 1
fi
