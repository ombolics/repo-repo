# UI, input, audio, localization, debug tools

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact.

## HUD and on-screen messages

- UI elements derive from `SemiUI` (34 types: spring shake, flash, show/hide). Most are singletons: `HUD`, `HealthUI`,
  `EnergyUI`, `HaulUI`, `GoalUI`, `CurrencyUI`, `InventoryUI`, `MissionUI`, `BigMessageUI`, `ItemInfoUI`, `StatsUI`,
  `MoonUI`, `LoadingUI`, `ChatUI`, `TruckScreenText` (the truck's text screen), `WorldSpaceUIParent` (floating "-$" texts).
- Simple messages from a mod (local only, no networking):
  - `SemiFunc.UIBigMessage(text, emoji, size, colorMain, colorFlash)` -> `BigMessageUI`.
  - `SemiFunc.UIFocusText(text, colorMain, colorFlash, time)` -> `MissionUI` (the line under the crosshair).
  - `SemiFunc.UIItemInfoText(itemAttributes, text)`.
- Hide parts of the HUD for one frame: `SemiFunc.UIHideHealth/Energy/Haul/Goal/Currency/Inventory/Aim/...`
  (call every frame while hidden).
- Loading screen: see [run-and-levels.md](run-and-levels.md).

## Menus

- `MenuManager.instance`: page stack. `PageOpen(MenuPageIndex)`, `PageCloseAll`, `PagePopUp(...)`,
  `PagePopUpTwoOptions(...)`, `PagePopUpTextInput(...)`, `PagePopUpScheduled(...)` (shown when safe, e.g. disconnect
  messages). `MenuPageIndex`: Main, Escape, Settings*, Lobby, PopUp, Color, Saves, Password, Regions, ServerList,
  PublicGameChoice, Moons, Cosmetics, ...
- Pages are `MenuPage` prefabs with `MenuButton`, `MenuSlider`, `MenuElement*` components. Building new pages in code is
  painful; community library **MenuLib** exists for that. For simple mod settings prefer BepInEx config (+ a config UI mod).

## Chat and TTS

- `ChatManager.instance`: local chat box. `ForceSendMessage(text)` sends as the local player (their Semibot speaks it with
  TTS through `PlayerVoiceChat`/`TTSVoice`). `ChatManager` also handles "possessed" chat (enemy effects).
- The chat box doubles as the command line (`DebugCommandHandler`, below).

## Input

- Game actions: `InputKey` enum (Movement, Jump, Interact, Push, Pull, Menu, Chat, Map, Grab, Rotate, Crouch, Tumble,
  Sprint, Inventory1-3, PushToTalk, Expression1-6, Vehicle*, ...). Read with `SemiFunc.InputDown/InputHold/InputUp(key)`,
  `SemiFunc.InputMovement()`. `InputManager.instance` owns the Unity Input System actions and rebinding.
- Before reacting to a custom key, check `SemiFunc.NoTextInputsActive()` (chat/menus) and that `MenuManager` has no page open.

## Audio

- `Sound` (serializable class, not a component): `Sounds` (clips), volume/pitch/falloff settings, `Play(position)`,
  `PlayLoop(...)`, `Stop()`. Most behaviours expose `public Sound ...` fields; play your own by building a `Sound` with your
  clips and an `AudioManager` mixer group.
- `AudioManager.instance.SetSoundSnapshot(...)` (Off, On, CutsceneOnly, Spectate), `MusicManager`, `LevelMusic`,
  `ConstantMusic`, `AudioScare`. `SemiFunc.EnemyInvestigate` is the *gameplay* side of noise.

## Localization

- Unity Localization tables plus **TSV overrides**: when the "custom translations" setting is on,
  `LocalizationManager.LoadLocalizationOverrides` reads every `*.tsv` in `REPO_Data/StreamingAssets/Localizations/`.
  The English source files are in `.../Localizations/Default/` (`HUD.tsv`, `Menu.tsv`, `Game.tsv`, `Input.tsv`, ...), keys like
  `ENEMY.DUCK`. Handy as an **authoritative list of display names** (see [enemies.md](enemies.md)).
- `LocalizedAsset` fields (e.g. `Level.NarrativeNameLocalized`, `EnemyParent.enemyNameLocalized`) with
  `GetLocalizedString()`; code falls back to the plain string field.

## Debug tools (for testing our mods)

- `DebugCommandHandler` registers chat commands. Without developer flags only these work in normal chat: `help`,
  `cinematic` (hide HUD), `greenscreen`, `hideitemlabels`, `hidegrabber`, `logs` (open Player.log), `saves` (open saves folder),
  `configreload`.
- Developer-only commands (need `PlatformManager.instance.developerFlags.debug_console`, which normally comes from Unity
  Remote Config for the developers): `spawn`, `cash`, `upgrade`, `health`, `energy`, `godmode`, `revive`, `level`,
  `levelnum`, `module`, `startroom`, `noenemies`, `despawnenemies`, `enemyspawnclose`, `enemyspawnidle`, `noaggro`, `freecam`,
  `slow`, `fps`, `overlay`, `networkstats`, `networkthrottle`, `maxplayers`, `wip`, `cosmetic`, `resetmetaprogress`, ...
  They run in the separate debug console (`DebugConsoleUI`, key backquote, gamepad Select; commands registered with the
  default `debugOnly` only execute there, not in normal chat), and the console opens only while the flag is on. Remote Config
  can reset the flag after startup. The dev-only [`mods/RepoDevTools`](../../mods/RepoDevTools/README.md) sets it locally
  (config `UnlockDebugConsole`, off by default); never ship that in a released mod.
- Other dev switches seen in code: `EnemyDirector.debugEnemy/debugNoVision/debugEasyGrab/...`, `ValuableDirector.valuableDebug`,
  `LevelGenerator.DebugModule/DebugAmount/DebugNoEnemy`, `RoundDirector.debugLowHaul`, `DebugComputerCheck` (editor),
  `GameManager.IsWIPActive(WIPTypes.Enemy/Level/Module/Valuable/Item/Cosmetic)` (prefer WIP content).
- Logs: `%USERPROFILE%\AppData\LocalLow\semiwork\Repo\Player.log` (Unity) and `<game>/BepInEx/LogOutput.log` (BepInEx).
  The game logs `VERSION: vX.Y.Z` at start (`BuildManager`).
