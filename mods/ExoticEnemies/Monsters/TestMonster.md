# Test Monster (prototype, not for release)

Spawns a custom model from an AssetBundle in front of the player and lets it behave like a monster: it idles, wanders,
chases you and punches. It checks that meshes, materials and animations survive the trip from a `.glb` into R.E.P.O. and
that such a model can carry simple monster behaviour.

The monster itself is `mods/MonsterKit`, which any mod can use; this one is a definition (`TestMonster.cs`) with all of the kit's
defaults. The rendering diagnostics for it are in `../Diagnostics/`. How to add another monster: the `new-monster` skill.

**Who sees it.** The host's machine thinks for the monster. In multiplayer, every player who has this mod **and the same model
file** sees it, hears it and can be hurt by it. Players without the mod notice nothing except the doors and objects it moves.
It is not registered with the game's enemy system, so the game's own monsters ignore it. Only the host can spawn it.

## Keys

| Key | Does |
|---|---|
| `F10` | Spawn the model 3 m in front of the camera (replaces the previous one) |
| `F7` | Kill the monster (to see its death animation; it stays dead until you respawn it with `F10`) |
| `F11` | Play the next animation clip. Only works while `AiEnabled` is off |

All keys are configurable in `BepInEx/config/ombolics.ExoticEnemies.TestMonster.cfg`. Everything the plugin learns (asset names, size, vertex
count, bones, shaders, clip names, punches) goes to `BepInEx/LogOutput.log`; read that first when something looks wrong.

## What the monster does

- **Idle**: stands still for a few seconds, playing its idle animations in turn.
- **Wander**: patrols the same points of the level as the game's monsters (not the truck or the start room), at a walking
  pace, then pauses again.
- **Spotting you**: it sees 12 m far in a cone in front of it (130 degrees), never through walls. You have to stay in view for
  1 second before it notices you, 2.5 when crouching and 5 when crawling, and sneaking also shortens the distance (60 % and
  30 %). Within 3 m it notices you at once, from any direction. A carried object does not hide you.
- **Hearing**: noises the game's monsters react to (impacts, gunshots, doors, explosions, loud voices) make it come and look.
- **Notice**: it stands and threatens you for 0.8 seconds, with its roar, before it runs.
- **Chase**: it runs to the place where it last *saw* you, not to where you are. Once it is after you it does not lose you by
  you crouching or stepping behind it; walls or 18 m of distance shake it off.
- **Search**: out of sight, it keeps running to the last known spot for 4 seconds, then walks there and looks around. If it
  finds nothing it goes back to wandering. Seeing you again restarts the chase at once.
- **Attack**: within reach (2 m) it punches. A punch takes 10 health, knocks you over for a second and pushes you. Walls stop it.
- **Throw**: a player 4 to 10 m away gets an exploding barrel (a red placeholder cylinder), at most every 6 seconds.
  The explosion is the game's own: 30 damage and knockback. It does not hurt the game's monsters or this one, but it does
  break valuables.
- **Back away**: after a punch it sometimes runs a few metres away to have room for a throw.
- **Several players**: it goes for the nearest one it can see and sticks to them, unless another gets much closer or its
  target hides.
- **Obstacles**: it pushes doors open and loose objects aside. If it gets stuck it gives up on that destination.
- **Being hurt**: it has 150 health. Melee weapons, bullets, explosions and thrown objects hurt it; strong hits and heavy, fast
  objects knock it out for a moment. It flashes red when hit and goes after whoever is nearest.
- **Death**: it plays its death animation. After 6 seconds the body disappears and leaves a valuable (at most 3 per level). The
  `F7` test key only kills it: the body stays and nothing is dropped.
- **Coming and going** (`AutoSpawn`, off by default): it shows up by itself 1 to 3 minutes into a level, out of everyone's
  sight, stays 1.5 to 3 minutes, leaves unseen and comes back later. It stops coming once all extraction points are done.

Movement uses the game's NavMesh, so it walks around walls. If there is no NavMesh near the spawn point it falls back to
walking in straight lines and stops at obstacles (the log says which mode is active).

