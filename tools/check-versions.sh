#!/usr/bin/env bash
# Verifies that, for every mod, <Version> in the .csproj equals versionNumber in thunderstore.toml.
# Run from anywhere:  tools/check-versions.sh
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
status=0

for toml in "$root"/mods/*/thunderstore.toml; do
  [ -e "$toml" ] || continue
  dir="$(dirname "$toml")"
  name="$(basename "$dir")"
  csproj="$dir/$name.csproj"

  csproj_version="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$csproj" | head -n1)"
  toml_version="$(sed -n 's/^versionNumber *= *"\([^"]*\)".*/\1/p' "$toml" | head -n1)"

  if [ -z "$csproj_version" ] || [ "$csproj_version" != "$toml_version" ]; then
    echo "::error::$name: csproj version '$csproj_version' != thunderstore.toml version '$toml_version'"
    status=1
  else
    echo "$name: $csproj_version OK"
  fi
done

exit $status
