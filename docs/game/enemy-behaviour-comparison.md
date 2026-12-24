# How the game's monsters behave, and what the monster kit has of it

**Source and confidence.** Read with ILSpy's decompiler engine from game **0.5.4** (build 26893562), 2026-12-22 and 23: the shared state classes
(`EnemyStateChase`, `...ChaseSlow`, `...ChaseEnd`, `...Investigate`, `...LookUnder`, `...Roaming`, `...Stunned`), `Enemy`,
`EnemyVision`, `EnemyHealth`, `EnemyDirector.SetInvestigate`, `HurtCollider`, `EnemyParent`, and the state lists of six monsters (`EnemyBombThrower`,
`EnemyRunner`, `EnemyHunter`, `EnemyRobe`, `EnemyTumbler`, `EnemyDuck`); of the other monsters only the list of states and which
shared parts they use. Written in our own words. Numbers that sit in the
prefabs (speeds, timers) are not readable from code; health and damage below are the wiki's and approximate. Nothing was observed in a running game. Companion to
[enemy-basics.md](enemy-basics.md).

## How the game's monsters are built

Every monster has a shared `Enemy` component plus small shared behaviour classes, and most have their own state machine on top.

- **Shared states** (`EnemyState`): Spawn, Roaming, ChaseBegin, Chase, ChaseSlow, ChaseEnd, Investigate, Sneak, Stunned,
  LookUnder, Despawn.
- **Own state machines** (examples): the bomb thrower has Spawn, Idle, Roam, Investigate, Notice, GotoPlayer, BackAwayPlayer,
  BackAwayHead, Attack, Melee, Stun, Leave, Despawn. The hunter has Aim, Shoot, ShootEnd, InvestigateWalk. The tumbler has
  Notice, MoveToPlayer, Tell, Tumble, TumbleEnd, BackToNavmesh, Stunned, Dead. The robe has TargetPlayer, LookUnder,
  LookUnderAttack, SeekPlayer, StuckAttack. The runner has Sneak, Notice, SeekPlayer, AttackPlayer, StuckAttackNotice.
- **Pattern in all of them:** a *Notice/Tell* beat before committing, a *Leave/Despawn* ending, a *Stun* state, and an
  *Investigate* state fed by noise.

### The chase cycle (why a game monster can be shaken off)