## Sounds

The monster is silent until you give it sound files. Put `.wav`, `.ogg` or `.mp3` files into
`<game>/BepInEx/plugins/ombolics-ExoticEnemies/monsters/testmonster/sounds/` (the folder is created on the first start) and restart the game. The file
name decides when it plays; the first fragment that fits wins, case is ignored:

| Moment | Name contains (first choice, then fallbacks) |
|---|---|
| Growl now and then while idling or wandering | `idle`, `growl`, `breath`, `grunt`, `mumble`, then `ambient`, `voice` |
| It notices you and starts the chase | `alert`, `roar`, `scream`, `shout`, `aggro`, `notice`, then `growl` |
| Footsteps (one per `StepLength` metres walked) | `step`, `foot`, then `walk`, `stomp` |
| Punch swing | `swing`, `whoosh`, `swipe`, then `attack`, `punch` |
| Punch connects | `hit`, `impact`, `smack`, `thud`, then `punch` |
| Throw wind-up | `throw`, `grunt`, `effort`, `cast` |
| Barrel leaves the hand | `release`, `launch`, `toss`, then `whoosh` |
| Knocked out | `hurt`, `pain`, `stun`, then `groan`, `scream`, `growl` |
| Death | `death`, `die`, `dead`, then `pain`, `groan` |

Several files that fit the same moment (`step1`, `step2`, ...) are used at random, never the same one twice in a row. A moment
without a file stays silent, and the log lists which ones those are. The sounds go through the game's own audio (volume
settings, distance falloff, muffling behind walls). Every player hears the files on their own machine. Sound files
are private test material and must not be committed.

## Configuration

Besides the model entries (`BundleFile`, `PrefabName`, `Scale`, `YawOffset`, `Distance`) and the keys:

| Entry | Default | Meaning |
|---|---|---|
| `UseStandardShader` | `true` | Gives the model the engine's `Standard` shader (same texture). The importer's own unlit shader left a dark hole in the model near doorways. Read at spawn time |
| `AiEnabled` | `true` | Monster behaviour on. Off: the model just stands there and `F11` cycles animations. Read at spawn time |
| `SightRange` / `LoseSightRange` | 12 / 18 | Start / stop chasing distance in metres |
| `Reach` | 2 | Punch distance in metres |
| `WanderSpeed` / `ChaseSpeed` | 1.5 / 3.5 | Speeds in m/s |
| `WanderRadius` | 8 | How far a stroll destination can be |
| `TurnSpeed` | 240 | Degrees per second |
| `AttackCooldown` | 1.5 | Seconds between punches |
| `PunchMoment` | 0.5 | Where in the attack animation the punch lands (0 to 1) |
| `PunchDamage` | 10 | Health taken by a punch |
| `DamageEnabled` | `true` | Off: punches play but never hurt |

More `[Monster]` entries: `PunchForce` (6) and `PunchTumbleTime` (1 s; 0 = the punch only pushes).

| Section | Entries (default) |
|---|---|
| `[Vision]` | `VisionEnabled` (off = it sees through walls), `ViewCone` (130), `CloseSightRange` (3), `CrouchSightFactor` (0.6), `CrawlSightFactor` (0.3), `DetectionTime` / `CrouchDetectionTime` / `CrawlDetectionTime` (1 / 2.5 / 5 s), `ChaseMemory` (4 s), `SearchSpeed` (2.5 m/s), `SearchDuration` (8 s) |
| `[Behaviour]` | `NoticeDuration` (0.8 s), `NoticeClip`, `HearingEnabled`, `HearingFactor` (1), `BackAwayChance` (0.5), `BackAwaySpeed` (3.5 m/s), `RoamLevelPoints` (off = random spots within `WanderRadius`), `RoamDistance` (18), `PushObstacles` |
| `[Health]` | `MaxHealth` (150; 0 = cannot be killed), `BodyRadius` / `BodyHeight` (0.6 / 2), `HurtByObjects`, `ObjectStunMass` (1.5), `ObjectStunTime` (2 s), `StunClip`, `CorpseTime` (6 s), `DropValuable` |
| `[Lifecycle]` | `AutoSpawn` (**off**), `FirstSpawnMin` / `Max` (60 / 180 s), `StayMin` / `Max` (90 / 180 s), `RespawnMin` / `Max` (60 / 150 s, three times as long after it was killed) |
| `[Network]` | `NetworkEnabled` |

