# Monster afterlife: the dead play as a random monster  (mod: SpectatorToMonster, game version: 0.5.0, status: idea)

*Process step: 0-2 done (baseline, intent, fit/risk). Review A (design) and B (feasibility) are open: they need the owner.
Origin: owner's voice-call idea, 2026-12-18. Mod name is a working title.*

## Baseline (step 0)
- **Death today:** a dead player becomes a spectator and a **Death Head**. Since v0.3.0 the head has a battery that recharges
  while dead; spending it lets the player possess the head and push it around to interact with the living (v0.5.0: possessed
  heads can now discover valuables). Dead players can come back through the **Defibro** item or the truck healer, and a run
  ends when every player is dead (Disposal Arena). So a dead player has only a little to do. This is the problem.
  Sources: wiki [Updates](https://repo-2025horror.fandom.com/wiki/Updates) (v0.3.0, v0.5.0 notes), checked 2026-12-18.
- **Game version:** v0.5.0 "Sunstone Update", 2026-10-29 is the newest entry on the wiki Updates page (its header comment
  still says 0.4.4.3, so the page is not fully maintained). *Not verified against the installed game.*
- **Monsters:** 30 types, danger levels 1-3 ([docs/entities.md](../entities.md)). Enemy AI is host-driven in vanilla
  (assumption, **verify in the assemblies**). "Blind old man" in the call = Huntsman (detects by sound/touch).
- **Existing mods (Thunderstore, checked 2026-12-18), this area is already crowded:**
  `repocacus/DeadPossession` 0.7.79 (WIP; dead players possess monsters for a limited time, host-configurable, needs REPOLib),
  `ChipiChapaCorp/Monster_PvP` 0.6.3 (play as monsters, switch creatures, hunt friends),
  `M1evo/PossessMonster` 1.0.11 (walk around as an enemy after death), `thOoOv13/EnemyBeamer_Possession` (one monster),
  `DougHRito/SpectateEnemies` (spectate only), `Sweet_team/I_Am_Item` (possess a random valuable),
  `sukunabikona/REPO_Werewolf` (hidden-role mode), `Cronchy/DeathHeadHopper` (4M downloads, enhanced head).
  **None found does all of:** lobby switch, random assignment of a *new* monster instance, hidden identity, monster-team
  one-way voice. Whether that is enough of a difference is Review A's question.

## Intent (step 1)
- **Pitch:** Death is not a penalty but a role change: in "entity mode" a dead player is reborn as a randomly drawn monster
  (a fresh instance, duplicates allowed) and hunts their former squad with that monster's own actions.
- **Target aesthetic (MDA):** *tension* (survivors never know who is behind a monster), *fellowship / expression*
  (the dead stay in the game and act as a second team, funny debrief). Risks: **tension** if monsters become too
  smart/coordinated, **fellowship** if the dead gang up unfairly, and frustration if the hunter role is boring or random draws
  are bad (a weak monster).
- **Problem in the baseline:** dead players wait with little to do until the run ends.
- **Rules agreed in the call:**
  1. A lobby switch, set **before the run**, shown clearly in the lobby: *Classic* (death head, revive) or *Entity mode*.
  2. On death the **game** draws the monster (no choice). A new instance is spawned, so two dead players can both be the
     same monster and nobody waits. No free monster needed.
  3. If the player-controlled monster dies, the player is a spectator only (no second life).
  4. Survivors **cannot tell** a player-controlled monster from an AI one; the squad talks it through at the end of the round.
  5. Monster-players form a separate team: they see each other (e.g. a faint outline) and have their **own proximity voice**
     channel. Survivors never hear it.
  6. Hearing is **one-way**: monsters hear nearby survivors, survivors do not hear monsters' voices.
- **Pillars (max 3):** (1) *Keep the tension*: more menace, no rescue. (2) *Squad first*: hidden identity, reveal and talk
  at the end. (3) *Opt-in and vanilla-safe*: host toggle, off = vanilla.
- **Non-goals:** choosing the monster, respawning a second time, balancing each of the 30 monsters one by one in v1, new
  monsters or content, changing the economy, PvP score or win conditions beyond the existing run.
- **Success criteria (falsifiable in a squad playtest, 4-6 players):**
  1. At least 80% of dead players stay in the session until the round ends (baseline measured in classic mode first).
  2. In the end-of-round talk, survivors identify fewer than half of the player-controlled monsters.
  3. At least half of the survivors say unprompted that they changed how they speak (whispering) or move.
  4. Dead players rate "I had something fun to do" higher than in classic mode (simple 1-5 question).
  5. No desync/crash across a 6-player run with 2+ monster-players (technical).

## Fit and risk (step 2)
- **Host-only or all clients:** **All clients need the mod.** Dead players need input, camera and voice routing for
  the monster; every client must know the mode and show the monster team's outline. Host must run it for the lobby switch.
  Document in the README; clients without the mod are a likely desync, so decide whether to check versions on join.
- **Patch targets (unverified, find with ILSpy, see AGENTS.md section 7):** player death/spectate handling, enemy spawning and
  enemy AI/controller ownership under Photon PUN, per-enemy input hooks, voice chat group/interest routing, lobby UI for the
  switch. **REPOLib:** probably not for content, maybe helpful for network registration; check 4.5.2 compatibility with 0.5.0.
- **Known conflicts:** Monster_PvP, DeadPossession, PossessMonster, DeathHeadHopper, SpectateEnemies, HostToolkit-type spawn
  mods, anything that patches death/spectate or enemy control. Plan: detect and warn rather than fight them.
- **Removal behaviour:** monsters and teams are transient run state; removing the mod must not touch saves. Mid-run mode
  changes are out of scope (host toggle only in the lobby).
- **Open design gaps (not decided in the call):** the game-over rule (does a monster-player count as dead? vanilla: all dead
  ends the run); whether Defibro/truck revive still work in entity mode (a revived player has a live monster on the map?);
  what happens to the monster team at level change and in the Service Station/Arena; per-monster controls for ~30 types;
  fair draw (avoid always getting a harmless monster); AI-spawn budget (do player monsters count against the level's danger
  budget); monsters hearing survivors may be too strong, so tunable.
- **Biggest unknowns -> prototype questions:**
  1. **Authority:** can a dead client control a freshly spawned vanilla enemy through its AI/network ownership without desync?
  2. **Voice:** can we create a separate, one-way proximity voice group (monsters hear survivors; survivors do not hear them)?
  3. **Effort vs value:** the existing mods already cover part of this; is the combination (lobby switch + hidden identity +
     team voice) worth building rather than extending an existing mod?

## Prototype (step 3)
- **Proposed question:** *Can one dead client drive one spawned level-1 monster for a full level in a 2-player test, with the
  host seeing and syncing it correctly?* Greybox: hard-coded config, one monster, no UI, no voice. Voice (unknown 2) is a
  separate follow-up spike.
- **Timebox:** 2 weeks (our rule), then go / change / kill.
- Result / decision: *pending*

## Playtests (step 6)
- *Not started. Needs a human squad with the game.*

## Balance (step 7) & Release notes (step 9)
- *Not started.*
