---
name: new-monster
description: Adds a playable monster to a R.E.P.O. mod, usually one that already exists, from a short description and an animated model file (.glb/.fbx); compares it with the game's own monsters and carries it to a confirmed playtest. Use to make a new monster or enemy from a model, to continue one that is half done, or to find out what a monster lacks compared with the originals.
---

# New monster

The **kit** is `mods/MonsterKit` (+ `.Core`, + tests): everything a monster can do, compiled into each mod that imports it. A
monster is one small **definition** file in its mod, `mods/<Mod>/Monsters/<Monster>.cs`, that says how it differs from the kit's
medium monster, plus its model and sounds. A mod can have any number of them. They live in
`mods/CustomEnemies` unless the user says otherwise; its `TestMonster` is the kit's test bed.

What the kit can do, what the game's own monsters can do, and the difference between the two is one document:
`docs/game/enemy-behaviour-comparison.md`, called **the comparison** here.

All commands below are `python .claude/skills/new-monster/scripts/monster.py <command>`; `--help` lists the options.

Two rules hold in every step:

- **The source model stays outside the repo**, and so do its file name, clip names and character name. The bundle and the
  sounds go into `mods/<Mod>/assets/monsters/<monster>/` only when their licence allows redistribution (the repo is public).
  Use the monster's name in code, docs, commits and issues. A clip that has to be named goes into the monster's config file in
  the game folder (`check` prints which one), which is not in the repo.
- **Say what was proven.** "Compiled", "unit-tested" and "seen in the game by the user" are three different claims.

Continuing a half-done monster: read its sheet (`docs/features/<Monster>-monster.md`), whose status line names the last
finished step, and go on from there. Asked only what a monster lacks: do step 2 for it, then step 7's comparison.

## 1. Look at what you have

Run `doctor` (it also lists the mods and their monsters), then `inspect <model>`. Then ask for whatever is still open, in one
round: the description, **which mod it goes into**, the wanted height, and whether the model may be given to others (own work or
a licence that allows it) or is for private testing only. Expect an existing mod; make a new one only if the user says so.

Done when `doctor` has no MISSING line, `inspect` shows which clip every state would play, and all four answers are known.
A model without animations, or a missing Unity editor, stops here: tell the user what to get.

## 2. Compare it with the game's own monsters

1. Is the comparison still true? Its first paragraph names a game version; the first lines of `BepInEx/LogOutput.log` name the
   installed one. If they differ, say so to the user, and re-check the rows you rely on in the installed game.
2. From "The game's monsters one by one", pick the **two or three originals** nearest to the user's description.
3. Copy [SHEET.md](SHEET.md) to `docs/features/<Monster>-monster.md` and fill in "Compared with the game's monsters": every
   mechanic of the side-by-side table, and every special ability of the picked originals. Each row says what the
   originals do, what this monster will do, and one of: **has**, **weaker**, **missing**, **left out on purpose**.
4. For each weaker or missing row write what closing it takes (the comparison has the sizes) and recommend: now, later, or never.

Done when no mechanic of the table and no special ability of the picked originals is without a row and a recommendation.

## 3. Finish the sheet and get a go

Fill in the rest of the sheet. Every phrase of the user's description lands in one row: a setting, a clip, a sound, or new
behaviour. A gap the user wants closed now is new behaviour too.

Show the user the gaps and the sheet, and wait for go / change / kill and for their choice on each gap. In the same message ask
whether to open the GitHub issue that `AGENTS.md` section 2b wants for a new idea.

Done when no phrase of the description is without a row, each gap has the user's decision, and the user has said go.

## 4. Add it to the mod

1. New mod only: `tools/new-mod.sh <Mod>` first.
2. `add <Mod> <Monster>`. It writes the definition, makes the project compile the kit, and picks a spawn key no other mod here
   uses. For the first monster of a mod it prints the lines for `Plugin.cs`; put them in by hand, because only you can see
   which paths of `Awake` return early.
