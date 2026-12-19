# Player (Semibot): avatar, movement, health, grab beam, upgrades

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact. Default numbers below are
**code defaults**; prefabs can override them (e.g. the wiki's base stamina 40 vs code default `EnergyStart = 100`), so read
live values in game before relying on one.

## Objects

| Type | One per | Job |
|---|---|---|
| `PlayerAvatar` | player (networked, `photonView`) | Identity and state of a player on every machine: `playerName`, `steamID`, `isLocal`, `isDisabled` (dead/out), `deadSet`, `isCrouching/isSprinting/isMoving/isTumbling`, refs `physGrabber`, `playerHealth`, `tumble`, `voiceChat`, `RoomVolumeCheck`. `PlayerAvatar.instance` = local player. All players: `GameDirector.instance.PlayerList` or `SemiFunc.PlayerGetAll()`. |
| `PlayerController` | local machine | The local player's movement and stamina: `MoveSpeed`, `SprintSpeed`, `CrouchSpeed`, `JumpForce`, `JumpExtra`, `CustomGravity`, `EnergyStart`/`EnergyCurrent`/`EnergySprintDrain`, `Crouching`, `Crawling`, `Sliding`. `PlayerController.instance.playerAvatarScript` = local `PlayerAvatar`. |
| `PlayerHealth` | player | `health`, `maxHealth` (100), `godMode`, `Hurt`, `Heal`, `HurtOther`, `HealOther`, `InvincibleSet`. |
| `PhysGrabber` | player | The grab beam: `grabRange` (4), `grabReleaseDistance` (8), `grabStrength` (1), `throwStrength`, `grabbed`, `physGrabBeamActive`, `isRotating`. |
| `PlayerTumble` | player | Tumble (ragdoll/roll) mode, `tumbleLaunch`, wings/climb upgrades. |
| `PlayerDeathHead` | player | The head left behind on death; carried to the truck/extraction to revive. |
| `PlayerVoiceChat` | player | Photon Voice, proximity chat, TTS (`TTSVoice`). |

## Authority (unusual: the player owns their own health)

- `PlayerHealth.Hurt` only runs on the machine that **owns** the avatar (`photonView.IsMine`) and only in `GameDirector`
  state `Main`; it ignores damage while invincible, dead or `godMode`. Others damage a player through `HurtOther` (RPC to
  all, owner applies). **Saving grace:** a hit of <= 25 at 6-20 HP leaves you at 1-4 HP instead of killing you.
- Death: `PlayerAvatar.PlayerDeath(enemyIndex)` -> `PlayerDeathRPC` (`deadSet`, then `isDisabled`), local `GameDirector`
  goes to `Death` then spectate. `Revive(revivedByTruck)` brings the player back at the head's position (truck revive
  heals via `TruckHealer`).
- Host checks "everyone disabled" -> arena (see [run-and-levels.md](run-and-levels.md)).
- Movement is client-authoritative (owner moves, others receive via serialize view).

## Upgrades

Upgrade items (`ItemUpgradePlayer*`, item type `player_upgrade`) call `PunManager.UpgradePlayerX(steamID)` from
`ItemUpgrade.PlayerUpgrade` (runs on every client, the toggle is synced). Each call increments
`StatsManager.playerUpgradeX[steamID]` and applies the effect immediately (`Update...RightAway`):

| Stats key | Display | Effect per level (code) |
|---|---|---|
| `playerUpgradeHealth` | Health | `maxHealth += 20` (and heal 20 locally) |
| `playerUpgradeStamina` | Stamina | `EnergyStart += 10` (local) |
| `playerUpgradeSpeed` | Speed | `SprintSpeed += 1` (local) |
| `playerUpgradeStrength` | Strength | `physGrabber.grabStrength += 0.2` |
| `playerUpgradeThrow` | Throw | `physGrabber.throwStrength += 0.3` |
| `playerUpgradeRange` | Range | `physGrabber.grabRange += 1` |
| `playerUpgradeExtraJump` | Extra Jump | `JumpExtra += 1` (local) |
| `playerUpgradeLaunch` | Tumble Launch | `tumble.tumbleLaunch += 1` |
| `playerUpgradeTumbleClimb` | Tumble Climb | `upgradeTumbleClimb += 1` |
| `playerUpgradeTumbleWings` | Tumble Wings | `upgradeTumbleWings += 1` |
| `playerUpgradeCrouchRest` | Crouch Rest | `upgradeCrouchRest += 1` |
| `playerUpgradeMapPlayerCount` | Map Player Count | `upgradeMapPlayerCount += 1` |
| `playerUpgradeDeathHeadBattery` | Death Head Battery | `upgradeDeathHeadBattery += 1` |

On a new level each component re-reads its level from `StatsManager` when it starts (e.g. `PlayerHealth.Fetch`:
`maxHealth = 100 + StatsManager.GetPlayerMaxHealth(steamID)`); `StatsManager.FetchPlayerUpgrades(steamID)` returns all
`playerUpgrade*` levels of a player. The `Update...RightAway` methods only exist so a pickup shows instantly. The list of upgrade
dictionaries and display names is built in `StatsManager.Start` (`upgradesInfo`); new upgrade types need an entry there
(REPOLib has helpers). Negative values are allowed (the methods clamp the stored level at 0).

## Useful hooks

- Local player ready / level playable: `GameDirector` reaching `Main`, or `PlayerAvatar.LoadingLevelAnimationCompleted`.
- Damage to the local player: prefix `PlayerHealth.Hurt` (runs on the owner only).
- Deaths: `PlayerAvatar.PlayerDeathRPC` (all machines), revives: `PlayerAvatar.ReviveRPC`.
- Grab: `PhysGrabber` (local beam), `PhysGrabObject.playerGrabbing` (who holds an object), `SemiFunc.PhysGrabObjectIsGrabbed`.
