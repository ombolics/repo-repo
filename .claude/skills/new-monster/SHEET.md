# <Monster> - monster sheet

Status: step 3 of the `new-monster` skill (waiting for go) - mod: <Mod> - game version <x.y.z> - issue: <link or none>

## Idea

- In the user's words:
- What makes it different from the game's own monsters, in one sentence:
- What the players should feel and do about it (hide, run, fight, split up):
- Success criteria a playtest can prove wrong (2 to 4):

## Model

- May it be given to others: yes (licence: ) / no, private testing only
- Height: <m>; vertices: ; clips for: idle / walk / run / attack / throw / notice / stunned / death (yes, fallback or none each)

## Compared with the game's monsters

Nearest originals: <two or three>, because:

| Mechanic | The originals | This monster | Verdict (has / weaker / missing / left out on purpose) | Closing it takes | Decision (now / later / never), by the user |
|---|---|---|---|---|---|
| *every row of the side-by-side table in [enemy-behaviour-comparison.md](../game/enemy-behaviour-comparison.md)* | | | | | |
| *every special ability of the nearest originals* | | | | | |

## What the description turns into

| The user said | Becomes | Value |
|---|---|---|
| | setting / clip / sound / **new behaviour** | |

## New behaviour (only what the kit cannot do)

| Behaviour | Rule in plain words (when, how long, what ends it) | Counterplay |
|---|---|---|

## Limits the user accepted

- *Every comparison row that ended as weaker or missing.*
- In multiplayer the others need the mod and the model file.

## Playtests

| Date | Build | Players | Result per row of PLAYTEST.md, changed numbers |
|---|---|---|---|

<!-- Delete this block when the sheet is filled in.

From words to settings of the kit (mods/MonsterKit/MonsterConfig.cs). The kit's defaults are a medium monster; change what the words ask for.

| Words | Settings |
|---|---|
| slow, heavy, tank | ChaseSpeed 2 to 3, TurnSpeed down, MaxHealth 250+, PunchDamage and PunchForce up, ObjectStunMass up |
| fast, frantic | ChaseSpeed 5+, NoticeDuration down, MaxHealth down, AttackCooldown down |
| blind, hunts by sound | SightRange 3, HearingFactor 2+, SearchSpeed up |
| watchful, sniper | SightRange up, ViewCone down, ThrowMaxRange up, BackAwayChance 1 |
| stupid, easy to shake off | ChaseMemory 1 to 2, LoseSightRange close to SightRange, SearchDuration down |
| relentless | ChaseMemory 10+, LoseSightRange up, SearchDuration up |
| brawler, no projectile | ThrowEnabled false |
| bomber | ThrowCooldown down, ThrowMinRange up, ExplosionSize and ExplosionDamage up |
| shows up by itself | AutoSpawn true, plus the other Lifecycle settings |
| big, small | Scale (from the bundle command), then Reach, BodyRadius, BodyHeight and ThrowHeight to match |

A player has 100 health. How fast a player runs in m/s was never measured, so ChaseSpeed is settled in the playtest.
-->
