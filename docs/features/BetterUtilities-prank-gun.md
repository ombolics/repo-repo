# Prank gun  (mod: BetterUtilities, game version: 0.5.4, status: idea)

*Process step: 0-2 drafted (baseline, intent, fit/risk). Review A (design) and B (feasibility) are open: they need the owner.
Origin: owner's idea, 2026-12-23. Ticket: not opened yet. Code facts were read in the local decompile of v0.5.4 (Steam build
26893562); nothing was compiled or played. Thunderstore facts are from package names, descriptions and three readmes, 2026-12-23.*

## Baseline (step 0)
- **Monster sounds are local.** Every monster sound is a `Sound` object (`AudioClip[]` plus volume, pitch, falloff) on the monster's
  components, played by each client itself. A client therefore already has the clips of every monster on the level.
- **Who is on the level:** `EnemyDirector.enemiesSpawned` holds every `EnemyParent`, filled on each client in `EnemyParent.Setup`.
  Despawned monsters stay in the list, so "present" can include one that is not walking around right now.
- **Noise and monsters:** a sound alone attracts nothing. Monsters come only if the host calls `EnemyDirector.SetInvestigate`;
  vanilla `ItemGun` does so with every shot (`investigateRadius`, 20 m by default in code; prefabs may differ).
- **Finding things:** items normally come from the shop. Valuables and cosmetic boxes are placed in the level by the host.
- **Recent updates:** v0.5.0 (2026-10-29) added the Pony, Sunstone Valley Resort, gamepad support and changes to gun handling
  ([wiki](https://repo-2025horror.fandom.com/wiki/V0.5.0)). The wiki has no page for 0.5.1-0.5.4.
- **Existing mods:**
  - [Swamp/EnemySoundboard](https://thunderstore.io/c/repo/p/Swamp/EnemySoundboard/) 1.4.0: closest. A menu that plays enemy sounds
    through the **host's** voice chat, from the host's own position.
  - [BleepBloop/PoltergeistProtocol](https://thunderstore.io/c/repo/p/BleepBloop/PoltergeistProtocol/) 2.2.1: **dead** players speak
    through a monster.
  - [Operation/TrollPack](https://thunderstore.io/c/repo/p/Operation/TrollPack/) 1.0.3: menu of screen and control pranks.
  - `eth9n/Mimic` (~4.2M downloads) and others: the reverse, monsters imitate players.
  - Not found (not proven absent): a findable item that puts a monster's sound **somewhere else** in the room.

## Intent (step 1)
- **Pitch:** find a toy gun, aim behind your friend, and the Huntsman hums right there. He is not there. This time.
- **Target aesthetic (MDA):** *fellowship* (pranks, shouting, revenge) and *tension*. **Main risk:** if fake sounds are common, squads
  stop believing real ones, and the horror goes flat. Hence few shots and only real monsters of this level.
- **Problem in the baseline:** living players have no way to scare each other except by voice.
- **Pillars:** (1) *Keep the tension*: a fake is indistinguishable by ear, so every sound may be real. (2) *Squad first*: found and used
  in play, no menu. (3) *Plays nicely*: no damage, nothing saved, can be switched off.
- **Rules (proposal; numbers are guesses for the prototype):**
  - 3 guns on every normal level, none in the shop or arena. Each in a different room, in the open, not in the start room.
  - Each gun is **tied to one monster of this level**, different ones where possible. No menu; you learn whose voice it is by firing.
  - A shot marks the point you aim at (up to 25 m). About 1.5 s later the sound plays **there**, not at the gun.
  - 3 shots per gun, 20 s between shots. Empty guns stay empty. The gun disappears at the end of the level.
- **Non-goals (v1):** fake monster visuals, damage, luring monsters (that is the [Decoy](https://github.com/ombolics/repo-repo/issues/28)),
  buying or upgrading it, own recordings.
- **Success criteria (falsifiable):** (a) without being told where, a squad finds at least 1 of the 3 guns on most levels;
  (b) in a session at least one victim runs, hides or calls out a monster that is not there; (c) after an hour players still react to
  real monster sounds; (d) the squad wants to keep it on for the next session.

## Fit and risk (step 2)
- **All clients.** The host places the guns and confirms shots; each client plays its own copy of the clip. A client without the mod
  would hear nothing. Message: gun, monster (its `PhotonView` id, **not** its list index: order may differ), sound slot, clip number,
  position.
- **Item, two ways:**
  - *Own light object* (like the Decoy): no REPOLib, invisible to vanilla clients, but we write pick-up, holding and syncing.
  - *Real game item through REPOLib:* grabbing, inventory and sync come from the game, but it adds BetterUtilities' first content dependency and
    needs an item prefab. Preferred for production if REPOLib works on 0.5.4 (not checked).
  - *Rejected:* respawning a vanilla gun prefab as ours. A player without the mod would hold a working weapon.
- **Sound choice:** a hand-made table, one or two recognisable slots per monster (for example `EnemyThinManAnim.notice`,
  `EnemyHunterAnim.soundAimStart`). Play a **copy** of the settings: `Sound.Play` returns nothing when its own source is inactive,
  which is likely on a despawned monster. Unknown (modded) monsters are skipped. If none is usable, no guns appear.
- **Patch targets:** probably few: a level-ready check, `EnemyDirector.enemiesSpawned`, `SemiFunc.LevelPointsGetAll` for places. The Decoy
  already shows the event channel (code 175; a prank gun needs its own code).
- **Conflicts:** VoiceSwap and other sound replacers change the same clips. That should help: the fake uses the swapped voice too, if both
  players have the same pack.
- **Side effect:** the gun reveals which monster is on the level. Accepted as a small reward, to be watched in playtests.
- **Removal:** intended to leave nothing in the save. To check: `ItemAttributes` registers items with `StatsManager`.
- **BetterUtilities fit:** its README promises abilities that take no inventory slot. A held gun changes that sentence.
- **Biggest unknowns -> prototype questions:**
  1. Is a monster sound, played at a chosen point without the monster, convincing by ear (direction, loudness, one-shot vs loop)?
  2. Do clips of a currently despawned monster play on every client?
  3. Is it funny more than twice?

## Prototype (step 3)
- **Question:** 1-3 above. **Timebox:** one evening. **Greybox:** no gun and no placement. A key fires at the aimed point, five monsters in the
  table, unlimited shots, two players with the mod.
- **Kill if** the victim can tell the fake by ear, or nobody laughs or flinches. **Decision:** open.

## Open questions for the owner
1. One fixed monster per gun (proposed), or the shooter chooses?
2. Should a shot also lure real monsters? Proposed: no in v1; it would make a prank cost something.
3. Are the guns marked on the map, or only placed in the open (proposed)?

## Playtests (step 6), Balance (step 7), Release notes (step 9)
- Not started. Reviews D, E and F need a human with the game.
