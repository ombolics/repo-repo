# Game code overview: how R.E.P.O. is put together

**Source.** ILSpy (ICSharpCode.Decompiler 11.3) on the real game, **v0.5.4**, Steam build 26893562, read 2026-12-18.
Everything below is our own summary; method and field names are exact, behaviour is paraphrased. Re-check after a
game update (see [README.md](README.md) for how to regenerate the local source).

## Assemblies

| Assembly | What is in it | Read it? |
|---|---|---|
| `Assembly-CSharp.dll` | All game logic: ~1100 types, almost all in the **global namespace** (no `namespace` line). Ships with a `.pdb`, so decompiled locals keep real names. | yes, this is "the game" |
| `Assembly-CSharp-firstpass.dll` | Third-party plugin code (Audial audio effects, Klattersynth TTS, Steam platform glue). | rarely |
| `PhotonUnityNetworking*.dll`, `PhotonRealtime`, `PhotonVoice*` | Photon PUN 2 + Voice (stock, open source). | use PUN docs |
| `Facepunch.Steamworks`, `Sirenix.*` (Odin), `Unity.*` | Libraries. | no |

Unity **6000.3.28f1** (Unity 6; from `Player.log` "Initialize engine version", build 26893562), Mono backend (so Harmony
works), new Input System, URP-style render texture pipeline. Needs BepInExPack 5.4.2305 or newer: 5.4.21 loads nothing.

Type-name prefixes give a good map of where things are (count of files in the export):
`Enemy*` 146, `Item*` 91, `Menu*` 76, `Player*` 50, `Valuable*` 48, `Debug*` 34, `Semi*` 28 (shared UI/feel components),
`Cosmetic*` 23, `Camera*` 23, `Phys*` 21, `Arena*` 15, `Truck*` 13, `Shop*` 10, `Level*` 10, `Trap*`/`*Trap` ~40.
Huge `TTS*` files are text-to-speech dictionaries, ignore them.

## The singleton managers