3. Put the sheet's numbers into the definition's `Defaults`. The names are the settings in `mods/MonsterKit/MonsterConfig.cs`,
   written as `[nameof(MonsterConfig.<Setting>)] = value`, so that a wrong name does not compile.
4. New-behaviour rows: follow [BEHAVIOURS.md](BEHAVIOURS.md) for each.
5. The mod's own `README.md` (what the monster does, from a player's view; who needs the mod) and, if it has one,
   `CHANGELOG.md`. The version is bumped at release, not here.
6. Verify, all of it warning-free:

   ```sh
   python .claude/skills/new-monster/scripts/monster.py check <Mod>
   dotnet test RepoMods.Core.slnf --configuration Release
   dotnet build mods/<Mod> --configuration Release -p:UseGameLibs=true -o "$TEMP/<Mod>-gamelibs"
   dotnet build mods/<Mod> --configuration Release -p:GameDirectory=<game>/   # also installs the plugin
   ```

   Run the two builds one after the other (they share `obj/`). `doctor` prints the game folder. The last one fails while the game is running, because the DLL is
   locked. If you changed the kit, build every mod that `doctor` lists with a monster.

Done when the four commands pass, `check` lists every setting row of the sheet, and its "switched off" line holds nothing that
the sheet does not leave out on purpose.

## 5. Bundle the model

`bundle <Monster> <model> --height <metres>`, in the background: the first run sets up a Unity project and takes minutes.
It imports the model with the animation type the kit needs, measures it, builds the bundle and copies it to the monster's
folder in the game. It uses its own Unity project, so the user's Unity windows can stay open.

Act on what it prints:

| It says | Do |
|---|---|
| `Scale = x` | Set `Scale` in the definition |
| a walk or run clip moves the body | The model slides and snaps back. Ask for an in-place version of the clip |
| feet are not at height 0 | It floats or sinks. Ask for a model with its origin between the feet |
| `<- fallback`, or `MISSING` | Choose a better clip with the user: `ThrowClip`, `NoticeClip` and `StunClip` take an exact name. Without any throwing clip use the attack clip, or set `ThrowEnabled` to false |
| Unity ended with an error about terms or a licence | The user has to open Unity Hub once and accept or sign in |

Done when `check <Mod>` finds the model in the game and every state in the clip table plays something the user agreed to.

## 6. Sounds

`sounds <Monster>` shows which file plays when. The files go into the monster's `sounds` folder and are chosen by words in
their names. If the user has none, look for CC0 packs (OpenGameArt, Kenney, freesound), check the licence on each page,
list source and size, and download only after a yes. Rename files to the words the tool knows, run `sounds <Monster> --fix`,
and note every source in `sounds/SOURCES.txt`.

Done when each moment has a sound or the user accepted that it stays silent, and nothing is listed as NEVER PLAYED.

## 7. Playtest until it is right, then compare again

You cannot play the game; the user can. Go through [PLAYTEST.md](PLAYTEST.md) with them.

Then go down the sheet's comparison once more, now with what they saw: a row stays **has** only if they saw it happen. Tell
them in a short list what still separates this monster from the originals, and ask what to close next; each yes goes through
step 4 again.

Done when every playtest row is confirmed by the user or struck by them, and every comparison row is **has**, or the user has
accepted it as it is.

## 8. Close

- Sheet: status, playtest results, final numbers. README: what the monster does now, what was never tested.
- A new ability went into the kit: add its row to the comparison's side-by-side table and take it out of "What the kit does not
  have". Something new you learned about the game: `docs/game/`. A trap that this skill did not warn about: the file here that
  should have.
- Report by claim (compiled / tested / seen in the game). Commit and push only when asked.

Releasing the mod is a separate job, `/release`. The package then also needs each monster's bundle and sounds, copied from
the game folder into `mods/<Mod>/assets/monsters/<monster>/` and listed as `[[build.copy]]` entries with the target
`plugins/monsters/<monster>/`, and only models that may be distributed.
