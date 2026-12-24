# Custom Enemies (prototype)

New monsters for R.E.P.O.

| Monster | Test key (host) | What it does |
|---|---|---|
| **Caroler** | `F1` | Wants a song from you, and attacks if you sing badly. Described below |

`F7` kills it. `F5`, `F6`, `F9` and `F12` are rendering diagnostics (`[Diagnostics]` in the config).

## The Caroler

A monster that wants a song. The **Caroler** walks up to a player it sees and stands there until that player has sung the song on
the screen. It is tall and thin, bandaged from head to toe with its arms strapped to its body, and wears a Santa hat and a scarf.
While you sing it sways along. Sing it well enough and it leaves everybody alone for a while. Sing badly, stay silent or run away, and it
screams, runs after you and headbutts you.

It turns up by itself: the game may pick it for any level like its own monsters of danger level 2, at most once per level. It has 150
health and can be hit, shot, blown up, stunned and thrown around like the others. With enough strength (or a friend's help) you can lift
it with the grab beam; it kicks until you let go, and then it is after you. Killed, it leaves a valuable behind.

## Try it

1. **Practice:** `F8` starts a song just for you, also in the menu. `F8` again stops or closes it.
2. **The monster:** in a level, the host presses `F1` to call it right there instead of waiting for it. `F7` kills it.

Use headphones, so that other players' voices and the game do not reach your microphone.

## In multiplayer

- **Everybody needs the mod.** Models and sounds come with the package. If somebody in the room does not have it, the Caroler stays away
  for everybody, and the game goes on as without the mod.
- The monster picks **one** player and stays with that one until it is over. Another player who comes closer does not distract it.
- Only the singer's own microphone counts. It is read on the singer's machine before the voice chat mixes anything, so the others can
  shout as they like. They hear the singer through the game's voice chat as always.
- Everybody sees the same panel, with the singer's name, notes and score. The host's result decides.
- Only pitch and loudness numbers are sent to the other players, no extra sound.

| What happens | The monster |
|---|---|
| The song reaches the threshold | is content for 45 seconds, then may ask somebody again |
| The score stays too low for `Patience` seconds, or the singer is muted | attacks the singer |
| The singer gets further away than 8 m for 2 seconds | attacks the singer |
| The singer has no microphone, or has it switched off in the game's settings | lets them go |
| The singer does not have the mod, or the connection stalls for 6 seconds | lets them go |
| The singer dies or leaves, or somebody knocks the monster out or lifts it | the song is cancelled |

## What the panel shows

It sits at the top centre of the game's HUD and borrows the font and glow of the game's own mission text while running; no game
asset is part of the mod. Where the HUD is missing or hidden (main menu) it uses a canvas of its own with the same look.

- **Lyrics**: the current syllable is orange, sung ones are grey.
- **Note lane**: white bars are the tune and scroll past the orange line. Your voice is the trail over them (green = right note,
  red = wrong). Any key is fine: your voice is moved into the tune's key.
- **Meter**: the score of the last 6 seconds (the whole song at the end, where both halves count), with the threshold as a white mark. The thin line under it
  moves with your microphone; if no voice can arrive, for example while muted, a red text says so.
- **Verdict**: `KEEP SINGING`, `WRONG SONG!` with the seconds left, `ATTACK!` once the score stays under the threshold for `Patience`
  seconds, or `SPARED`. In practice the panel keeps scoring after an attack, so that the final result can be compared.
- **Result**: at the end, how much voice was heard, how many notes were right, and how well the ups and downs follow the tune.

Every finished song also writes a `Result of <song>:` line to `BepInEx/LogOutput.log`, for tuning the threshold.

## Configuration (`BepInEx/config/ombolics.CustomEnemies.cfg`)

| Entry | Default | Meaning |
|---|---|---|
| `Enabled` (`[Singing]`) | `true` | Off: no practice, and the host's songs are ignored on this machine |
| `SingKey` | `F8` | Start / stop |
| `Threshold` | 0.55 | Score needed (0 to 1). Lower = more forgiving |
| `Patience` | 3 | Seconds under the threshold before the attack |
| `Tempo` | 0.9 | 1 = as written, lower = slower |
| `Silence` | 0.004 | Input level that counts as silence |

Changes apply from the next song. In multiplayer the host's song settings count for everyone.

The monster has its own file, `ombolics.CustomEnemies.Caroler.cfg`; the `[Demand]` section holds its distances and the time it stays
content. `InRotation` in `[Lifecycle]` = `false` keeps it from turning up by itself (host). A change of `MaxHealth` counts after a restart.

## Limits

- Only the melody and rhythm are checked, not the words: humming the tune passes.
- Turning up by itself, being lifted and everything in multiplayer have not been played much yet.
- Tested for every song with synthetic singing: sloppy singing of the right song is spared; another song, a single droning note or
  only half of the song is not. Real singers have hardly been measured; expect lower scores than the synthetic ones.

## Credits

- Model and most animations: based on [The Wrapped](https://codyanka.itch.io/the-wrapped) by codyanka (CC0). Hat, scarf and the
  listening and dying animations were added for this mod.
- Sounds: CC0 recordings from OpenGameArt.org, listed with their pages in `monsters/caroler/sounds/SOURCES.txt`.

## The songs

Each song is one short verse or chorus, 9 to 16 seconds long. Each start picks a random song, never the same one twice in a row. Turn songs off one by one in the `[Songs]` config section.

| Id | Song | Rights |
|---|---|---|
| `jingle_bells` | Jingle Bells (chorus) | James Pierpont, 1857 |
| `kis_karacsony` | Kis karácsony, nagy karácsony | Hungarian folk song |
| `mennybol_az_angyal` | Mennyből az angyal | Traditional, printed in 1798 |
| `boci_boci_tarka` | Boci, boci tarka | Traditional nursery rhyme |
| `we_wish_you` | We Wish You a Merry Christmas | Traditional English carol |
| `happy_birthday` | Happy Birthday (to the Taxman) | Public domain in the EU since 2017, in the US by a 2016 ruling |

They are text files in `mods/CustomEnemies.Core/Singing/Songs/` (ABC notation, C major) that name their source; a new file there is picked up by
the next build. Only the melody and words are included, no recording or arrangement.
