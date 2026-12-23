# Adding behaviour the kit does not have

First check that no setting or combination does it. Then: rule in `mods/MonsterKit.Core` with a failing test first, body in
`mods/MonsterKit`, and a setting that switches it on. Every monster of every mod compiles this code, so the setting's default is
**off**, and only the definition that wants it turns it on.

## Where a new state has to be added

A forgotten place compiles fine and shows up as a frozen pose or a monster that does not move.

| Place | What |
|---|---|
| `MonsterState` | Append at the **end**: the number travels over the network |
| `MonsterBrainSettings`, `MonsterConfig`, `MonsterController.Initialize` | Its switch and its numbers |
| `MonsterBrain` | How it starts, ticks and ends; `SpeedFor` if it moves. What it perceives comes in through `MonsterSenses`, one-time events go out through `MonsterTick` |
| `ClipMatcher` | A line with words for its clip (the `inspect` and `bundle` commands read these lines), and `ToChoice` if it plays once |
| `MonsterView.IsWalkingState` | If it moves |
| `MonsterController.SetGoal` | Where it goes; and `AtDestination`, which the brain uses to end it |
| `MonsterController.IsEngaged` | If it is busy with a player: it then sees all round and only walls or distance shake it off |
| `MonsterSoundDirector`, `SoundCue`, `SoundBank` | Its sound (`SoundBank` has two lists: the cues and their words) |
| `MonsterMessage`, `MonsterPuppet`, `MonsterNetwork` | Anything other players must see or feel beyond position, state and animation. A changed byte format needs a new `FormatVersion` |
| `docs/game/enemy-behaviour-comparison.md` | Its row in the side-by-side table, with the setting that switches it off |

Static fields are shared by all monsters of a mod. What belongs to one monster goes through its `MonsterContext`.

## Facts about the game that cost time

Names and details are in `docs/game/enemy-basics.md` and `docs/game/enemy-behaviour-comparison.md`. Check a member against the
installed game before you use it.

- **Who does what:** monsters, objects and damage to monsters belong to the host. Damage to a player is applied by that
  player's own machine, so anything that hurts has to exist on every machine.
- **Hurting players:** use a `HurtCollider` as `MonsterFist` does. Its defaults kill the player and destroy objects, so set
  every field, on an inactive object, before you activate it.
- **Line of sight:** the sight mask contains the players' own bodies. Use `PlayerSight.IsClear`.
- **Non-public members** compile against the GameLibs package and fail against the installed game. Read them through
  `GameFields`. This is why both builds are run.
- **`Rigidbody.velocity` / `linearVelocity`:** each is missing or obsolete in one of the two builds. Use `AddForce` with
  `VelocityChange`, and `GetPointVelocity`.
- **Networked objects** (valuables, items) come from `PhotonNetwork.InstantiateRoomObject` on the host, see `ValuableDrop`.
- **Photon** is touched only once a room exists, see `MonsterNetwork.Update`.
- **Exceptions** stop at the component's own `Update` or at the patch, are logged once, and switch that part off.
