# Game knowledge base (our own words)

How R.E.P.O. works inside, mapped from the decompiled game code so that a mod can be designed and patched without
starting from zero. **Read [overview.md](overview.md) first**, [modding-limits.md](modding-limits.md) when scoping a new
mod, then the subsystem you need, then [patching-cookbook.md](patching-cookbook.md) for where to hook.

Current baseline: **game v0.5.4, Steam build 26893562**, mapped 2026-12-18 with ICSharpCode.Decompiler 11.3 (ILSpy).

| File | Subsystem |
|---|---|
| [overview.md](overview.md) | Assemblies, singleton managers, one-scene-many-levels, `GameDirector` state machine, `SemiFunc` helper library, code style |
| [networking.md](networking.md) | Photon PUN model, host authority, RPC guards, prefab pool, host-only vs every-client decisions |
| [run-and-levels.md](run-and-levels.md) | Level assets, level order, `LevelGenerator` steps and formulas, loading screen, answers on enemy-pick timing |
| [enemies.md](enemies.md) | Display name <-> code name table, `EnemySetup`/`EnemyParent`/`Enemy`, picking algorithm, spawn cycle, stun |
| [valuables-and-extraction.md](valuables-and-extraction.md) | Valuable spawning and value, breaking formula, quota, extraction states, payout |
| [player.md](player.md) | `PlayerAvatar`/`PlayerController`/`PlayerHealth`/`PhysGrabber`, damage authority, upgrade effects |
| [items-and-shop.md](items-and-shop.md) | `Item` assets, price formulas, shop flow |
| [stats-and-saves.md](stats-and-saves.md) | `StatsManager` dictionaries, host->client sync, save files and what survives mod removal |
| [ui-and-debug.md](ui-and-debug.md) | HUD messages, menus, chat/TTS, input, audio, localization, debug commands |
| [patching-cookbook.md](patching-cookbook.md) | Lifecycle hook table and recipes for common mod ideas |
| [modding-limits.md](modding-limits.md) | What a mod can and cannot change: authority, matchmaking, asset-side numbers, patching and testing limits, green/yellow/red table |
| [balance-data.md](balance-data.md) | Asset-side tuning numbers (difficulty curves, pools, values): which curve the game reads at which level, how to dump them with `mods/RepoDevTools`, baseline |
| [enemy-basics.md](enemy-basics.md) | Enemy classes, NavMesh agents, how a player is hurt (`Hurt`, `enemyIndex`) |
| [rooms-fog-and-culling.md](rooms-fog-and-culling.md) | Room volumes, per-room fog, which "culling" code exists and what it does not do |
| [voice-chat.md](voice-chat.md) | The local microphone stream, how to listen to it, muting |
| [hud.md](hud.md) | HUD canvas, text style, colours and motion |
| [luring-monsters.md](luring-monsters.md) | Making a monster drop its target and go somewhere: noise, blinding, state changes, physics layers |

## Rules for these notes

- Write **what you verified and how** (game version, tool, date). Paraphrase behaviour; type/method/field names are fine,
  copied code is not. Decompiled code and game DLLs stay **out of the repo**.
- Numbers that live in assets (AnimationCurves, presets, prefab fields) are not in the code: say so instead of guessing.
- Mark anything unverified. In-game behaviour (feel, timing) still needs a human playtest (review D/E/F in
  [mod-development-process.md](../mod-development-process.md)).
- One file per subsystem; add a row above when you add a file. Update the baseline line when you re-verify after a game update.

## Regenerating the local source (`.game-src/`, git-ignored)

```powershell
powershell -ExecutionPolicy Bypass -File tools\decompile-game\decompile-game.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\REPO'
```

Uses `ilspycmd` if installed, else an installed ILSpy's decompiler DLL plus Windows' own `csc.exe` and the .NET runtime
(no SDK needed). Output: `.game-src/Assembly-CSharp/` (~1100 files, global namespace, one type per file, real local names
thanks to the shipped `.pdb`), `.game-src/Assembly-CSharp-firstpass/`, and `SOURCE.txt` with the Steam build id.

**Finding the game version:** the game logs `VERSION: vX.Y.Z` at start (`Player.log`, `BepInEx/LogOutput.log`), but logs can
be stale. Authoritative: the `Version - RELEASE` asset in `REPO_Data/sharedassets0.assets` (search the file for `v0.`), and the
Steam `buildid` in `steamapps/appmanifest_3241660.acf`.

**Searching tips:** files are named after their type, so `.game-src/Assembly-CSharp/EnemyDirector.cs` is `EnemyDirector`.
Grep for `[PunRPC]` to find network entry points, `public static <T> instance` for singletons, and the developers' lower-case
`... ` log messages to locate code from a log line. Display names are in
`REPO_Data/StreamingAssets/Localizations/Default/*.tsv`.
