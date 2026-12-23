# Run, level change, loading screen, level generation

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact. Replaces the earlier
names-only notes (GameLibs 0.4.4); their open questions are answered at the end.

## Level assets and the run

- A level is a `Level` ScriptableObject: `NarrativeName` (+ `NarrativeNameLocalized`), `ModuleAmount`, `PassageMaxAmount`,
  `HasEnemies`, three `LoadingGraphic01..03` sprites (loading screen), `ConnectObject`/`BlockObject`, module lists per type
  and difficulty (`StartRooms`, `ModulesNormal1..3`, `ModulesPassage1..3`, `ModulesDeadEnd1..3`, `ModulesExtraction1..3`,
  `ModulesMega1..3`, `ModulesSpecial` + `ModulesSpecialAmount`), `ValuablePresets` (which valuables can spawn), music,
  ambience, fog/post-processing colours, `status` (WIP/Finalized). **There is no enemy list on a level**: the enemy pool is
  global (see [enemies.md](enemies.md)).
- `RunManager` holds the lists: `levels` (the normal extraction levels), `levelShop` (list), `levelArena` (list),
  and single `levelLobby` (truck between levels), `levelLobbyMenu`, `levelMainMenu`, `levelTutorial`, `levelRecording`,
  `levelSplashScreen`. `levelCurrent` is the one being played; `levelsCompleted` counts finished extraction levels.
- `runLives` (3), moons: every 5 levels a new "moon" (`CalculateMoonLevel = (levelsCompleted + 1) / 5`) with
  `Moon.MoonAttribute`s (run modifiers; `MoonUI` announces it).

## Level order (host only: `RunManager.ChangeLevel(completed, failed, type)`)

Only the host (or singleplayer, or a menu) runs it. Normal flow:

```
MainMenu/LobbyMenu -> Lobby (truck) -> random run level -> Shop (random from levelShop) -> Lobby -> next run level -> ...
```

- Finishing a run level: `levelsCompleted++`, stats saved (`StatSetRunLevel`), next is a shop.
- Run level choice (`SetRunLevel`): random from `levels`, never the same as the previous run level. Shop likewise.
- Failure (all players dead, checked in `RunManager.Update` on the host): `SetArenaLevel` (Disposal Arena). Failing in
  the arena = game over: progress reset, back to lobby menu (multiplayer) or a new run level (singleplayer).
- The choice is sent to clients with `RunManagerPUN.UpdateLevelRPC(levelName, levelsCompleted, gameOver)` (OthersBuffered),
  clients look the `Level` up by asset name in `RunManager.UpdateLevel`.
- Then `RestartScene`: every `PlayerAvatar.OutroStart`, wait until all have `outroDone`, then reload (`Reload` -> `Main`).
- Debug overrides (`debugLevel`, `DebugComputerCheck.LevelOverride`) are dev-only.

Hook points: prefix `RunManager.SetRunLevel` (choose the level yourself), postfix `RunManager.ChangeLevel` (know the next
level on the host), postfix `RunManager.UpdateLevel` (know it on clients).

## Level generation (`LevelGenerator.Generate` coroutine)

Runs in every client's new `Main` scene. `State` (`LevelState` enum) shows progress. Host does the deciding; clients wait
and spawn what the host tells them.

| Step (`State`) | Who | What |
|---|---|---|
| `Load` | all | Wait until all players are in the scene (`AllPlayersReady`). Then `Level = RunManager.levelCurrent`. |
| `Tiles` | host | Grid layout. **Module count:** `min(5 + levelsCompleted, 10)`, plus `min(levelsCompleted - 9, 5)` from level 10 on (max 15); only if the level's own `ModuleAmount > 4`. Dead ends = modules/3. **Extraction points:** 0 (<6 modules), 1 (6-7), 2 (8-9), 3 (10-14), 4 (15+). Shop: 1 dead end. |
| `StartRoom`, `ModuleGeneration` | host | Module lists shuffled; difficulty 1/2/3 module mix from `DifficultyCurve1..3` evaluated at `RunGetDifficultyMultiplier1`. WIP modules filtered out. |
| `ConnectObjects`, `BlockObjects` | host | Doors/walls between modules. `ModuleAmountRPC` tells clients how many modules to expect. |
| `ModuleSpawnLocal/Remote` | all | Modules instantiate; everyone reports ready. Then environment, post-processing, music set up from the `Level`. |
| `LevelPoint` | host | Waits for navigation `LevelPoint`s (every level needs them). |
| `Item` | host | `ItemSetup` RPC: items placed in the level (and shop/truck volumes). |
| `Valuable` | host | `ValuableDirector.SetupHost()` spawns valuables. See [valuables-and-extraction.md](valuables-and-extraction.md). |
| (navmesh) | all | NavMesh built at runtime. |
| `PlayerSetup`, `PlayerSpawn` | host | Players placed in the truck. |
| `Enemy` | host | If `Level.HasEnemies`: `EnemySetup()` -> `EnemyDirector.AmountSetup()`, `GetEnemy()` x `totalAmount`, spawn all at the point furthest from the truck. Clients report `EnemyReady`. |
| `Done` | host -> all | `GenerateDone` RPC -> `GenerateDoneApply`: `SemiFunc.OnLevelGenDone()`, `GameDirector.SetStart()`, `Generated = true`. |

## Loading screen (`LoadingUI`)

- Shown by the previous level's `GameDirector` `End` state (`LoadingUI.StartLoading`), so it covers scene reload and all
  of generation.
- After `Generated`, `GameDirector` enters `Start` and calls `LoadingUI.LevelAnimationStart()`: for run levels, shop and
  arena it fills `loadingGraphic01..03` from the `Level`, sets `levelNumberText` ("Level N", "Shop", "Game Over" in red) and
  `levelNameText` (narrative name) and triggers the truck-crash animation. Animation end -> `LevelAnimationComplete` ->
  `PlayerAvatar.LoadingLevelAnimationCompleted` (RPC, per player).
- `LoadingUI.levelAnimationCompleted` becomes true only when **every** player's avatar reports completion. Then
  `GameDirector` hides the loading screen (`StopLoading`) and enters `Main`.
- `RunManager.skipLoadingUI` skips it. `StuckUpdate` shows a "stuck" text and `NetworkManager` can force-leave.

## Answers to the earlier open questions

1. **Order:** `RunManager.ChangeLevel` (host, old scene) -> `RestartScene` -> `LoadingUI` already up -> new scene ->
   `LevelGenerator.Generate` (modules, items, valuables, players, **enemies**) -> `GenerateDone` -> `GameDirector.SetStart` ->
   `LoadingUI.LevelAnimationStart` (level number/name animation) -> all players done -> `Main`. So **the enemy list is known
   and spawned before the level animation starts**. Enemy picking runs on the host only.
2. **Banning a monster:** `EnemyDirector.PickEnemies` reads `enemiesDifficulty1/2/3` directly, inside `AmountSetup`,
   called once per level from `LevelGenerator.EnemySetup` on the host. Removing an `EnemySetup` from those lists before
   `AmountSetup` (prefix) bans it for that level. The lists live on the per-scene `EnemyDirector`, so the change does not
   persist to the next level. An empty list makes `PickEnemies` add `null` -> spawn failure: keep at least one entry.
3. **Is the level decided before loading?** Yes: chosen and RPC'd in `ChangeLevel` before the scene reloads.
4. **Per-level enemies?** No, the pool is global (`EnemyDirector` lists in the `Main` scene); levels only switch enemies off
   with `HasEnemies`.
