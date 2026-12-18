#!/usr/bin/env bash
# Scaffolds a new mod from the ExampleMod template.
#   tools/new-mod.sh <ModName> [--author <ThunderstoreTeam>]
# Creates mods/<ModName>, mods/<ModName>.Core, tests/<ModName>.Core.Tests, registers them in
# RepoMods.sln and RepoMods.Core.slnf. Needs: bash, perl, dotnet SDK. See docs/architecture.md.
set -euo pipefail

usage() { echo "usage: tools/new-mod.sh <ModName> [--author <ThunderstoreTeam>]" >&2; exit 2; }

name="${1:-}"; [ -n "$name" ] || usage
shift
author="ombolics"
while [ $# -gt 0 ]; do
  case "$1" in
    --author) author="${2:-}"; [ -n "$author" ] || usage; shift 2 ;;
    *) usage ;;
  esac
done

if ! [[ "$name" =~ ^[A-Z][A-Za-z0-9]*$ ]]; then
  echo "error: ModName must be PascalCase letters/digits (e.g. VoiceSwap)" >&2; exit 2
fi
[ "$name" != "ExampleMod" ] || { echo "error: ExampleMod is the template" >&2; exit 2; }
command -v perl >/dev/null || { echo "error: perl is required" >&2; exit 1; }
command -v dotnet >/dev/null || { echo "error: dotnet SDK is required" >&2; exit 1; }

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

for d in "mods/$name" "mods/$name.Core" "tests/$name.Core.Tests"; do
  [ ! -e "$d" ] || { echo "error: $d already exists" >&2; exit 1; }
done

copy_clean() { # src dst : copy without build output
  mkdir -p "$2"
  (cd "$1" && tar cf - --exclude=bin --exclude=obj .) | (cd "$2" && tar xf -)
}
copy_clean mods/ExampleMod "mods/$name"
copy_clean mods/ExampleMod.Core "mods/$name.Core"
copy_clean tests/ExampleMod.Core.Tests "tests/$name.Core.Tests"

# Rename files (deepest first), then rewrite contents.
find "mods/$name" "mods/$name.Core" "tests/$name.Core.Tests" -depth -name '*ExampleMod*' | while read -r p; do
  mv "$p" "$(dirname "$p")/$(basename "$p" | sed "s/ExampleMod/$name/g")"
done
files=$(find "mods/$name" "mods/$name.Core" "tests/$name.Core.Tests" -type f \( -name '*.cs' -o -name '*.csproj' -o -name '*.toml' -o -name '*.md' \))
# shellcheck disable=SC2086
perl -pi -e "s/ombolics\.ExampleMod/$author.$name/g; s/\bExampleMod\b/$name/g; s/namespace = \"ombolics\"/namespace = \"$author\"/" $files
perl -pi -e "s{<Product>.*?</Product>}{<Product>$name</Product>}; s{<Description>.*?</Description>}{<Description>TODO: describe $name.</Description>}; s{<Version>.*?</Version>}{<Version>0.1.0</Version>}" "mods/$name/$name.csproj"
perl -pi -e "s{^description = .*}{description = \"TODO: describe $name.\"   # max 250 characters}; s{^versionNumber = \"[^\"]*\"}{versionNumber = \"0.1.0\"}" "mods/$name/thunderstore.toml"
perl -pi -e "s{^# Example Mod}{# $name}; s{Template mod for R.E.P.O.*}{TODO: describe what $name does for a player.}" "mods/$name/README.md"

# Replace the example logic (ValueScaler) with a minimal stub so the wiring stays tested.
rm "mods/$name.Core/ValueScaler.cs" "tests/$name.Core.Tests/ValueScalerTests.cs"
cat > "mods/$name.Core/ModRules.cs" <<EOF
namespace $name.Core;

/// <summary>Game-agnostic rules of the mod. Replace this stub with the real decisions (no game/Unity/BepInEx types here).</summary>
public static class ModRules
{
    public static bool IsActive(bool enabled) => enabled;
}
EOF
cat > "tests/$name.Core.Tests/ModRulesTests.cs" <<EOF
namespace $name.Core.Tests;

public sealed class ModRulesTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsActive_follows_the_enabled_setting(bool enabled)
    {
        Assert.Equal(enabled, ModRules.IsActive(enabled));
    }
}
EOF
# ModConfig: drop the example multiplier. Plugin: drop the example log fragment.
perl -0pi -e 's/using [\w.]+\.Core;\r?\n//; s/\r?\n\r?\n        ValueMultiplier = file\.Bind\(.*?\)\)\);\r?\n/\n/s; s/\r?\n    public ConfigEntry<float> ValueMultiplier \{ get; \}\r?\n//' "mods/$name/Config/ModConfig.cs"
perl -0pi -e 's/using [\w.]+\.Core;\r?\n//; s/\(enabled: \{Settings\.Enabled\.Value\}, example: .*?\)\}\)\./(enabled: {ModRules.IsActive(Settings.Enabled.Value)})./s; s/(using BepInEx\.Logging;\r?\n)/$1using '"$name"'.Core;\n/' "mods/$name/Plugin.cs"
perl -0pi -e 's/\| `General\.ValueMultiplier`[^\n]*\n//' "mods/$name/README.md"

# Register in the solution (+ the CI solution filter).
dotnet sln RepoMods.sln add --solution-folder mods "mods/$name/$name.csproj" "mods/$name.Core/$name.Core.csproj" >/dev/null
dotnet sln RepoMods.sln add --solution-folder tests "tests/$name.Core.Tests/$name.Core.Tests.csproj" >/dev/null
perl -0pi -e 's/"(\r?\n\s*\]\r?\n\s*\})/",\n      "mods\\\\'"$name"'.Core\\\\'"$name"'.Core.csproj",\n      "tests\\\\'"$name"'.Core.Tests\\\\'"$name"'.Core.Tests.csproj"$1/' RepoMods.Core.slnf

echo "Created $name. Next: edit mods/$name/{README.md,CHANGELOG.md,thunderstore.toml,$name.csproj}, replace icon.png,"
echo "then: dotnet test RepoMods.Core.slnf && tools/check-versions.sh"