Almost every system is a `MonoBehaviour` singleton with `public static X instance` (some use `Instance`), reset to null in a
`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method and set in `Awake`. ~140 of them. The ones a mod will touch:

| Singleton | Lives | Job |
|---|---|---|
| `GameManager.instance` | whole session | `gameMode` (0 = singleplayer, 1 = multiplayer), current game event (Halloween...), WIP flags. `GameManager.Multiplayer()` |
| `RunManager.instance` | whole session (`DontDestroyOnLoad`) | Which `Level` is current, `levelsCompleted`, level lists, choosing the next level, scene reload. See [run-and-levels.md](run-and-levels.md) |
| `StatsManager.instance` | whole session | Run state as string-keyed dictionaries (currency, upgrades, items, ...), save files. See [stats-and-saves.md](stats-and-saves.md) |
| `PunManager.instance` | per scene | Central RPC hub for stats, upgrades, shop and item spawning |
| `NetworkManager.instance` | per scene | Player join/leave, kicking, loading-screen watchdog, destroying run objects |
| `GameDirector.instance` | per scene | Per-level state machine (below), `PlayerList`, main camera |
| `LevelGenerator.Instance` | per scene | Builds the level procedurally. See [run-and-levels.md](run-and-levels.md) |
| `EnemyDirector.instance` | per scene | Picks, tracks and steers enemies. See [enemies.md](enemies.md) |
| `ValuableDirector.instance` | per scene | Spawns valuables. `RoundDirector.instance`: quota/haul/extraction progress. See [valuables-and-extraction.md](valuables-and-extraction.md) |
| `ShopManager.instance`, `ItemManager.instance` | per scene | Shop and items. See [items-and-shop.md](items-and-shop.md) |
| `PlayerController.instance` | per scene | The **local** player's movement. `PlayerAvatar.instance` is the local avatar; every player has a `PlayerAvatar`. See [player.md](player.md) |
| `MenuManager.instance`, `HUD.instance`, `LoadingUI.instance`, `ChatManager.instance` | per scene | UI. See [ui-and-debug.md](ui-and-debug.md) |

Because singletons are re-created per scene, **cache nothing across levels**: read `X.instance` when you need it and
null-check it (menu scenes lack many of them).

## One scene, many levels

Every playable place (lobby/truck, normal levels, shop, arena, tutorial) is the **same Unity scene `Main`**. Changing level
means: pick the next `Level` ScriptableObject in `RunManager`, then reload the scene through a tiny `Reload` scene
(`PhotonNetwork.LoadLevel("Reload")` in multiplayer, so clients follow). `LevelGenerator` then builds the level from the
`Level` asset's module lists. Menus (`MainMenu`, `LobbyMenu`, splash, `LobbyJoin`) are also `Level` assets.
Consequence for mods: "a level started" = a new `LevelGenerator`/`GameDirector` instance, not a new scene name.

## GameDirector: per-level state machine

`GameDirector.currentState` (`gameState` enum), advanced in `Update`:

| State | Meaning | Leaves when |
|---|---|---|
| `Load` | Scene loaded, waiting; sound off. | `SetStart()` (called when generation is done) |
| `Start` | Level generated; plays the loading animation (`LoadingUI.LevelAnimationStart`). For run levels, shop, arena, tutorial it waits for `LoadingUI.levelAnimationCompleted`, then a short timer. | -> `Main`, loading screen hidden, intro sound |
| `Main` | Gameplay. | `OutroStart()` -> `Outro`; local player death -> `Death` |
| `Outro` | Level is ending (fade, HUD hidden). | -> `Result` |
| `Result` / `End` / `EndWait` | Result screen, then loading screen and `PlayerAvatar.OutroDone()`; `RunManager.RestartScene` waits for every player's `outroDone` before reloading. | scene reload |
| `Death` | Local player died: freeze-frame, then spectate. | -> `Main` (spectating), `Revive()` -> `Main` |

Good hook points: `GameDirector.SetStart` (generation finished), the `Start -> Main` transition (player can move),
`RunManager.ChangeLevel` (host decides to leave the level).

## SemiFunc: the game's own helper library

`SemiFunc` is a ~5800-line static class the game uses everywhere. Prefer it over re-implementing, because it also handles
singleplayer vs multiplayer. Groups worth knowing:

- **Authority / network:** `IsMultiplayer`, `IsMasterClient`, `IsNotMasterClient`, `IsMasterClientOrSingleplayer` (the
  "may I decide game state?" check), and RPC sender guards `MasterOnlyRPC(info)`, `OwnerOnlyRPC(info, view)`,
  `MasterAndOwnerOnlyRPC(info, view)`. See [networking.md](networking.md).
- **Where are we:** `RunIsLevel` (a real extraction level), `RunIsShop`, `RunIsLobby` (truck between levels), `RunIsLobbyMenu`,
  `RunIsArena`, `RunIsTutorial`, `MenuLevel` (main/lobby menu or splash), `IsLevelShop(level)`, `IsLevelArena(level)`,
  `RunGetLevelsCompleted`, `MoonLevel`.
- **Difficulty ramps:** `RunGetDifficultyMultiplier1/2/3` are 0..1 ramps over levels completed 0-9, 9-19 and 19-29. Many
  systems (enemy count, valuables, prices) scale with them.
- **Players:** `PlayerGetAll`, `PlayerAvatarLocal`, `PlayerGetNearestPlayerAvatarWithinRange`, `PlayerAvatarGetFromPhotonID`,
  `PlayerAvatarGetFromSteamID`, `PlayerGetName`, `PlayerGetSteamID`, `PlayersAllInTruck`.
- **Level points (navigation nodes):** `LevelPointGet`, `LevelPointsGetAll`, `LevelPointGetFurthestFromPlayer`,
  `LevelPointsGetInStartRoom`, ...
- **Enemies:** `EnemySpawn`, `EnemyInvestigate` (make enemies come to a position), `EnemyGetNearest`, `EnemyForceLeave`,
  `EnemyRoamFindPoint`.
- **Grab/physics:** `PhysGrabObjectIsGrabbed`, `PhysGrabberLocalIsGrabbing`, `PhysFollow*` force helpers, physics materials.
- **Stats:** `StatGetRunCurrency`, `StatSetRunCurrency`, `StatGetRunTotalHaul`, `StatSetRunLives`, `StatSyncAll`, `SaveFileSave`.
- **UI:** `UIBigMessage`, `UIFocusText`, `UIItemInfoText`, `UIShowArrow`, `UIHide*` (hide HUD parts per frame).
- **Input:** `InputDown/InputHold/InputUp(InputKey)`, `InputMovement`, `NoTextInputsActive`.
- **Lifecycle callbacks:** `OnSceneSwitch` (end of a scene: saves on the host), `OnLevelGenDone`, `OnSessionLeave`.
- `Key<Name>`/`DebugUser(User.X)`: developer-only debug keys; ignore.

## Code style of the game (what to expect when reading it)

- Underscore-prefixed parameters (`_damage`), `Impulse` booleans for "do this once on the next frame"
  (`gameStateStartImpulse`), timers counted down in `Update`.
- Authority checks at the **top of the public method** (`if (!SemiFunc.IsMasterClientOrSingleplayer()) return;`), then
  "singleplayer: call the RPC method directly / multiplayer: `photonView.RPC(...)`".
- Many fields are `internal` (accessible from a plugin via Harmony/publicizer or reflection, not directly).
- Long log messages written in lower case with `...` are the developers' own error messages; searching the log for
  them leads straight to the method.
- `ModdedCheck.IsModded()` returns true when BepInEx's Doorstop env var is set, or `0Harmony`/`MelonLoader` is loaded, or
  mod attributes are found. Effect: crash reports are tagged and the version label gets ` [MODDED]` (`BuildName`).
  Nothing is blocked.
