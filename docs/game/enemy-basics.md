# Enemies, NavMesh and player damage (basics)

**Source and confidence.** Read with ILSpy's decompiler engine from the installed game **0.5.4** (`Assembly-CSharp.dll`),
2026-12-22, then checked by compiling the monster kit against it. Member names and meaning only, in our own words;
what is written about *behaviour* comes from reading the method bodies. Nothing here was observed in a running game.
Items marked "unverified" were not read.

## How an enemy is put together

| Type | Members worth knowing | Meaning |
|---|---|---|
| `EnemyParent` | `Enemy`, `enemyName`, `difficulty`, `SetupDone`, `Spawned`, `Despawn`, spawn/despawn timers | The root object of an enemy prefab: spawn/despawn bookkeeping. The registered enemies live in `EnemyDirector.enemiesSpawned`. |
| `Enemy` | `CurrentState`, `NavMeshAgent`, `Rigidbody`, `Health`, `Vision`, `PlayerDistance`, `TargetPlayerAvatar`, `KillLookAtTransform`, `CenterTransform`, `SetChaseTarget`, `Freeze`, `DisableChase`, `OverrideType` | The shared brain stub. Behaviour classes (one per monster) read it and drive the states. `KillLookAtTransform` is what the camera looks at after this enemy kills a player. |
| `EnemyNavMeshAgent` | `Agent`, `SetDestination`, `Warp`, `Stop`, `Disable`, `OverrideAgent`, `CanReach`, `OnNavmesh`, `CalculatePath` | A thin wrapper around Unity's `NavMeshAgent`: adds stop/disable timers and speed overrides. It turns Unity's own rotation off (`updateRotation` false) and only enables the agent on the host (or in singleplayer); clients get the position over the network. |
| `EnemyHealth` | `Hurt(damage, direction)`, `healthCurrent` | Damage taken by an enemy (used by the game's hurt colliders when a player or object hits it). |
| `EnemyDirector` | `enemiesSpawned`, `enemiesDifficulty1/2/3`, `PickEnemies` | Picks which enemies a level gets (see [run-and-levels.md](run-and-levels.md)). |

Enemies are networked through Photon (`Enemy` is a `MonoBehaviourPunCallbacks` with a `PhotonView`). A purely local
object, like the monsters of `mods/MonsterKit`, has none of this and is invisible to other players and to the game's enemy logic.

## NavMesh

- The level's NavMesh is **built at runtime** while the level generates; `LevelGenerator.Instance.NavMeshReady` says when it
  exists. `EnemyNavMeshAgent` waits for that flag before enabling its agent. Before it is true there is nothing to sample.
- The game samples and validates with the default agent type and "all areas" (`-1`), so `NavMesh.SamplePosition(pos, out hit,
  range, NavMesh.AllAreas)` is the matching query for a mod.
- A plain `NavMeshAgent` added to a mod object works with that data if it sits on the mesh (use `Warp` after sampling and check
  `isOnNavMesh`). Setting `updateRotation = false` and turning the model yourself is what the game does too.

## Hurting the local player

`PlayerAvatar.instance` is the local player; `PlayerAvatar.playerHealth` is its `PlayerHealth`.

`PlayerHealth.Hurt(int damage, bool savingGrace, int enemyIndex = -1, bool hurtByHeal = false)` is public. It silently does
nothing when any of these holds: the player's `invincibleTimer` is running (the game sets it, for example, after a revive), `damage <= 0`, the object is
not the local player's in multiplayer (`photonView.IsMine` false), the player is already dead (`deadSet`), `godMode` is on, or
`GameDirector.instance.currentState` is not `Main` (so not during loading, the outro, the shop result and so on).

What it does when it goes through:

1. Subtracts the damage. With `savingGrace` true, a hit of at most 25 that would kill a player who has between 6 and 20 health
   leaves them at 1-4 health instead (the game's own hurt colliders pass `true`).
2. Health at or below 0 -> `PlayerAvatar.PlayerDeath(enemyIndex)`, which (in multiplayer) is an RPC to everyone.
3. Otherwise plays the camera glitch (a longer one from 25 damage up), writes health to the stats, tells other clients through
   `UpdateHealthRPC` and flashes the player red.

**What `enemyIndex` means.** It is the position of the hurting enemy's `EnemyParent` in `EnemyDirector.enemiesSpawned`
(`SemiFunc.EnemyGetIndex(enemy)` computes it and returns `-1` for "no such enemy"; `SemiFunc.EnemyGetFromIndex(-1)` returns
null). `PlayerDeathRPC` uses it only to find the enemy's `KillLookAtTransform` for the death camera, and `Hurt` also uses it to
ignore damage from the enemy that currently holds the player in a cocoon. With `-1` both are skipped and nothing is looked up,
so **`-1` is the safe value for damage that does not come from a registered enemy.** A made-up positive index could point at a
different, real enemy and make the death camera look at it.

`PlayerHealth.health` and `maxHealth` are `internal` (not public) in the installed game; the stripped GameLibs package shows
them as public. Mods in this repo read such fields by reflection through a small `GameFields` class so that the same code
compiles against both.

## Explosions

Read from game 0.5.4, 2026-12-22; not seen running.

- `ParticleScriptExplosion` is a component that holds an `ExplosionPreset` (colours and the small/medium/big explosion sounds,
  plus a force multiplier). Its public `Spawn(position, size, damage, enemyDamage, forceMulti, ...)` does everything: picks
  the sound by size (under 0.25 small, under 0.5 medium, else big), shakes the camera by distance, instantiates the prefab
  `Effects/Part Prefab Explosion` locally, and hands it the numbers.
- The prefab (`ParticlePrefabExplosion`) turns on a `HurtCollider` (the same component that hurts players with a swinging
  object) for about half a second: full damage in the first 0.2 s inside a collider of `size`, then no player damage but a
  collider twice as wide with a quarter of the force. Damage of 50 or more breaks things heavily, 15 or more medium. The hurt
  collider is also what tumbles and pushes players and physics objects; `enemyDamage` is the damage to the game's own monsters.
- The game's explosive grenade calls it with size 1.2, player damage 75, enemy damage 160, force 4. `playerCausingHurt`
  decides who gets the blame (kill credit and "ruckus" for the monsters); left empty, nobody does.
- `ParticleScriptExplosion` is created at runtime from a mod object by adding the component and assigning `explosionPreset`;
  a preset can be taken from any already loaded `ParticleScriptExplosion` in the level (grenades, explosive valuables) or from
  `Resources.FindObjectsOfTypeAll<ExplosionPreset>()`. Spawning is local: it does not call an RPC, so other players see nothing.
- `BarrelValuable` is a networked valuable trap that explodes after a number of hits, using the same call. Unverified: how to
  instantiate it locally without a `PhotonView` problem, so the prototype throws a plain placeholder cylinder instead.

## Playing sounds

Read from game 0.5.4, 2026-12-22; not heard running.

- `Sound` is a plain serializable class (not a component): `Sounds` (array of clips, one is chosen at random per play), `Volume`
  and `VolumeRandom`, `Pitch` and `PitchRandom`, `SpatialBlend`, `FalloffMultiplier`, offscreen volume/falloff, and `Type`.
  A mod can create one with `new Sound { ... }` and fill those fields.
- `Play(Vector3 position, ...)` instantiates a prefab from `AudioManager.instance` that depends on `Type` (`AudioManager.AudioType`:
  Default, HighFalloff, Footstep, MaterialImpact, Cutscene, AmbienceBreaker, LowFalloff, Global, HigherFalloff, Attack,
  Persistent). The prefab carries the mixer group and the distance curve, which is how a sound follows the player's volume
  settings. It sets the clip, volume, pitch and spatial blend, starts a low-pass check (muffling behind walls) when the sound
  is 3D, plays it and destroys the object after the clip. `Play(Transform follow, ...)` does the same and keeps the sound
  attached to the transform. Both need `AudioManager.instance`, so they only work once the game has started.
- Which `AudioType` suits which sound was guessed from the names (footsteps -> Footstep, shouts -> HighFalloff, punches ->
  Attack); the actual falloff distances were not read.

## Other facts picked up on the way

- `PlayerAvatar.deadSet` (internal) is true once the local player's death was processed. `PlayerAvatar` follows the local
  `PlayerController` transform every frame, so `PlayerAvatar.instance.transform.position` is the local player's position.
- How the game's monsters see, hear, chase and get hurt is in [enemy-behaviour-comparison.md](enemy-behaviour-comparison.md).
