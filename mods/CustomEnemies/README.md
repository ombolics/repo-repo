# Custom Enemies (prototype, not for release)

New monsters for R.E.P.O.

| Monster | Spawn key (host) | What it does |
|---|---|---|
| **Caroler** | `F1` | Wants a song from you, and attacks if you sing badly. Described below |
| **Test Monster** | `F10` | Chases, punches and throws exploding barrels. For trying out models: [TestMonster.md](Monsters/TestMonster.md) |

`F7` kills whichever is there. `F5`, `F6`, `F9` and `F12` are rendering diagnostics (`[Diagnostics]` in the config).

## The Caroler

A monster that wants a song. The **Caroler** walks up to a player it sees and stands there until that player has sung the song on
the screen. Sing it well enough and it leaves everybody alone for a while. Sing badly, stay silent or run away, and it attacks.

## Try it

1. Build: `dotnet build mods/CustomEnemies` (needs the game; the plugin is copied into `BepInEx/plugins`). If the game is not found
   automatically, add `"-p:GameDirectory=<drive>:/SteamLibrary/steamapps/common/REPO/"`.
2. **Practice:** `F8` starts a song just for you, also in the menu. `F8` again stops or closes it.
3. **The monster:** in a level, the host presses `F1` to spawn it. `F7` kills it.

Use headphones, so that other players' voices and the game do not reach your microphone.

## In multiplayer

- **Everybody needs the mod**, and the monster's folder `monsters/caroler/` next to the plugin (model and sounds; not part of this
  repository). Copying the whole `BepInEx/plugins/ombolics-CustomEnemies` folder is enough.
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
| The singer dies or leaves, or somebody knocks the monster out | the song is cancelled |

## What the panel shows

It sits at the top centre of the game's HUD and borrows the font and glow of the game's own mission text while running; no game
asset is part of the mod. Where the HUD is missing or hidden (main menu) it uses a canvas of its own with the same look.

- **Lyrics**: the current syllable is orange, sung ones are grey.
- **Note lane**: white bars are the tune and scroll past the orange line. Your voice is the trail over them (green = right note,
  red = wrong). Any key is fine: your voice is moved into the tune's key.
- **Meter**: the score of the last 6 seconds (the whole song at the end), with the threshold as a white mark. The thin line under it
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
content.

## Limits

- Only the melody and rhythm are checked, not the words: humming the tune passes.
- The monster is the kit's own kind (see `mods/MonsterKit`), not one of the game's enemies: only the spawn key brings it by default
  (`AutoSpawn` changes that), and it cannot be grabbed.
- Measured for every song with synthetic singing up to 2 semitones off (0.72 and up), another song sung instead (at most 0.48) and a
  Windows text-to-speech voice reading lyrics or chatting (at most 0.50). Real singers have not been measured properly; expect
  lower scores than the synthetic ones.

## The songs

Each start picks a random song, never the same one twice in a row. Turn songs off one by one in the `[Songs]` config section.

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
