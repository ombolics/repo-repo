# Playtest

One round:

1. Tell the user which rows to try (three to five, in the order below), what to do and what they should see.
2. They play and quit. Run `monster.py log <Monster>`: it shows errors and which of the monster's behaviours really happened.
   `STALE` means that session ran an older build.
3. Put their words and the log side by side. "It never threw" with 5 barrels in the log is a visibility problem, not a
   broken throw. A row counts as confirmed only when the user saw it.
4. Change something, and record the row's result and the changed numbers in the sheet.

**Changing a number:** BepInEx writes the config file on the first start and from then on ignores new defaults. While tuning,
change the monster's own config file (`check <Mod>` prints its name) while the game is closed (the file is only read at the start). Once a number is
right, put it into the definition as well.

| # | Try | Should happen | If not |
|---|---|---|---|
| 1 | Join a level, press the spawn key | It stands on the floor, right size, right colours, faces the player | Nothing: read the log. Pink or dark holes: `UseStandardShader`. Backwards: `YawOffset` 180. Size: `Scale` |
| 2 | Stay away and watch | It idles and patrols; feet do not slide; not running in place | `WanderSpeed`; a clip that moves the body (step 5 of the skill) |
| 3 | Walk into its view | It threatens, roars, then runs at you | `SightRange`, `DetectionTime`, `NoticeClip` |
| 4 | Sneak past behind it, and crouched in front of it | Behind: unnoticed. In front: noticed later | `ViewCone`, `CrouchSightFactor`, `CrouchDetectionTime`, `CloseSightRange` |
| 5 | Let it hit you | Swing and pain match in time; you get pushed or fall | `PunchMoment` (0 to 1 of the clip), `Reach`, `PunchForce`, `PunchTumbleTime` |
| 6 | Stand 5 to 9 m away in view | It throws; the barrel leaves the hand, not the belly | `ThrowMoment`, `ThrowHeight`, `ThrowClip` |
| 7 | Run around two corners | It searches where it last saw you, then gives up | `ChaseMemory`, `SearchDuration`, `LoseSightRange` |
| 8 | Be loud out of its sight | It comes to look | `HearingFactor` |
| 9 | Hit it with a melee weapon, shoot it, throw something heavy | Red flash each time, sometimes knocked out | `BodyRadius`, `BodyHeight`, `ObjectStunMass` |
| 10 | Kill it with weapons | Death clip, the body disappears, a valuable drops | `MaxHealth`, `CorpseTime`, `DropValuable` |
| 11 | Lead it through closed doors and clutter | Doors open, things move aside, it does not get stuck | Log line "stuck" or "off the NavMesh", and where that was |
| 12 | Listen | Every sound fits its moment and is neither too loud nor too frequent | `SoundVolume`, `IdleSoundMin/Max`, `StepLength`, the file names |
| 13 | Only with `AutoSpawn`: play a level | It shows up, leaves unseen, comes back | The `[Lifecycle]` entries |
| 14 | Each new behaviour of the sheet | As the sheet says, including the counterplay | |
| 15 | Second player with the mod and the bundle | Both see the same monster; it hurts both; host-only spawn key | Errors in **both** logs. Struck if nobody can join: then say that multiplayer is untested |
| 16 | With several monsters in the mod: spawn two of them | Each looks, sounds and behaves like itself; `KillKey` kills both unless their keys differ | The definitions' names; `check <Mod>` |
| 17 | The success criteria of the sheet | The user's verdict on each | |