1. **Chase** walks to the player's last position **on the NavMesh** while the monster can see them. When it cannot, a
   `VisionTime` timer runs (the monster's memory); if it expires the monster goes to the *last place it saw the player*, then
   on to the next level waypoint ahead of that spot.
2. A separate `StateTimer` (random between a min and a max) ends the chase unless the monster keeps seeing the player (it is
   reset after enough fresh sightings). It also ends early if the player cannot be reached for 2 s.
3. **ChaseSlow**: the monster follows the trail more slowly through waypoints for a while.
4. **ChaseEnd**: it stands still for a random time, then goes back to **Roaming**.
5. A crawling player that was seen hiding sends it to **LookUnder** instead.

### Seeing and hearing

- **Vision** (`EnemyVision`): checked a few times a second, not every frame. A target is seen inside a base distance (10 by
  default) within a view cone, or inside a smaller all-round radius (3.5, or 2 when crouching), with a ray to the target not
  blocked. The cone is narrower for a crouching target and much narrower for a crawling one. A target must be seen on several
  checks in a row before it triggers (4 standing, 10 crouching, 20 crawling), so a glimpse does not start a chase.
- **Hearing**: `EnemyDirector.SetInvestigate(position, radius)` tells every monster in range to go and look at a spot. The
  explosion helper calls it when asked, and so do gunshots, impacts, doors and voices. The level director uses the same call
  with `pathfindOnly` to herd monsters around; those are not noises.
- **The players' own bodies are on the sight mask.** A ray to a player ends in that player's collider, so "the ray hit
  something" does not mean the view is blocked. The game compares what was hit first with the player.

### Being hurt

- `HurtCollider` does everything: it looks for players, physics objects and monsters inside its volume every 0.05 s. Players
  are hurt on their own machine; monsters and objects only on the host. Its default is `playerKill = true`.
- It only finds monsters through `Enemy`/`EnemyRigidbody`, so a model without those is never hurt by it.
- A thrown object hurts by impact level x half its mass x 10, and stuns if it is heavy enough for the monster's weight class.
- A killed monster drops `AssetManager.enemyValuableSmall/Medium/Big` depending on its difficulty when it despawns.

## Side by side

"The kit" is `mods/MonsterKit`, which every monster of this repo is made of. The last column is the setting that takes the
ability away again (for a game enemy, `InRotation` instead of `AutoSpawn`); `monster.py check <Mod>` of the `new-monster` skill reads this table, so keep its shape.

| Mechanic | Game's monsters | The kit | Off when |
|---|---|---|---|
| Idle, wander, chase, melee | yes | yes | `AiEnabled` = false |
| Ranged attack | bomb thrower, clown, huntsman | yes: exploding barrel | `ThrowEnabled` = false |
| Keeping distance | bomb thrower | yes: runs off to get room for a throw | `BackAwayChance` = 0 |
| Line of sight, view cone, stealth stances | yes | yes | `VisionEnabled` = false |
| Detection delay | 4 / 10 / 20 checks (1 / 2.5 / 5 s) | yes, the same times | `DetectionTime` = 0 |
| Chase memory, last seen spot, giving up | yes | yes | `ChaseMemory` = 0 |
| Notice beat before the chase | 2 s for the bomb thrower | yes, 0.8 s | `NoticeDuration` = 0 |
| Hearing | `SetInvestigate` | yes, the same calls | `HearingEnabled` = false |
| Patrol | level points | yes, the same points | `RoamLevelPoints` = false |
| Several players | per-player vision | yes: nearest visible, sticky | |
| Health, stun, hurt by weapons | yes | yes, by watching for the game's hurt colliders | `MaxHealth` = 0 |
| Hurt by thrown objects | yes | yes, the same formula | `HurtByObjects` = false |
| Death drop | yes | yes, the medium valuable, at most 3 per level | `DropValuable` = false |
| Hits on the player | hurt collider: damage, tumble, push | yes, the same component | `DamageEnabled` = false |
| Demanding something before it attacks | no | yes, for monsters whose mod supplies the demand; one player at a time, the others are ignored | `DemandEnabled` = false |
| Doors and loose objects | physical body, attacks what blocks it | partly: pushes them, but passes through what does not move | `PushObstacles` = false |
| Grabbed with the beam, lifted, thrown (only as a game enemy) | yes | yes for a game enemy (below); the others have no body | |
| Coming, staying, leaving | `EnemyParent` timers and the director | a game enemy: the game's own (`InRotation`, danger level 2, one per level); the others: own small schedule, off unless a monster asks for it | `AutoSpawn` = false |
| Sounds | yes | yes, from files | `SoundsEnabled` = false |
| Networking | `PhotonView` and RPCs | own Photon events; other players need the mod and the model file | `NetworkEnabled` = false |

## What the kit does not have

**Can be added as new behaviour** (rule in Core, body in the plugin; `BEHAVIOURS.md` of the `new-monster` skill). "Seen in" is
read from the monsters' state lists.

| Ability | Seen in | What it would take |
|---|---|---|
| Sneaking up while nobody looks at it, freezing when seen | Mentalist, Reaper, Trudge, Loom, Virus | small: a check of who has it on screen, one state |
| Reacting to being looked at | Shadow Child, Peeper | small: the same check as a trigger |
| Smashing what blocks its way | Reaper, Robe, Trudge, Loom | small: a strike at the object it is stuck on |
| Looking for hiding players under furniture | Headman, Reaper, Robe, Trudge, Elsa, Pony | medium: where the player hid, a clip, an attack at floor height |
| Reaching players above or below the walkable floor | Banger, Gnome, Apex Predator, Spewer, Headgrab | medium: leaving the NavMesh and finding back |
| Jumping | most small monsters | medium: needs clips and a flight path |
| Charging in one direction | Chef, Apex Predator, Bella | medium: a state that steers badly on purpose, a moving hurt box |
| Taking or throwing objects and valuables | Rugrat, Pony | medium to large: the object has to stay in sync |
| Vanishing and appearing elsewhere | Shadow Child, Oogly, Bella | medium: a safe spot out of sight, an effect |
| A second form | Elsa, Apex Predator | medium: a second set of numbers, maybe a second model |
| Hunting in a group | Gnome, Banger | large: several bodies per monster and someone who leads |
| Holding, carrying or possessing a player | Hidden, Loom, Oogly, Heart Hugger, Spewer, Gambit | large: acts on the player's own machine, must never leave them stuck |

## Two kinds of kit monsters

By default a kit monster is only known to the kit, and what is physical about it is imitated. With `GameEnemy` set in its
definition it is one of the **game's own enemies** (`GameEnemyKind`, `GameEnemyBody`; the Caroler is one):

- At the start of a level the kit copies the game's Hidden prefab, which is invisible and has next to nothing of its own, takes off its
  behaviour, sounds and particles, fits the capsule to our model and registers the copy under `Enemies/Enemy - <Title>`. This is done in
  a postfix of `LevelGenerator.Start`, because the game empties both prefab pools there, at every level.
- What it then has from the game: physics body, health, hits, grabbing, stun, falls, death drop, timers, position sync, the credit
  for a kill. The kit adds brain, model and sounds. The agent on the `Enemy` object walks ahead, the body follows, the model follows the body.
- `EnemyDirector.PickEnemies` gets an extra `EnemySetup` in the list of danger level 2 (no rarity preset = weight 100).
- **A player without the prefab is thrown back to the menu by the game** when such an enemy is created (`MultiplayerPool`,
  `GenerationFailed`). So every player who has the monster says so in a Photon player property, and the host only offers the
  monster when everybody does.
- Values of the Hidden prefab (0.5.4, read from the asset file): weight class medium, danger level 2, mass 3, grab force needed 10 (the "2 Player"
  preset), stunned while grabbed, let go after about 3 s without being lifted, in the level 20 to 40 s plus the pause of 3 to 4 minutes, away for 240 to 300 s.

## The game's monsters one by one

For picking the ones nearest to an idea. Class names and states are from the code, danger level, health and damage from the
wiki (2026-12-23). Which class is which monster was matched by its states, as the display names sit in the prefabs. States that
nearly all share are left out: Spawn, Idle, Roam, Investigate, Notice, GoToPlayer, Attack, Leave, Stun, Despawn.

| Monster | Class | Danger | Health | Damage | What is its own (states) |
|---|---|---|---|---|---|
| Apex Predator | `EnemyDuck` | 1 | 150 | 10 | harmless until bothered, then Transform and ChaseTowards, DeTransform |
| Bella | `EnemyTricycle` | 1 | 200 | 5 | BellRing three times, then attacks what is in the way; TeleportOut, TeleportIn |
| Birthday Boy | `EnemyBirthdayBoy` | 1 | 150 | 10 | PlaceBalloon; angry when one pops; CreepyStare, AttackUnder, AttackOver |
| Elsa | `EnemyElsa` | 1 | 600 | 30 | small and friendly (PetSmall), TransformSmallToBig, LookUnderBig |
| Gnome | `EnemyGnome` | 1 | 20 | 10 | group with a director that picks a player or a valuable |
| Peeper | `EnemyCeilingEye` | 1 | 30 | 2 per s | on the ceiling; HasTarget, TargetLost |
| Shadow Child | `EnemyThinMan` | 1 | 150 | 50 | Stand, OnScreen, TentacleExtend: punishes looking at it |
| Spewer | `EnemySlowMouth` | 1 | 65 | 10 | Attached to a player's face, Puke, Detach |
| Tick | `EnemyTick` | 1 | 10 to 100 | 10 | Tumble, Bite, RunAway with the health it drank |
| Animal | `EnemyAnimal` | 2 | 150 | 2 | WreakHavoc |
| Banger | `EnemyBang` | 2 | 50 | 30 | group with a director; FuseDelay, Fuse: runs in and explodes |
| Bowtie | `EnemyBowtie` | 2 | 200 | 5 | Yell: pushes players away |
| Chef | `EnemyTumbler` | 2 | 150 | 10 | Tell, Tumble, TumbleEnd: a charge that can miss |
| Gambit | `EnemySpinny` | 2 | 150 | 50 | Roulette with the player held in front of it |
| Headgrab | `EnemyHeadGrabber` | 2 | 150 | 5 to 15 | GrabHead, ReleaseHead: uses the heads of dead players |
| Heart Hugger | `EnemyHeartHugger` | 2 | 300 | 30 | stands still; Lure with gas, Chomp |
| Hidden | `EnemyHidden` | 2 | 100 | none | invisible; PlayerPickup, PlayerMove, PlayerRelease |
| Mentalist | `EnemyFloater` | 2 | 150 | 50 | Sneak, ChargeAttack, DelayAttack: lifts and slams an area |
| Oogly | `EnemyOogly` | 2 | 200 | 4 | CeilingRoam, Dive, WrestlePlayer, TeleportOut |
| Rugrat | `EnemyValuableThrower` | 2 | 150 | 19 to 225 | GetValuable, PickUpTarget, Throw |
| Upscream | `EnemyUpscream` | 2 | 50 | 10 | grabs and screams at a player, IdleBreak |
| Cleanup Crew | `EnemyBombThrower` | 3 | 350 | 85 / 60 | BackAwayPlayer, throws its head, Melee: **the kit's model** |
| Clown | `EnemyBeamer` | 3 | 250 | 100 / 60 | AttackStart, laser, MeleeStart, Melee, Seek |
| Headman | `EnemyHeadController` | 3 | 250 | 50 | the shared states only: Chase, ChaseSlow, LookUnder |
| Huntsman | `EnemyHunter` | 3 | 250 | 100 | blind; InvestigateWalk, Aim, Shoot at what it hears |
| Loom | `EnemyShadow` | 3 | 500 | 100 | ChooseTarget, Follow, Slap, CoolDown |
| Pony | `EnemySnatcher` | 3 | 400 | 15 to 55 | tongue that snatches players and objects, BackKick, JumpCharge, Search |
| Reaper | `EnemyRunner` | 3 | 250 | 10, fast | Sneak, SeekPlayer, AttackPlayerOver, LookUnder |
| Robe | `EnemyRobe` | 3 | 250 | 100 | TargetPlayer, SeekPlayer, LookUnderAttack, StuckAttack |
| Trudge | `EnemySlowWalker` | 3 | 500 | 100 | slow; Sneak, StuckAttack, LookUnderAttack |
| (Virus) | `EnemyVirus` | ? | ? | ? | in the code but not on the wiki, and its attack does nothing yet |

**Reading it as a scale:** danger 1 has 20 to 200 health and hits for 5 to 10, danger 2 mostly 150 to 200, danger 3 has 250 to 500
and kills or nearly kills in one to two hits. The kit's defaults (150 health, 10 per punch, 30 per barrel) are a danger 2 monster.
