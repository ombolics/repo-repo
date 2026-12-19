# Enemies (monsters)

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18; display-name mapping from the game's own
`StreamingAssets/Localizations/Default/HUD.tsv` (`ENEMY.*` keys) and the `EnemyParent.enemyName` values in
`resources.assets`. Own words; names exact.

## Name mapping (display name -> code)

Prefab = `Enemy - <X>` (resource), AI class = `Enemy<X>` (plus `<X>Anim`, `<X>Visuals`, ... helpers). Localization key `ENEMY.<X>`.

| Display name | Prefab / AI class | | Display name | Prefab / AI class |
|---|---|---|---|---|
| Animal | `Animal` / `EnemyAnimal` | | Hidden | `Hidden` / `EnemyHidden` |
| Apex Predator | `Duck` / `EnemyDuck` | | Huntsman | `Hunter` / `EnemyHunter` |
| Banger | `Bang` / `EnemyBang` (+`EnemyBangDirector`) | | Loom | `Shadow` / `EnemyShadow` |
| Bella | `Tricycle` / `EnemyTricycle` | | Mentalist | `Floater` / `EnemyFloater` |
| Birthday Boy | `Birthday boy` / `EnemyBirthdayBoy` | | Oogly | `Oogly` / `EnemyOogly` |
| Bowtie | `Bowtie` / `EnemyBowtie` | | Peeper | `Ceiling Eye` / `EnemyCeilingEye` |
| Chef | `Tumbler` / `EnemyTumbler` | | Pony | `Snatcher` / `EnemySnatcher` |
| Cleanup Crew | `Bomb Thrower` / `EnemyBombThrower` | | Reaper | `Runner` / `EnemyRunner` |
| Clown | `Beamer` / `EnemyBeamer` | | Robe | `Robe` / `EnemyRobe` |
| Elsa | `Elsa` / `EnemyElsa` | | Rugrat | `Valuable Thrower` / `EnemyValuableThrower` |
| Gambit | `Spinny` / `EnemySpinny` | | Shadow Child | `Thin Man` / `EnemyThinMan` |
| Gnome | `Gnome` / `EnemyGnome` (+`EnemyGnomeDirector`) | | Spewer | `Slow Mouth` / `EnemySlowMouth` |
| Headgrab | `Head Grabber` / `EnemyHeadGrabber` | | Tick | `Tick` / `EnemyTick` |
| Headman | `Head` / `EnemyHeadController` (+ many `EnemyHead*`) | | Trudge | `Slow Walker` / `EnemySlowWalker` |
| Heart Hugger | `Heart Hugger` / `EnemyHeartHugger` | | Upscream | `Upscream` / `EnemyUpscream` |

30 localized monsters. `EnemyVirus` exists in code with a prefab but no localized name: unreleased/WIP. Banger and Gnome
spawn as groups (one `EnemySetup` with several `spawnObjects` plus a "Director" object).

## Building blocks

- **`EnemySetup`** (ScriptableObject, "Enemy - X"): what one pick spawns. `spawnObjects` (list of `PrefabRef`), `rarityPreset`
  (`RarityPreset.chance`, default 100), `levelsCompletedCondition` + `levelsCompletedMin/Max` (only eligible within that
  range), `runsPlayed` (only eligible once the **host's** profile has played that many runs: `DataDirector` setting
  `RunsPlayed`, read on the host during picking; a fresh host sees fewer monster types), `status` WIP/Finalized.
