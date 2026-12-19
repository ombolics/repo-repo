# Balance data (asset-side numbers) and how to dump them

**Source.** Rules (which curve, which x, rounding) from ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18.
The **numbers** themselves are Unity asset data and are **not recorded yet**: produce them with the dump below and fill
in the baseline section. Nothing here is play-tested.

## Why a dump

The code only says *which* `AnimationCurve` or preset the game reads; the values live in the scene/prefab assets:
monsters per danger level, quota multiplier, valuable amounts, module difficulty mix, enemy pools and weights, valuable
and item values. A balancing mod needs those numbers as a baseline. The dev-only plugin
[`mods/RepoDevTools`](../../mods/RepoDevTools/README.md) reads them from the running game.

## Producing a dump

1. Build the plugin with the game installed: `dotnet build mods/RepoDevTools -c Release` (copies it into BepInEx, or the
   mod-manager profile from `Directory.Repo.props`). Use a private development profile; **never publish it**.
2. Start the game (singleplayer is simplest: you are the host) and enter any level. About 2 s after a level finishes
   generating the plugin writes
   `BepInEx/RepoDevTools/balance_<gameVersion>_L<levelsCompleted>_<level asset>.json` and `.md`.
   It does this at every level start (run levels, shop, truck); switch it off with `BalanceDump.DumpOnLevelStart = false`.
3. One dump already contains every curve, so the per-level table covers levels 0-29. Extra dumps are only needed for
   **per-location data** (each level's valuable presets) and to **cross-check** the derived numbers against what a level
   actually got (`enemies picked`, `haulGoal`). With the debug console unlocked
   (`DebugConsole.UnlockDebugConsole = true`, local testing only, see [ui-and-debug.md](ui-and-debug.md)),
   `levelnum <n>` jumps to a level number and `level <name>` to a location.
4. Check `gameVersion` and `axisCheck` in the dump's context (below) before using the numbers.

## What is in a dump

| Part | Content |
|---|---|
| Context | `gameVersion` (`BuildManager.version.title`), `levelsCompleted` (shown level = +1), level asset and name, level kind, singleplayer/multiplayer, host, player count, `m1..m3` (mirror and the game's own value), `axisCheck`, and this level's results: enemies picked, extraction points, `haulGoalMax` (value of all spawned valuables), `haulGoal` (quota) |
| `per-level values (derived)` | For levelsCompleted 0..29: the curve value the game reads at that level, already rounded the way the game rounds it (see the rules below) |
| `enemiesDifficulty1..3` | Every `EnemySetup` in each danger pool: `spawnObjects`, `rarityPreset.chance`, `levelsCompletedCondition/Min/Max`, `runsPlayed`, `status` |
| `valuables (current level presets)` | Each valuable this level can spawn: preset, size list, `volumeType`, `valueMin/Max`, `fragility`, `durability` |
| `items (StatsManager.itemDictionary)` | Every item: `itemType`, `value.valueMin/valueMax` (price base), `maxAmount`, `maxAmountInShop`, `maxPurchaseAmount`, `minPlayerCount`, ... |
| Components | `EnemyDirector`, `RoundDirector`, `ValuableDirector`, `LevelGenerator`, `ShopManager`, current `Level`: every `AnimationCurve` (keys with tangents in JSON, samples at x = 0, 0.1, ..., 1) and every plain field **as it is at dump time** (public fields are inspector data; private ones are runtime state or code defaults, e.g. `ShopManager.itemValueMultiplier`, `ValuableDirector.totalMaxAmount`) |

The JSON file has everything exactly (floats round-trip, stepped keys have `"Infinity"` tangents); the Markdown file is
rounded to 4 decimals and meant for pasting here.

## The x axis: difficulty multipliers

Every difficulty curve is evaluated at one of three multipliers of `RunManager.levelsCompleted` (`SemiFunc`):

| Multiplier | Formula | 0 at | 1 at |
|---|---|---|---|
| `m1` = `RunGetDifficultyMultiplier1` | `clamp01(levelsCompleted / 9)` | level 0 | level 9 (steps of 1/9) |
| `m2` = `RunGetDifficultyMultiplier2` | `clamp01((levelsCompleted - 9) / 10)` | level 9 and below | level 19 (0.1 at level 10) |
| `m3` = `RunGetDifficultyMultiplier3` | `clamp01((levelsCompleted - 19) / 10)` | level 19 and below | level 29 (0.1 at level 20) |

So the 0.1-step samples in the curve tables match the `*_2` curves level by level, but **not** the `*_1` curves (those are
read at n/9). Use the per-level table, not the raw samples, to answer "what happens on level n".
`RepoDevTools.Core.DifficultyAxis` mirrors these formulas; `axisCheck` in each dump says `ok` when the game still agrees.

## Which curve at which level (v0.5.4)

"Two-phase" = curve 1 at `m1` while `m2` is 0 (levels 0-9), curve 2 at `m2` from level 10.

| Per-level column | Read by | Curve(s) | Rounding | Meaning |
|---|---|---|---|---|
| `enemies d1/d2/d3` | `EnemyDirector.AmountSetup` (host) | `amountCurveN_1` / `amountCurveN_2`, two-phase | `(int)` (cut) | Monsters picked from danger pool N |
| `despawn time x` | same | 1 (levels 0-9), `despawnTimeCurve_1` at `m2` (10-19), `despawnTimeCurve_2` at `m3` (20+) | none | Multiplier on how long monsters stay despawned |
| `idle pause x` | `EnemyDirector.Start` | `spawnIdlePauseCurve` at `m1` | none | Multiplier on the 2-3 min grace period (20% chance it is cut to 10-25%) |
| `haul goal x` | `RoundDirector.StartRound` (host) | `haulGoalCurve1` / `haulGoalCurve2`, two-phase | none | Quota = 0.7 x value of all valuables in the level x this |
| `<size> max` | `ValuableDirector.SetupHost` (host) | `<size>MaxAmountCurve1/2`, two-phase | round, ties to even | Max valuables per size (tiny ... veryTall); the spawner also stops at 50 in total |
| `value cap` | same | `totalMaxValueCurve1/2`, two-phase | round | Computed but not used by the spawner in v0.5.4 |
| `module d1/d2/d3` | `LevelGenerator` module rarity | `DifficultyCurve1..3` at `m1` | none | Weights of difficulty 1/2/3 modules in the layout |

Not covered by the per-level table: the **arena** (valuables use x = 0.75 and divide amounts by 2-3), module count and
extraction point count (code formulas, see [run-and-levels.md](run-and-levels.md)), enemy pick weights (see
[enemies.md](enemies.md)) and shop price formulas (see [items-and-shop.md](items-and-shop.md)).

## Baseline (fill in from a dump)

_Not recorded yet._ When a dump exists, record here, with the game version and Steam build id it came from:

- the `per-level values (derived)` table (levels 0-29),
- the danger pools (setup names, `rarityPreset.chance`, level/runs conditions),
- per location: valuable counts by size and the value range,
- items: price base (`value.valueMin/Max`) and limits,
- `ShopManager` price factors and `ValuableDirector.totalMaxAmount`.

Re-dump after every game update and note what changed (the file name carries the version, so old dumps are kept).
