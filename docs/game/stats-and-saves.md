# Run stats, network sync, save files

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact.

## Data model (`StatsManager.instance`, survives scene loads)

All persistent run state is `Dictionary<string, int>`s, registered by name in
`StatsManager.dictionaryOfDictionaries` (in `StatsManager.Start`). Keys inside are **Steam IDs** (per-player data) or
**item asset names** (per-item data) or stat names.

| Dictionary | Keyed by | Holds |
|---|---|---|
| `runStats` | stat name | `level` (levels completed), `currency` (**thousands of $**), `lives`, `chargingStationCharge`, `chargingStationChargeTotal`, `totalHaul`, `saveLevel`, failures, ... |
| `itemsPurchased`, `itemsPurchasedTotal` | item name | Items owned now / ever this run |
| `itemsUpgradesPurchased` | item name | Upgrades bought per upgrade item (drives price increase) |
| `itemBatteryUpgrades`, `itemStatBattery` | item name | Battery upgrades / charge |
| `playerHealth` | Steam ID | Current health carried between levels |
| `playerUpgradeHealth`, `...Stamina`, `...Speed`, `...Strength`, `...Throw`, `...Range`, `...ExtraJump`, `...Launch`, `...TumbleClimb`, `...TumbleWings`, `...CrouchRest`, `...MapPlayerCount`, `...DeathHeadBattery` | Steam ID | Upgrade levels (see [player.md](player.md)) |
| `playerInventorySpot1..3` (+`Taken`) | Steam ID | Inventory (not saved: `doNotSaveTheseDictionaries`) |
| `playerHasCrown` | Steam ID | Crown for last level's top hauler (`SessionManager.CrownPlayer`) |

Other members: `upgradesInfo` (upgrade key -> display name, for UI), `itemDictionary` (all `Item` assets by name),
`playerNames`, `teamName`, `timePlayed`. Accessors: `GetRunStatCurrency/Lives/Level/TotalHaul`, `SetPlayerHealth`,
`GetPlayerMaxHealth`, `ItemPurchase`, `ResetAllStats`, `RunStartStats` (new run defaults: 3 lives, 0 currency, one Power
Crystal, one medium cart). Shortcut helpers in `SemiFunc`: `StatGetRunCurrency`, `StatSetRunCurrency`, `StatSetRunLives`,
`StatGetRunTotalHaul`, `StatSetRunLevel`, `StatSyncAll`, ...

`PunManager.SetRunStatSet(key, value)` / `UpdateStat(dict, key, value)` change a value on the host and broadcast it.

## Network sync

- Host -> clients: `PunManager.SyncAllDictionaries` (full) / `SyncAllDictionariesDelta` (changed only) sends every
  registered dictionary in chunks of 4 as Photon Hashtables to `ReceiveSyncData` (`MasterOnlyRPC`).
- Clients only overwrite dictionaries they **already have registered**; unknown names are skipped. So a mod that adds its
  own dictionary to `dictionaryOfDictionaries` on host and clients gets free sync, and vanilla clients just ignore it.
- `StatsManager.statsSynced` turns true when the final chunk arrives.

## Save files

- Path: `Application.persistentDataPath/saves/<saveName>/<saveName>.es3` (Windows:
  `%USERPROFILE%\AppData\LocalLow\semiwork\Repo\saves`), with rotating `_BACKUP<n>.es3` copies. Easy Save 3, **AES-encrypted
  with a fixed key** that lives in `StatsManager` (do not copy it into docs).
- Saved only by the host, only in **Private** lobbies (`StatsManager.savedLobbyTypes`), at scene switch
  (`SemiFunc.OnSceneSwitch` -> `SaveFileSave`), not after leaving to menus or on game over.
- Contents: `teamName`, `dateAndTime`, `timePlayed`, `playerNames`, `saveVersion` (latest 1), and the whole
  `dictionaryOfDictionaries` minus `doNotSaveTheseDictionaries`; entries equal to a default in `stripTheseDictionaries`
  are dropped.
- **Load keeps unknown dictionaries** (logs a warning and adds them). Consequences for mods:
  - Mod data stored as a registered dictionary is saved and loaded by the game itself.
  - Removing the mod leaves an orphan dictionary in the save: harmless (warning only), the run still loads.
  - A mod that changes vanilla values (e.g. extra currency, upgrade levels) leaves those changes in the save after removal.
    Mention this in the mod README (design checklist item 2).
