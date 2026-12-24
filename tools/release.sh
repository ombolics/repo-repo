#!/usr/bin/env bash
# Release steps for one mod, used by .github/workflows/release.yml (and runnable by hand, without publishing).
#   tools/release.sh version <Mod>     prints the version in thunderstore.toml
#   tools/release.sh published <Mod>   prints true/false: is that version already on Thunderstore?
#   tools/release.sh package <Mod>     builds the plugin and the upload zip into artifacts/thunderstore/
# Set USE_GAMELIBS=true to build without the game installed. Extra `dotnet build` arguments go after the mod name.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
command="${1:?usage: release.sh version|published|package <Mod>}"
mod="${2:?usage: release.sh $command <Mod>}"
shift 2
toml="$root/mods/$mod/thunderstore.toml"
[ -f "$toml" ] || { echo "::error::$mod has no thunderstore.toml" >&2; exit 1; }

field() { sed -n "s/^$1 *= *\"\([^\"]*\)\".*/\1/p" "$toml" | head -n1; }
version="$(field versionNumber)"

case "$command" in
  version)
    echo "$version"
    ;;
  published)
    url="https://thunderstore.io/api/experimental/package/$(field namespace)/$(field name)/$version/"
    # The unique query skips the CDN cache, which keeps answering 404 for a while after a version has been uploaded.
    code="$(curl -sS -o /dev/null -w '%{http_code}' --retry 3 "$url?nocache=$(date +%s)$RANDOM")"
    case "$code" in
      200) echo true ;;
      404) echo false ;;
      *) echo "::error::Thunderstore answered HTTP $code for $url" >&2; exit 1 ;;
    esac
    ;;
  package)
    build=(dotnet build "$root/mods/$mod" --configuration Release "$@")
    [ "${USE_GAMELIBS:-}" = "true" ] && build+=(-p:UseGameLibs=true)
    "${build[@]}"

    # A missing file must stop the release: an uploaded version can never be changed.
    missing=0
    while IFS= read -r source; do
      path="$root/mods/$mod/${source#./}"
      if [ ! -e "$path" ] || { [ -d "$path" ] && [ -z "$(ls -A "$path")" ]; }; then
        echo "::error::$mod: '$source' from thunderstore.toml is missing" >&2
        missing=1
      fi
    done < <(sed -n 's/^source *= *"\([^"]*\)".*/\1/p' "$toml")
    [ "$missing" -eq 0 ] || exit 1

    tcli build --config-path "$toml" --package-version "$version"
    ;;
  *)
    echo "unknown command: $command" >&2
    exit 1
    ;;
esac
