# Architecture & conventions

## Why this layout

A game mod is hard to test because most of its code runs inside the game. The only reliable way to keep a mod
maintainable for years is to keep as little code as possible in that hostile environment:

| Layer | Project | May reference | Tested by |
|---|---|---|---|
| Decisions / rules / math / parsing | `<Mod>.Core` | .NET only | unit tests (CI) |
| Glue: plugin entry, config, Harmony patches | `<Mod>` | BepInEx, Harmony, Unity, game assemblies | manual play-testing |

Rule: **a Harmony patch should read game state, ask Core what to do, and apply the answer.** If a patch grows
`if` logic you would like to test, move that logic into Core and pass plain values (ints, floats, enums, records)
across the boundary - not game types.

### Inside a plugin project

```
Plugin.cs               [BepInPlugin] class. Composition root only: logger, config, Harmony.PatchAll.
Config/ModConfig.cs     All BepInEx config entries in one class. Keep keys stable between releases.
Patches/<Target>Patch.cs  One file per patched game type. Small and defensive.
```

Add more folders (`Features/`, `Network/`, `UI/`) only when a mod needs them. Avoid a global "Utils" class.

## Toolchain

- **Target framework** `netstandard2.1` for everything under `mods/` (set in `mods/Directory.Build.props`).
  This is what REPO plugins (e.g. REPOLib) target. Tests run on `net8.0`.
- **`Linkoid.Repo.Plugin.Build`** finds the game, references `Assembly-CSharp`, `PhotonUnityNetworking`,
  `Unity.TextMeshPro` and `UnityEngine.*` from the game folder (`EnableGameReferences`), and copies the built
  plugin to `BepInEx/plugins/<Authors>-<PluginName>/`. `dotnet run` launches the game.
- **`BepInEx.PluginInfoProps`** generates `MyPluginInfo.PLUGIN_GUID/NAME/VERSION` from the `.csproj`, so the
  plugin identity has a single source of truth.
- **Central package management**: add/upgrade packages in `Directory.Packages.props` only.
- **`NuGet.Config`** maps `BepInEx.*` to the BepInEx feed and everything else to nuget.org.

### Game location and mod profiles

Auto-detected from Steam. Override with a git-ignored `Directory.Repo.props` (see `Directory.Repo.props.example`);
you can also point `BepInExDirectory` at a Gale/r2modman profile to test with your usual mod set.

### CI and the game assemblies

Game assemblies are proprietary and are never committed, so CI cannot compile the plugin projects. CI therefore
builds and tests the Core projects (`RepoMods.Core.slnf`) and checks version consistency. If compile-checking the glue in CI becomes
valuable, add a private "GameLibs" package (stripped/publicized reference assemblies) and enable it in CI only.

## Adding a new mod

1. Copy `mods/ExampleMod` and `mods/ExampleMod.Core` to `mods/<NewMod>` and `mods/<NewMod>.Core`; copy
   `tests/ExampleMod.Core.Tests` to `tests/<NewMod>.Core.Tests`.
2. Rename the `.csproj` files, namespaces, and the `ProjectReference` paths.
3. In `<NewMod>.csproj` set `AssemblyName`, `RootNamespace`, `Product`, `Version`, `Description`, `BepInExPluginGuid`
   (`<author>.<ModName>`; never change it after release - it identifies the plugin and its config file).
4. Update `thunderstore.toml` (`name`, `versionNumber`, `[[build.copy]]` DLL names), `README.md`, `CHANGELOG.md`, `icon.png`.
5. Add the projects to the solution: `dotnet sln add --solution-folder mods <path>.csproj`
   (use `--solution-folder tests` for tests), and add the new Core + test projects to `RepoMods.Core.slnf` (the solution filter CI runs).
6. Delete the example logic (`ValueScaler`) once the new mod has its own.

## Writing a patch

Find the game type/method first: open `REPO_Data/Managed/Assembly-CSharp.dll` in ILSpy or dnSpy. Then:

```csharp
// Patches/SomeGameClassPatch.cs   (illustration - SomeGameClass is a placeholder, not a real game type)
using HarmonyLib;

namespace MyMod.Patches;

[HarmonyPatch(typeof(SomeGameClass), nameof(SomeGameClass.SomeMethod))]
internal static class SomeGameClassPatch
{
    [HarmonyPostfix]
    private static void Postfix(SomeGameClass __instance, ref int __result)
    {
        if (!Plugin.Settings.Enabled.Value)
        {
            return;
        }

        __result = ValueScaler.Scale(__result, Plugin.Settings.ValueMultiplier.Value); // logic lives in Core
    }
}
```

Guidelines:

- One patched type per file, named `<Target>Patch`. Prefer `Postfix`; use `Prefix` only to skip/replace the original.
- Always honour `Enabled`. Never let an exception escape a patch into the game loop: catch at the patch boundary, log once, continue.
- Use `nameof(...)` and typed `[HarmonyPatch(typeof(...))]` so a game update that renames something fails the build instead of at runtime.
- Multiplayer: REPO uses Photon PUN. For every feature decide (and document in the mod's README) whether it is
  host-only or needed on every client.

## Testing

- Core: xUnit in `tests/<Mod>.Core.Tests` (`dotnet test`). Test names read as sentences (`Scale_clamps_the_multiplier...`).
- Glue: play-test in game. After a game update, check the BepInEx log (`BepInEx/LogOutput.log`) for patch errors first.

## Releasing

1. Update `CHANGELOG.md` (move `[Unreleased]` entries under the new version).
2. Bump `<Version>` in the `.csproj` **and** `versionNumber` in `thunderstore.toml` (`tools/check-versions.sh` / CI enforces equality).
3. `dotnet build -c Release mods/<Mod>`, then `tcli build --config-path mods/<Mod>/thunderstore.toml`
   (Thunderstore CLI: `dotnet tool install -g tcli`). The zip lands in `artifacts/thunderstore/`.
4. `tcli publish` (needs a Thunderstore API token) or upload the zip on the website. Tag the commit `<Mod>-v<version>`.

## Adding content with REPOLib

For new items, enemies, valuables, levels, etc. use [REPOLib](https://github.com/ZehsTeam/REPOLib)
(`Zehs.REPOLib` on NuGet): add its `PackageVersion` to `Directory.Packages.props`, a `PackageReference` to the mod,
and `Zehs-REPOLib = "<version>"` under `[package.dependencies]` in `thunderstore.toml`. Do this only for mods that need it.
