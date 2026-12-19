# Modding limits: what we can touch and what we should not

**Source.** Conclusions from the notes in this folder (game **v0.5.4**, Steam build 26893562, 2026-12-18) plus two extra
checks in the code: the Photon matchmaking version string and the player cap. Read this before scoping a new mod or
mechanic (step "fit/risk" in [mod-development-process.md](../mod-development-process.md)).

**Short answer:** nothing in the game blocks modding. There is no anti-cheat, HarmonyX works (Mono backend), and
`ModdedCheck` only labels a modded client (` [MODDED]` after the version, tag on crash reports). The real limits come
from how the game is built: who has authority, where the numbers live, how fast the game changes, and how hard it is to test.

## 1. Network authority decides the scope ([networking.md](networking.md))

- **The host decides game rules.** Game RPCs check the sender (`SemiFunc.MasterOnlyRPC`), so a client-only mod cannot
  change rules for everyone.
- **Exception: each player owns their own avatar.** Health (`PlayerHealth.Hurt` runs only where `photonView.IsMine`) and
  movement/stamina (`PlayerController`, local) are computed on the owner's machine. A host-only mod cannot directly change
  other players' speed, stamina or damage taken. Workaround: the host changes the synced stat dictionaries (e.g. upgrade
  levels) and vanilla clients read them on the next level. Verified for health (`PlayerHealth.Fetch` reads
  `StatsManager`); likely the same for the other upgrades, not checked one by one.
- **New content needs the mod on every client.** New monsters, items, valuables, levels or any networked spawn are
  resolved by resource path (`PrefabRef`); a client without the prefab fails to spawn it. That is what REPOLib solves.
- **Singleplayer has no Photon room**: the game calls the RPC methods directly. Every mod needs testing in both modes.
- **No host migration**: when the host leaves, everyone is thrown out. Nothing to handle, nothing to persist.

## 2. Who meets whom

- Matchmaking only groups clients with the same Photon `AppVersion` = game version title + `.net3`
  (`DataDirector.PhotonVersionGet`). **Mods are not part of it**: a modded host can end up with vanilla players in public
  or random lobbies.
- So a mod that changes rules should say in its README that it is meant for private lobbies with friends who know.
- Player cap: `GameManager.maxPlayers` = 6 and random matchmaking expects 6. More is technically possible (community mods
  do it), but parts of the game are sized for 6 (e.g. shop pricing caps the player count at 6).

## 3. Most numbers are not in the code

The code says *which* AnimationCurve or preset is used; the *values* live in Unity assets: enemies per difficulty
(`EnemyDirector.amountCurve*`), quota multiplier (`RoundDirector.haulGoalCurve*`), valuable amounts
(`ValuableDirector.*MaxAmountCurve*`), item prices (`Value` presets), spawn/despawn times (prefab fields). They can be changed
at runtime, but a baseline needs a dump from the running game: the dev-only `mods/RepoDevTools` plugin writes one, see
[balance-data.md](balance-data.md).
**This is the biggest practical gap for balance mods.**

## 4. Patching limits

- Big flows are coroutines (`LevelGenerator.Generate`, `ValuableDirector.SetupHost`, `RoundDirector.StartRound`): a
  prefix/postfix runs when the coroutine is created, not inside it. Target the plain methods they call
  (`EnemyDirector.AmountSetup`, `ValuableObject.DollarValueSetLogic`, ...). See [patching-cookbook.md](patching-cookbook.md).
- Some logic sits inside very large methods (the ~3300-line `ExtractionPoint` state machine): only a transpiler can change
  the middle, and transpilers break easily on game updates. Prefer hooking state entry/exit.
- One-line helpers (`SemiFunc.IsMultiplayer` and friends) may be inlined by the Mono JIT, so a patch on them may not fire
  everywhere. General Harmony experience, not verified here: patch callers instead.
- Private/internal members: publicizer, HarmonyX field injection (`___field`), or `AccessTools`.

## 5. Fast-moving game

v0.3.2 -> v0.5.4 in about a year, with new systems (`PrefabRef`, scene handoff) and renamed members. After every update:
regenerate `.game-src` (`tools/decompile-game/decompile-game.ps1`), diff the patched methods, check
`BepInEx/LogOutput.log`. Typed `[HarmonyPatch(typeof(...))]` turns renames into build errors, which is what we want.

## 6. Testing

- Multiplayer needs two instances (host + client): two Steam accounts or two machines, and a human playing.
- The game's debug chat commands (`spawn`, `cash`, `godmode`, ...) need a developer flag from remote config; a dev-only
  helper can switch it on locally (never in a released mod). See [ui-and-debug.md](ui-and-debug.md).
- Core logic is unit-tested without the game; everything else needs reviews D/E/F with a human
  ([mod-development-process.md](../mod-development-process.md)).

## What can be touched

| | What | Condition |
|---|---|---|
| 🟢 **Host only, works with vanilla clients** | Monster pool and weights, enemy count, despawn timing, quota, payout, prices, valuable value and amount, level order, upgrade levels via stat dictionaries | Only existing assets; results travel through the game's own RPCs/sync |
| 🟢 **Client only, local effect** | HUD, overlays, info displays, camera, audio, key bindings, quality-of-life, translations (TSV) | Does not change anyone else's game |
| 🟡 **Every client needs the mod** | New content (monster, item, valuable, level, cosmetic), new visible mechanics, own sync channel, movement/stamina changes for everyone | REPOLib for content; own channel (custom PhotonView, `RaiseEvent`, room properties) for sync; vanilla clients must not break |
| 🔴 **Avoid** | Changing the game's RPC signatures or network protocol; breaking the generation "everyone ready" handshakes (stuck in loading, then forced leave); editing save files directly or breaking their encryption; touching Photon/Steam backends (app IDs, servers); rule-changing mods in public lobbies without telling players | Leads to errors, kicks, or ruining other people's games |

Current LoadingPreview ideas are all green: the monster veto is host-only, the loading overlay is local and the enemy list
is available on clients before the level animation ([run-and-levels.md](run-and-levels.md)).
