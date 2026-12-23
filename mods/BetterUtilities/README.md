# Better Utilities

Small extra abilities for everyone that take no inventory slot. There is one so far, the decoy.

## Decoy

A **decoy** you can throw to get monsters off your back. It is a dented wind-up tin Semibot that hops,
waves, flashes and babbles until something comes to shut it up.

### How it works

- **Hold `F` to aim**: a line shows the path and a ring marks where the decoy will land. **Release to throw.** The right mouse button cancels.
- Shortly after it lands, the decoy wakes up. Monsters within 18 metres forget whom they were chasing and go for it. Run!
- It lasts 12 seconds, less if monsters get to it: they smash it after about 3 seconds.
- Then you need to wait **2 minutes** for the next one. The icon next to your inventory shows how far it is. It is an
  ability, not an item: it takes **no inventory slot**, costs nothing and everybody starts each level with one.

### Good to know

- A monster that is already in the middle of an attack finishes it first. Throw early.
- Lured monsters do not look for you, but they still hurt you if you are in their way.
- The Huntsman shoots at what he hears. Do not stand behind the decoy.
- Shadow Child, Peeper and Loom do not react to noise, so the decoy does nothing to them. Birthday Boy only cares when he is angry
  or far away.
- It is a solid object: it bounces off walls and doors, and it can knock against valuables.

## Configuration

Created on first launch in `BepInEx/config/ombolics.BetterUtilities.cfg`.

| Setting | Default | Description |
|---|---|---|
| `General.Enabled` | `true` | Master switch for the whole mod. |
| `Decoy.Enabled` | `true` | The decoy on its own. |
| `Decoy.SoundVolume` | `1` | Volume of the decoy's sounds, for you only. |
| `Decoy.CooldownSeconds` | `120` | Seconds until the next decoy. The host's value counts for everyone. |
| `Decoy.LureRadius` | `18` | How far away monsters hear it, in metres. Host only. |
| `Decoy.LureSeconds` | `12` | How long it makes noise. Host only. |
| `Decoy.SmashSeconds` | `3` | How long monsters need to break it, `0` = unbreakable. Host only. |
| `Decoy.ThrowKey` | `F` | Hold to aim, release to throw. Keyboard only for now. |
| `Decoy.ThrowSpeed` | `10` | How hard you throw, m/s. |
| `Decoy.ThrowLift` | `12` | How far above your line of sight the throw starts, in degrees. |

## Multiplayer

**The host and every player should have the mod.** Without it on the host nobody can throw (the mod tells you so). Players
without the mod cannot throw and do not see or hear other players' decoys, but they see the monsters run off.

## Removing the mod

Nothing is saved. You can remove it at any time.

## Installation

Install with a mod manager (Gale / r2modman). Manual install: extract into `BepInEx/plugins/`.

## Compatibility

Compiled against the installed game (Steam build 26893562). Not play-tested yet.
