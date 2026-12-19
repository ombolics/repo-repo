# Level change, loading screen, level generation, enemy selection

**Source and confidence.** Member *names* only, read from the stripped reference assembly in
`R.E.P.O.GameLibs.Steam` **0.4.4-ngd.0** (game 0.4.4; the current game is 0.5.0). Names prove a member exists in 0.4.4.
They say **nothing** about what a method does, when it runs, or who (host/client) runs it: bodies are stripped. Everything
under "Questions" needs ILSpy on the real 0.5.0 game. Checked 2026-12-18.

## Types and members that matter (0.4.4)

| Type | Members seen | Why we care |
|---|---|---|
| `RunManager` | `ChangeLevel`, `levelCurrent`, `levelPrevious`, `levels`, `levelsCompleted`, `levelShop`, `levelArena`, `levelLobby`, `moonLevel`, `enemiesSpawned`, `skipLoadingUI`, `loadingAnimationTime`, `SetRunLevel`, `UpdateLevel` | Level choice and level change; the shop and arena are separate level objects. |
| `LoadingUI` | `instance`, `levelNumberText`, `levelNameText`, `loadingGraphic01..03`, `animator`, `levelAnimationStarted`, `levelAnimationCompleted`, `debugDisableLevelAnimation`; related names `StartLoading`, `StopLoading`, `LoadingLevelAnimationCompleted(RPC)`, `TruckScreen*` | The loading screen already shows level number and name and has a level animation with a completion RPC: the natural place for an overlay. |
| `LevelGenerator` | `Generate`, `State`, `Level`, `EnemiesSpawnTarget`, `EnemiesSpawned`, `EnemyReady`, `AllPlayersReady`, `ModulesSpawned`, `PickModule`, `SpawnModule`, shuffled module lists by difficulty 1-3 | Modules are generated at level start; ready flags exist per player. |
| `EnemyDirector` | `PickEnemies`, `AmountSetup`, `GetEnemy`, `enemiesDifficulty1/2/3`, `enemyList`, `enemyListCurrent`, `totalAmount`, `enemiesSpawned` | Enemies are grouped by difficulty 1-3 (matches the wiki's danger levels) and picked by `PickEnemies`: the likely hook for a monster ban. |

From the community wiki ([REPOLib level SDK](https://repomods.com/apis/repolib/sdk/levels.html)): a level has a *Narrative Name*
shown on the loading screen and three loading graphics (the building the truck crashes into, background, far background);
modules come in five types (start room, normal, passage, dead end, extraction), three difficulty levels each.

## Questions for ILSpy on game 0.5.0 (unverified)
1. In what order do `RunManager.ChangeLevel`, `LoadingUI` start, `LevelGenerator.Generate` and `EnemyDirector.PickEnemies`
   run, and on whom (host only or every client)? Is the enemy list known while the loading animation plays?
2. Does `PickEnemies` read `enemiesDifficulty1/2/3` directly, so that removing one entry before it runs is enough to ban a monster?
3. Is the chosen level already decided and synchronised before loading starts?
4. Does a level restrict which enemies can spawn on it, or is the pool global?
