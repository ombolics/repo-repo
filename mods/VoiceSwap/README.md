# VoiceSwap

**Prototype.** The Huntsman says what you want: when it notices you, gets hurt, dies or gives up, it plays your own
`.ogg` voice clips instead of its vanilla sounds. Shots and impacts stay vanilla so the danger stays readable.

## Features

- Replaces the sounds of enemies (Huntsman, Chef, Trudge, Gnome, Banger in the bundled test packs) with your own `.ogg` clips.
- Any enemy sound slot can be targeted from a text file: no code needed.
- Client-side: only the player who installs it hears the clips.

## Voice packs

A pack is a folder under `BepInEx/config/VoiceSwap/` with a `pack.txt` and `.ogg` files (Ogg Vorbis, ASCII file names):

```
# Brandon -> Huntsman
EnemyHunterAnim.soundAimStart = takarodj, pustulsz_innen
EnemyHunter.soundHurt         = kalacskepu
```

One rule per line: `ComponentType.soundField = clip, clip` (clip = file name without `.ogg`; several clips = random pick).
Type and field names are the game's own (see `docs/game/enemies.md` in the repository). If two packs set the same slot,
the pack whose folder name comes first alphabetically wins and the other is logged. Clips are not part of this mod.

The Banger's `EnemyBangAnim.soundDeathVO` is also played when it blows itself up, which the game itself does not do.

## Hear them right away

In a level, press `F4` for a list of the monsters whose voice is replaced, and a digit key to spawn one near you. It takes a few
seconds to appear. This works in singleplayer and for the host, and the monster is a real one that everybody meets.

## Configuration

Settings are created on first launch in `BepInEx/config/ombolics.VoiceSwap.cfg`.

| Setting | Default | Description |
|---|---|---|
| `General.Enabled` | `true` | Master switch for the mod. |
| `General.PacksFolder` | `BepInEx/config/VoiceSwap` | Folder whose sub-folders are packs. |
| `General.DisabledPacks` | empty | Comma-separated pack folder names to skip. |
| `General.VoiceVolume` | `1` | Multiplier on the vanilla volume of each replaced slot (capped at 1). |
| `Prototype.AimGlobal` | `Vanilla` | Huntsman only: what its global aim layer does (`Vanilla`, `Silent`, `Voice`). |
| `Testing.SpawnMenuKey` | `F4` | Opens the spawn list. `None` turns it off. |

## Installation

Install with a mod manager (Gale / r2modman). Manual install: extract into `BepInEx/plugins/`.

## Compatibility

Client-side: no host requirement, no network traffic (except monsters the host spawns from the test list), safe to remove at any time. Verified against R.E.P.O. v0.5.4 only.
Do not combine with other Huntsman sound mods (frenchHuntsman, MetalGearHunter): the last one to load wins.
