# Patching cookbook: where to hook for common mod ideas

**Source.** Built from the subsystem notes in this folder (game **v0.5.4**, Steam build 26893562, 2026-12-18). Each
recipe names the method to patch, who runs it (host / all / owner) and the trap to avoid. Follow the repo rules in
[AGENTS.md](../../AGENTS.md) section 5: decisions in `*.Core`, the patch only reads game state and applies the answer.

## General rules learned from the code

1. **Decide host vs client first** ([networking.md](networking.md)). Rule changes go on the host path
   (`SemiFunc.IsMasterClientOrSingleplayer()`); the game's own RPCs carry results to vanilla clients. Visual/UI changes go
   on every client. Player health/movement is **owner**-authoritative.
2. **Singleplayer has no Photon room.** Code calls `XxxRPC(...)` directly when `!SemiFunc.IsMultiplayer()`. Patch the RPC
   body (runs in both modes) when you want "whenever this happens", and the public method when you want "when it is decided".
3. **Per-scene singletons.** Every level reload recreates `GameDirector`, `LevelGenerator`, `EnemyDirector`, `RoundDirector`,
   `ValuableDirector`, `ShopManager`, `PunManager`... Only `RunManager`, `StatsManager`, `GameManager`, `BuildManager`,
   `DataDirector` survive. Null-check `X.instance` (menus lack many) and never cache them across levels.
4. **Coroutines.** `LevelGenerator.Generate`, `EnemySetup`, `ValuableDirector.SetupHost`, `RoundDirector.StartRound`,
   `ValuableObject.DollarValueSet` are `IEnumerator`s: a plain Harmony prefix/postfix on them runs when the coroutine is
   *created*, not when its body runs. Patch the plain methods they call (`EnemyDirector.AmountSetup`, `GetEnemy`,
   `DollarValueSetLogic`, `GameDirector.SetStart`, ...) or use a transpiler/`MoveNext` target only if unavoidable.
5. **Private/internal members.** Many fields are `internal`/`private`. With the `UseGameLibs` build the reference is
   publicized; with the local game reference check whether it is. Portable options: HarmonyX field injection
   (`___haulGoal` parameter), `AccessTools.FieldRefAccess`, or `Traverse`. Never rename-proof: typed `nameof` only works for
   accessible members.
6. **Prefabs over the network** resolve by `PrefabRef.ResourcePath`; a new networked prefab must exist on every client
   (that is what REPOLib solves). A host-only mod must not introduce new networked prefabs.
7. **RPC guards.** `[PunRPC]` bodies start with `SemiFunc.MasterOnlyRPC/OwnerOnlyRPC`; a client cannot trigger host-side
   effects with game RPCs. Use your own channel for custom sync.
8. **Exceptions.** Patches on `Update`-frequency methods (`EnemyDirector.Update`, `RoundDirector.Update`,
   `PlayerController`) must be cheap and must never throw (catch at the boundary, log once).
9. **Version drift.** Anything here can change in a game update. After an update: regenerate `.game-src`
   ([README.md](README.md)), diff the methods you patch, check `BepInEx/LogOutput.log` for Harmony errors.

## Lifecycle hooks (when does X happen?)

| Moment | Patch (postfix unless noted) | Runs on |
|---|---|---|
| Next level chosen | `RunManager.ChangeLevel` (host), `RunManager.UpdateLevel` (clients) | host / clients |
| New scene, generation starts | `LevelGenerator.Start` | all |
| Enemy picks for this level | prefix/postfix `EnemyDirector.AmountSetup` | host |
| Valuables spawned | `ValuableDirector.setupComplete` true / postfix `ValuableObject.DollarValueSetLogic` per item | host |
| Generation finished | `GameDirector.SetStart` (called from `GenerateDoneApply`) or `SemiFunc.OnLevelGenDone` | all |
| Loading screen shows level name | `LoadingUI.LevelAnimationStart` | all |
| Gameplay starts | `GameDirector` state `Start` -> `Main` (watch `currentState`) | all |
| Quota set | `RoundDirector.StartRoundLogic` (private) / `StartRoundRPC` | host / all |
| Extraction completed / all done | `RoundDirector.ExtractionCompleted` / `ExtractionCompletedAllRPC` | host / all |
| Local player died / revived | `PlayerAvatar.PlayerDeathRPC` / `ReviveRPC` | all |
| Level ends | `GameDirector.OutroStart`; scene leaves: `SemiFunc.OnSceneSwitch` | all |
| Save written | `StatsManager.SaveGame` | host |

## Recipes

**Ban / weight monsters (host-only).** Prefix `EnemyDirector.AmountSetup`: filter `enemiesDifficulty1/2/3` (public lists
of `EnemySetup`), keep >= 1 per list. Read the picks afterwards from `RunManager.enemiesSpawned` deltas or postfix
`EnemyDirector.GetEnemy`. Display names via `EnemyParent.enemyName` or the table in [enemies.md](enemies.md).

**Show next level's monsters on the loading screen (all clients).** Clients do not run `AmountSetup`. Either wait for
spawned `EnemyParent`s (`EnemyDirector.enemiesSpawned` fills on every client during generation, before
`LevelAnimationStart`) or have the host send the list on your own channel. Generation is done before the level animation,
so `EnemyDirector.instance.enemiesSpawned` is complete when `LoadingUI.LevelAnimationStart` runs.

**Change quota (host).** Postfix `RoundDirector.StartRound`'s effect: patch `StartRoundLogic(int value)` with a prefix that
rewrites `value` (it is what clients get via `StartRoundRPC`). Formula reference in
[valuables-and-extraction.md](valuables-and-extraction.md).

**Change prices (host).** Postfix `ItemAttributes.GetValue` and re-send with the game's own `GetValueRPC` path, or tune
`ShopManager.itemValueMultiplier` / `upgradeValueIncrease` at `ShopManager.Awake`.

**Change money earned (host).** Prefix/postfix the `SemiFunc.StatSetRunCurrency` call sites in `ExtractionPoint`
(`StateComplete`, `StateTaxReturn`), or adjust `RoundDirector` haul. Currency unit is $1000.

**More/fewer valuables (host).** Patch `ValuableDirector.SetupHost` inputs: the `*MaxAmountCurve*` fields or the private
`totalMaxAmount` (50) before setup.

**Custom player stat / upgrade (all).** Add a dictionary to `StatsManager.dictionaryOfDictionaries` on every client (in
`StatsManager.Start` postfix) so the game saves and syncs it ([stats-and-saves.md](stats-and-saves.md)); apply the effect
where the matching vanilla upgrade is applied ([player.md](player.md)). Consider REPOLib's upgrade API instead.

**HUD message (local).** `SemiFunc.UIFocusText` / `UIBigMessage` ([ui-and-debug.md](ui-and-debug.md)).

**React to valuable damage.** Postfix `PhysGrabObjectImpactDetector.BreakRPC` (all; has `valueLost`, contact point).

**Make enemies investigate a point (host).** `SemiFunc.EnemyInvestigate(position, radius)`.

**Spawn something networked (host).** `PhotonNetwork.InstantiateRoomObject(resourcePath, ...)` in multiplayer,
`Object.Instantiate(prefabRef.Prefab, ...)` in singleplayer; mirror `LevelGenerator.EnemySpawnObject`.