- **`EnemyParent`** (prefab root): `enemyName`, `difficulty` (`Difficulty1..3` = the wiki's danger level),
  `SpawnedTimeMin/Max`, `DespawnedTimeMin/Max`, `actionMultiplier`, `EnableObject` (whole visible enemy, toggled on
  spawn/despawn), `firstSpawnPoint`, `playerClose`/`playerVeryClose`, `forceLeave`.
- **`Enemy`** (child): `Type` (`EnemyType` VeryLight..VeryHeavy, the weight class that decides what can stun/levitate it),
  `CurrentState` (`EnemyState`: None, Spawn, Roaming, ChaseBegin, Chase, ChaseSlow, ChaseEnd, Investigate, Sneak, Stunned,
  LookUnder, Despawn), and optional components with `HasX` flags: `Vision`, `PlayerDistance`, `OnScreen`, `PlayerRoom`,
  `Rigidbody` (`EnemyRigidbody`, grab interaction), `NavMeshAgent`, `Health` (`EnemyHealth`), `Jump`, `Grounded`, and the
  shared state components `StateInvestigate`, `StateChase`, `StateChaseBegin`, `StateStunned`, `StateSpawn`, `StateDespawn`,
  `StateLookUnder`. The `Enemy<X>` class is the monster's own brain (usually its own `State` enum and `Update` switch). Exception:
  Headman (`EnemyHeadController`) has no own state enum and runs on the shared `EnemyState*` components.
- Useful `Enemy` methods: `SetChaseTarget(PlayerAvatar)`, `DisableChase(time)`, `Freeze(time)`, `TeleportToPoint(min, max)`,
  `IsStunned()`, `OverrideType(type, time)`.

## Picking (host, once per level; see [run-and-levels.md](run-and-levels.md) for when)

`EnemyDirector.AmountSetup()`:
1. How many of each danger level: `amountCurve{1,2,3}_1` evaluated at `RunGetDifficultyMultiplier1` (levels 0-9); from
   level 10 on `amountCurve{1,2,3}_2` at `RunGetDifficultyMultiplier2`. (Curves are data on the `EnemyDirector` object; the
   numbers are not in code.)
2. Picks, in order: all danger-3 slots, then danger-2, then danger-1, each via `PickEnemies(enemiesDifficultyN)`.
3. `PickEnemies`: shuffle; for each **eligible** setup draw `Random.Range(0, max(1, chance - 30 x timesInRecentHistory -
   10 x timesAlreadyPickedThisLevel))`; the **highest draw wins**. So repeats are discouraged but not forbidden.
   Recent history = `RunManager.enemiesSpawned`, a cross-level list: `GetEnemy` adds each picked setup (up to 2 copies,
   max 4 total) and each level removes one copy per type (`EnemiesSpawnedRemoveStart/End`).
4. `totalAmount` = sum; `LevelGenerator` calls `GetEnemy()` that many times and spawns each at the level point furthest
   from the truck.
5. Despawn-time scaling (`despawnedTimeMultiplier`) from `despawnTimeCurve_1/2` at later levels.

**Ban/replace a monster:** prefix `EnemyDirector.AmountSetup` and filter `enemiesDifficulty1/2/3` (host only). Never leave a
list empty (a `null` pick breaks spawning). Add a custom monster: add an `EnemySetup` to one of these lists (REPOLib does
this) and make sure its prefab resolves through `PrefabRef` on every client.

## Spawn / despawn cycle (host, `EnemyParent.Logic`)

- After level start every enemy is **despawned**, then spawns after 2-5 s at its `firstSpawnPoint` (far from the truck).
- Spawned for `SpawnedTimeMin..Max` (timer pauses while a player is close); then despawns (state `Despawn`, `EnableObject`
  off) for `DespawnedTimeMin..Max` x `despawnedDecreaseMultiplier` x `despawnedTimeMultiplier`, then respawns elsewhere.
  `despawnedDecreaseMultiplier` shrinks every `despawnedDecreaseMinutes`: the longer you stay, the faster they come back.
- Killed (`EnemyHealth` reaches 0): despawns, may drop an enemy valuable (`AssetManager.enemyValuableSmall/Medium/Big` by
  difficulty, max `spawnValuableMax` = 3 drops), and stays away 3x longer. Enemies are not removed for good.
- `spawnIdlePauseTimer` (2-3 min scaled by difficulty, sometimes much shorter): an early grace period.
- **"Action" pressure:** `EnemyDirector.Update` accumulates `enemyActionAmount` while spawned enemies share a room with a
  player (danger 1: 0.5/s, 2: 1/s, 3: 2/s, x `actionMultiplier`). Over 120 -> all spawned enemies get `forceLeave` and an
  investigate point far from players. This is the "monsters back off after a while" rule.
- **All extractions done:** enemies respawn quickly and are steered first to the start room (truck), then to rooms with
  players (`SemiFunc.EnemyInvestigate` / `SetInvestigate`).

## Damage and stun

- `EnemyHealth`: `health` (default 100), `damageResistance`, impact damage from thrown/hit objects
  (`impactLight/Medium/HeavyDamage`, `objectHurt*`). `Hurt(damage, direction)` is host-authoritative (see
  [networking.md](networking.md)); `Death` -> `DeathRPC`. `Heal(amount)` exists.
- Grab stun (`EnemyRigidbody`): players grabbing an enemy must displace it by `grabForceNeeded` for `grabTimeNeeded`
  (several grabbers speed this up, x1.5 per extra player); then `grabStrengthTimer` holds it and, if `grabStun`, keeps it
  `Stunned`. Grab-strength upgrades raise the player's pull, which is why heavier monsters need more upgrades.
  Items use `Enemy.Type` thresholds (e.g. levitation works below `VeryHeavy`, some effects below `Heavy`).
- `SemiFunc.EnemyInvestigate(position, radius)` makes nearby spawned enemies (that have `StateInvestigate`) walk to a point:
  the noise mechanic.
