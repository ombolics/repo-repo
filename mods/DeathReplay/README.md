# DeathReplay

See how you died. The mod films you from behind all the time, keeps the last seconds before every death with sound and your own
voice, and plays them on a replay station in the shop.

**Early prototype.** For now you only get clips of **your own** deaths. Sharing them, so that the whole squad watches
everybody's deaths together, comes next.

## How to use

- Die. The clip is saved by itself: 8 seconds before and 2 seconds after.
- In the shop the replay station stands on your left when you step out of the truck, under a neon sign. Its menu lists the
  players with a numbered button for each death. Look at a button and press the game's interact key (E by default) to watch
  that death; press it again to go back. "Play all" plays everything.
- **F4** moves the station in front of you. Outside the shop it puts one there or takes it away.
- To try it without dying, press **F3** in a level: it saves a clip of that moment.

Works in singleplayer. There dying leads to the Disposal Arena instead of the shop: press F4 there, or in the next level.

Clips are forgotten when you leave the shop.

## Privacy

Clips contain what you hear, including the voices of others, and your own microphone (`RecordOwnVoice` turns that off).
In singleplayer the mod opens the microphone while you are in a level. Everything stays in memory on your computer: nothing is
written to disk or sent, and it is gone when you quit. Tell your squad that you are recording.

## Configuration

Settings are created on first launch in `BepInEx/config/ombolics.DeathReplay.cfg`.

| Setting | Default | Description |
|---|---|---|
| `General.Enabled` | `true` | Master switch for the mod. |
| `Controls.WatchKey` | `F4` | Moves the station (shop), puts one up or away (elsewhere). |
| `Controls.TestClipKey` | `F3` | Saves a clip without dying. `None` turns it off. |
| `Recording.SecondsBefore` | `8` | Seconds before the death (2 - 20). |
| `Recording.SecondsAfter` | `2` | Seconds after the death (0.5 - 5). |
| `Recording.FramesPerSecond` | `15` | Lower it if the game runs slower with the mod (5 - 30). |
| `Recording.Resolution` | `540` | Picture height in pixels (144 - 1080). |
| `Recording.Brightness` | `1.8` | Brightens dark places. 1 is as dark as the level (1 - 4). |
| `Recording.CameraHeight` | `1.7` | Metres above the player (0 - 4). |
| `Recording.CameraDistance` | `3.8` | Metres behind the player (1.5 - 8). |
| `Recording.MaxClips` | `12` | Clips kept; the oldest is dropped (1 - 20). |
| `Recording.RecordOwnVoice` | `true` | Records your microphone too. |
| `Recording.OwnVoiceVolume` | `1` | Loudness of your own voice (0 - 3). |
| `Screen.StationSize` | `1.7` | Width of the picture in metres (1 - 1.8). |
| `Screen.Volume` | `0.9` | Loudness of the monitor (0 - 1). |
| `Screen.SharpView` | `true` | Raises the game's own low resolution while you look at the monitor. |

## Installation

Install with a mod manager (Gale / r2modman). Manual install: extract into `BepInEx/plugins/`.

## Compatibility

Requires BepInEx. Only you need it; nobody else sees the station. It does not touch saves and can be removed at any time.
Built against R.E.P.O. v0.5.4.
