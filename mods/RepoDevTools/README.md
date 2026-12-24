# RepoDevTools (development only)

> **Never publish this plugin to Thunderstore and never ship it inside a released mod.** It has no `thunderstore.toml`
> on purpose. Install it only in a private development profile, next to the mod you are testing.

Helpers for building and balancing our R.E.P.O. mods:

1. **Balance data dump.** When a level has finished generating, writes the game's asset-side tuning numbers
   (difficulty curves, enemy pools, valuables, items, shop price factors) to `BepInEx/RepoDevTools/` as JSON and
   Markdown. These numbers live in Unity assets, not in code, so this is the only way to get a baseline.
   How to read the output: [docs/game/balance-data.md](../../docs/game/balance-data.md).
2. **Local debug console switch** (off by default). Turns on the game's own developer debug console so its commands
   (`spawn`, `cash`, `upgrade`, `godmode`, `level`, `noenemies`, ...) can be used to test mods quickly.
3. **Next-level key** (F2). Completes the current level at once: level -> shop -> truck -> next level. In the arena it ends the
   run. Host and singleplayer only; it counts as a completed level in the save, so use a throwaway save.

## Install (local)

```powershell
dotnet build mods/RepoDevTools -c Release
```

With the game installed this builds and copies the plugin into your BepInEx `plugins` folder (or the mod-manager
profile set in `Directory.Repo.props`). Without the game it only compiles with `-p:UseGameLibs=true`.

## Configuration

`BepInEx/config/ombolics.RepoDevTools.cfg`:

| Setting | Default | Description |
|---|---|---|
| `General.Enabled` | `true` | Master switch. |
| `BalanceDump.DumpOnLevelStart` | `true` | Write a dump at every level start (run levels, shop, truck). |
| `Controls.NextLevelKey` | `F2` | Completes the current level and goes on. `None` turns it off. |
| `DebugConsole.UnlockDebugConsole` | `false` | **Local testing only.** Keeps the game's `debug_console` developer flag on. |

## Debug console (local testing only)

With `UnlockDebugConsole = true`, open the console in a level with **backquote** (`` ` ``, gamepad: Select), type `help`.
The game's debug key bindings appear under Settings > Controls when the flag is already on as the menu opens.

- Most commands only work for the host / in singleplayer, and only in a level.
- `cash`, `upgrade`, `level` and similar commands change the current save: use a throwaway save.
- A few commands stay locked: they check for a development build, not for the flag.
- The flag is the developers' own switch, normally sent by Unity Remote Config. The plugin sets it locally and checks it
  every second (Remote Config can reset it). Turning the setting off at runtime switches it back off.
- Do not use it in public lobbies.

## Design notes (for maintainers)

- **Every client or host only?** Local only. The dump only reads data and works on any client (asset data is the same for
  everyone; the "this level" context values are most complete on the host). The debug console only affects the local game;
  the game itself limits most commands to the host.
- **Save impact when removed:** none from the plugin itself. Debug commands you run do change the save.
- **Verified against:** game v0.5.4 source (Steam build 26893562, decompiled 2026-12-18). Compiled only, not play-tested yet.
- Reflection is used on purpose for the dump's field lists and for the debug flag: the dump should list whatever the running
  game version has, and these internals are newer than the GameLibs package (0.4.4) used for the compile check. A missing
  member drops out of the dump or switches the console feature off with one log line.
- The rules "which curve is read at which level" are mirrored in `RepoDevTools.Core.PerLevelPlan` (unit-tested). Each dump
  compares the game's `SemiFunc.RunGetDifficultyMultiplier1..3` with the mirror (`axisCheck` in the context) to catch a game
  update that changes the formula.