The log prints every state change and every hit, so you can see what it decided and why.

Sound entries (`[Sound]` section): `SoundsEnabled`, `SoundFolder` (default `sounds`), `SoundVolume` (multiplier, default 1),
`IdleSoundMin` / `IdleSoundMax` (6 / 14 s between growls), `StepLength` (1.1 m per footstep).

Throw entries (`[Throw]` section):

| Entry | Default | Meaning |
|---|---|---|
| `ThrowEnabled` | `true` | Off: the monster only runs up and punches |
| `ThrowMinRange` / `ThrowMaxRange` | 4 / 10 | Distance window for a throw, in metres |
| `ThrowCooldown` | 6 | Seconds between throws |
| `ThrowMoment` | 0.5 | Where in the throw animation the barrel leaves the hand |
| `ThrowClip` | empty | Exact clip name for the throw (empty = automatic; the clip names are in the log) |
| `ThrowFlightTime` / `ThrowHeight` | 0.9 / 1.4 | Flight time in seconds / release height in metres |
| `ExplosionSize` / `ExplosionDamage` / `ExplosionForce` | 1.0 / 30 / 4 | Size, damage at the centre, knockback multiplier (the game's grenade: 1.2 / 75 / 4) |

Config changes take effect on the next spawn (`F10`), except the keys, which are live.

## Animation names

The monster finds its animations by name fragments, ignoring case: `idle` for idling (several are used in turn), `run`
(or `walk`/`jog`) for moving, `attack` (or `punch`/`strike`) for punches, `throw`/`toss` (else the first `spell`/`cast` clip, or the `ThrowClip` entry) for
throwing, `roar`/`taunt`/`laugh` for the threat pose (or `NoticeClip`), `stun`/`dizzy`/`hurt` for being knocked out (or
`StunClip`), `death`/`die` for dying. The threat pose and being knocked out fall back to an idle clip. Clips with zero length or
"additive" in the name are never played. A state without a matching clip keeps the current pose and logs one warning.

## Make the bundle (once per model set)

1. Install Unity **6000.3.28f1** (the game's version) and create a project from **3D (Built-in Render Pipeline)**:
   the game has no URP, so URP materials would render pink.
2. Package Manager -> Add package by name -> `com.unity.cloud.gltfast`.
3. Copy `tools/unity/BuildTestMonsterBundle.cs` to `Assets/Editor/` of that project.
4. Drag the `.glb` files into `Assets/`. Select one `.glb`, and in the Inspector set glTFast's animation method to
   **Legacy** (the plugin plays legacy clips) and click Apply.
5. Select the `.glb` assets, menu **REPO -> Build TestMonster bundle from selection**.
6. Copy `AssetBundles/testmonster` (no extension) into
   `<game>/BepInEx/plugins/ombolics-ExoticEnemies/monsters/testmonster/`.

The model itself is never part of this repository.

## Build and run the plugin

```powershell
dotnet build mods/ExoticEnemies
```

Needs the game installed (the build copies the plugin into `BepInEx/plugins`). Start the game, join a
level, press `F10`.

## What is missing

It is still not a monster of the game's enemy system. It cannot be grabbed with the beam, has no kill camera, does not count
in the game's own spawn budget, and does not look under furniture or jump. That needs a real enemy prefab registered with the
game (REPOLib). See [enemy-behaviour-comparison.md](../../../docs/game/enemy-behaviour-comparison.md).

**Checked so far:** the decision logic has unit tests, and the plugin compiles against game 0.5.4. Nothing in the list above
from "Spotting you" on has been play-tested in its current form, and multiplayer has never been tried.
