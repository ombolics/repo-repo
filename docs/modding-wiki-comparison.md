# Comparison with the community R.E.P.O. Modding Wiki

Compared 2026-12-18 with https://repomods.com (VitePress; pages: overview, develop, HarmonyX setup, Unity, Thunderstore
overview/publish, REPOLib API/SDK, MenuLib). Goal: adopt what is useful, say why we skip the rest.

| Wiki practice | Us | Decision |
|---|---|---|
| HarmonyX workflow with BepInEx; netstandard2.1 | Same | Already aligned |
| `Linkoid.Repo.Plugin.Build` SDK, auto-detect game, deploy to `BepInEx/plugins`, `Directory.Repo.props` | Same (0.2.2 is the newest on nuget.org) | Aligned; extended our props example with profile, Gale/r2modman paths, StartArguments pointer |
| BepInEx NuGet feed | In `NuGet.Config` with source mapping | Aligned |
| **`R.E.P.O.GameLibs.Steam`** (stripped, publicised refs) instead of local game | We said "cannot compile plugins in CI" | **Adopted**: `-p:UseGameLibs=true`, new CI job `plugins-compile`, doc in architecture.md. Limit: lags game (0.4.4 vs 0.5.0) |
| `dotnet new repoharmony` template | Own `tools/new-mod.sh` from ExampleMod | Keep ours (also scaffolds Core, tests, solutions) |
| .NET SDK 9 | SDK 8 pinned | Keep 8; works, revisit on need |
| REPOLib `NetworkedEvent` for custom messages | Not documented | **Adopted** in architecture.md; used by the veto brief |
| MenuLib for custom UI | Not documented | Noted in architecture.md; Thunderstore NuGet feed added only when needed |
| Thunderstore: immutable packages, never rename package, 256x256 icon, SemVer, mod-manager install | Partly in release steps | **Adopted** into architecture.md "Releasing" |
| Unity/asset-bundle workflow, REPOLib SDK for items/levels | No content mods yet | Not needed now |
| Discord #mod-support, install guide | n/a | READMEs should point players to Gale/r2modman |

Not found on the wiki: any documentation of level generation, enemy selection or loading flow. Our own notes live in `docs/game/`.
