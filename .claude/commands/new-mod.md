---
description: Scaffold a new mod (plugin + Core + tests) from ExampleMod
argument-hint: <ModName>
---

Create a new mod named `$ARGUMENTS` from the `ExampleMod` template. Read `AGENTS.md` and the
"Adding a new mod" section of `docs/architecture.md` first, then follow it exactly:

1. Copy `mods/ExampleMod`, `mods/ExampleMod.Core`, `tests/ExampleMod.Core.Tests` to the new names
   (do not copy `bin/` or `obj/`).
2. Rename the `.csproj` files, namespaces, `ProjectReference` paths, `AssemblyName`, `RootNamespace`, `Product`,
   `BepInExPluginGuid` (`ombolics.$ARGUMENTS`), `Description`; start at `<Version>0.1.0</Version>`.
3. Update `thunderstore.toml` (`name`, `versionNumber`, `[[build.copy]]` DLL names), the mod `README.md` and `CHANGELOG.md`.
4. Add the projects to `RepoMods.sln` (`dotnet sln RepoMods.sln add --solution-folder mods|tests <csproj>`) and add the
   new Core and test projects to `RepoMods.Core.slnf`.
5. Remove the example logic (`ValueScaler`) from the new mod and replace it with a minimal real Core class plus a test.
6. Run `tools/check-versions.sh` and `dotnet test RepoMods.Core.slnf --configuration Release`.

Report what you could not verify (the plugin project cannot be compiled without the game).
