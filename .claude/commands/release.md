---
description: Prepare a mod release (version bump, changelog, checks) without publishing
argument-hint: <ModName> <version>
---

Prepare release `$ARGUMENTS` (mod name, then version). Read the "Releasing" section of `docs/architecture.md`.

1. Move the `[Unreleased]` entries in `mods/<Mod>/CHANGELOG.md` under the new version with today's date.
2. Set the same version in `mods/<Mod>/<Mod>.csproj` (`<Version>`) and `mods/<Mod>/thunderstore.toml` (`versionNumber`).
3. Run `tools/check-versions.sh` and `dotnet test RepoMods.Core.slnf --configuration Release`.
4. Commit the preparation. **Do not** run `tcli publish`, push tags or upload anything: stop and tell the user the
   remaining manual steps (Release build with the game installed, `tcli build`, publish, tag `<Mod>-v<version>`).
