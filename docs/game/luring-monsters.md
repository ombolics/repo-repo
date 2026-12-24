# Luring monsters away

**Source and confidence.** Read with ILSpy's decompiler engine from the installed game (build 26893562), 2026-12-23, for the BetterUtilities decoy
mod. In our own words. Not observed in a running game yet. Companion to [enemy-behaviour-comparison.md](enemy-behaviour-comparison.md).

- **Noise alone does not stop a hunt.** `EnemyDirector.SetInvestigate(position, radius)` reaches every monster in range, but their
  `OnInvestigate` only reacts in idle, roam and investigate states (a few also while searching for a lost player). A monster that is
  running after somebody ignores it.
- **`EnemyVision.DisableVision(seconds)`** blinds a monster and resets what it has seen of every player. It also makes
  `Enemy.SetChaseTarget` do nothing, which matters because `EnemyStateInvestigate.Set` starts a chase if a player stands at the
  noise and the monster is close.
- **Own state machines.** Nearly every monster class has a public or internal field `currentState` (a nested enum `State`) and a
  setter, mostly private: `UpdateState`, `StateSet` (Heart Hugger, Oogly) or `SetState` (Bella). On the host the setter also tells the
  other players. Setting `Idle` and then calling the noise makes it go to the noise.
- **Exceptions.** Gnomes and Bangers follow `EnemyGnomeDirector.instance` / `EnemyBangDirector.instance`, which have their own state.
  The Headman has no machine of his own: use `Enemy.CurrentState`. Birthday Boy only takes a nearby noise while in `SeekPlayer`.
  Shadow Child, Peeper and Loom have no reaction to noise at all.
- **States that must be left alone:** attacks, stun, spawn, despawn, leave, carrying a player, and the "over"/"under" pursuit states, in which
  the monster is off the NavMesh and has to find back itself.
- Most monsters count as arrived about 2 m from the noise and go idle there.

## Physics layers (from the game's settings file)

`Default` (0) collides with itself, `Player`, `PhysGrabObject` and `PhysGrabObjectHinge`, but **not** with `Enemy`,
`PhysGrabObjectCart` or `StaticGrabObject`. `CartWheels` (22) collides with the level but not with players, monsters or valuables:
handy for debris.
