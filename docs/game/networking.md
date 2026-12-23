# Networking (Photon PUN 2) in the game code

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact.

## Model

- Photon PUN 2 rooms; Steam lobbies are only used for matchmaking/invites (`SteamLobbyManager`, `RunManagerPUN`).
- **The master client (host) is the authority** for game state: level choice, generation, enemy AI decisions, damage,
  valuables, money, upgrades. Clients mostly display what the host tells them, plus own their own player movement.
- **No host migration.** `NetworkManager.OnMasterClientSwitched` shows "Host disconnected" and forces everyone out of the
  room. A mod never has to handle "the host changed mid-run".
- Singleplayer does **not** use an offline Photon room: `GameManager.gameMode == 0` and code calls the RPC method directly.
  That is why the game wraps everything in `SemiFunc.IsMultiplayer()` checks. A mod must handle both paths.
- Scene changes: host calls `PhotonNetwork.LoadLevel("Reload")` with `AutomaticallySyncScene`, clients follow.
- Networked prefabs are instantiated through `PhotonNetwork.InstantiateRoomObject(resourcePath, ...)` (enemies, valuables,
  items) using a custom `IPunPrefabPool`, `MultiplayerPool`, installed by `LevelGenerator.Start`. Prefabs are referenced by
  `PrefabRef` (a `Resources` path, optionally inside an `AssetBundle` with path prefix `AssetBundles/<bundle>/`). In
  singleplayer the same `PrefabRef.Prefab` is loaded and `Object.Instantiate`d. **This is how REPOLib-style content mods
  get their prefabs spawned: the prefab must be resolvable by its resource path on every client.**

## Authority checks you will see everywhere

| Helper | True when |
|---|---|
| `SemiFunc.IsMasterClientOrSingleplayer()` | singleplayer, or multiplayer and this machine is host. "May I change game state?" |
| `SemiFunc.IsMasterClient()` | multiplayer **and** host (false in singleplayer!) |
| `SemiFunc.IsNotMasterClient()` | multiplayer and not host |
| `SemiFunc.IsMultiplayer()` / `GameManager.Multiplayer()` | `gameMode == 1` |
| `SemiFunc.MasterOnlyRPC(info)` | singleplayer, or the RPC was sent by the master client. Used at the top of most `[PunRPC]` bodies |
| `SemiFunc.OwnerOnlyRPC(info, view)` | singleplayer, or sender owns the PhotonView (player-owned objects) |
| `SemiFunc.MasterAndOwnerOnlyRPC(info, view)` | either of the above |

The RPC guards silently ignore RPCs from the wrong sender (they only log in debug builds). So **a client-side mod cannot
make the host do things by sending the game's own RPCs**; host-authoritative features must run on the host.

## The standard pattern (how the game does a networked action)

1. Public method (e.g. `EnemyHealth.Hurt`) starts with an authority check: only the host continues.
2. Host computes the result.
3. Singleplayer: call `XxxRPC(...)` directly. Multiplayer: `photonView.RPC("XxxRPC", RpcTarget.All, ...)`.
4. `[PunRPC] XxxRPC(..., PhotonMessageInfo _info = default)` first checks `SemiFunc.MasterOnlyRPC(_info)`, then applies the
   visible effect on every machine.

Rough RPC usage across the assembly: ~690 `[PunRPC]` methods in ~180 types; targets used: `All` (most), `Others`,
`MasterClient` (client asks host), `AllBuffered`/`OthersBuffered` (late joiners must see it: level, generation steps).
~25 types stream continuous state with `IPunObservable.OnPhotonSerializeView` (player/enemy/physics positions).

## Hubs

- `PunManager` (one per scene, has a PhotonView): shop sync (`ShopUpdateCost`, `UpdateShoppingListRPC`), item spawning
  (`SpawnItem`, `SpawnShopItem`, `TruckPopulateItemVolumes`), **stats** (`UpdateStat`, `SetRunStatSet`, `SyncAllDictionaries`,
  `ReceiveSyncData`), and every **upgrade** (`UpgradePlayerHealth`, `UpgradePlayerEnergy`, `UpgradePlayerGrabStrength`,
  `UpgradePlayerSprintSpeed`, ... each with an `Update...RightAway` RPC to apply it immediately).
- `RunManagerPUN`: `UpdateLevelRPC` (OthersBuffered: tells clients which `Level` is next), `AllPlayersDeadRPC`, Steam lobby join.
- `LevelGenerator` PhotonView: generation steps (`ModuleAmountRPC`, `ModulesReadyRPC`, `ItemSetup`, `EnemySpawnTargetRPC`,
  `EnemyReadyAllRPC`, `GenerateDone`, `PrefabsLoadRPC`, `NavMeshSetupRPC`). Clients report readiness; host waits for all.
- `NetworkManager`: `PlayerSpawnedRPC`, `AllPlayerSpawnedRPC`, `OnPlayerEnteredRoom/LeftRoom`, `KickPlayer`, `BanPlayer`,
  `DestroyRunObjects`, loading-screen watchdog (`StuckInLoading` -> forced leave).

## What this means for our mods (decide per feature, write it in the mod README)

- **Host-only feature** (changes rules: enemy pool, prices, quota, spawn counts): patch the host path (after the
  `IsMasterClientOrSingleplayer` check, or the method only the host calls, e.g. `LevelGenerator` host branch,
  `EnemyDirector.AmountSetup/GetEnemy`). The game's own RPCs then carry the result to vanilla clients. Works even if
  clients do not have the mod, as long as no new prefab/asset is needed.
- **Every-client feature** (UI, visuals, local input): patch the RPC body or local `Update`, never assume host.
- **Custom sync**: our own data needs our own channel (a PhotonView on our object, `RaiseEvent`, or room properties via
  `SemiFunc.SetCurrentRoomProperty`). Never reuse a game RPC name with new arguments. Vanilla clients must not break.
- Test both `gameMode` 0 and 1: singleplayer skips RPCs entirely.
