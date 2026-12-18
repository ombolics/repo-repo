# Loading-screen preview overlay  (mod: LoadingPreview, game version: 0.5.0, status: idea)

> Process step: 0-2 done (baseline, intent, fit and risk). Reviews A and B are open: they need the owner.
> Nothing here is verified against the game assemblies yet; items marked **[unverified]** come from memory or
> inference and must be checked with ILSpy (AGENTS.md section 7).

## Baseline (step 0)
- **Current behaviour:** the squad leaves the lobby/shop through the truck, a loading screen with per-level graphics is
  shown, then the level appears. The level, its enemies and its room layout are random and the players learn them only
  after landing. (Owner's description of the loop; the wiki lists 5 normal levels + Service Station + Disposal Arena,
  [Locations](https://repo-2025horror.fandom.com/wiki/Locations).)
- **Game version:** v0.5.0 "The Sunstone Update", 2026-10-29 (latest entry in the wiki
  [Updates](https://repo-2025horror.fandom.com/wiki/Updates) body; the page's own header comment still says V0.4.4.3,
  so it is stale). Hotfixes after that date are unknown.
- **Enemies:** 30 monsters in danger levels 1-3, spawn count depends on level ([docs/entities.md](../entities.md),
  wiki [Monsters](https://repo-2025horror.fandom.com/wiki/Monsters)).
- **Loading-related updates:** v0.1.2.31/.32 added per-level loading graphics; v0.2.x added a "Stuck in Loading"
  prompt; v0.3.1 and v0.5.0 reduced freezes during level loading and keep microphone input running between levels.
  Loading is therefore short and is being actively tuned by the developer, so a long animation would fight it.
- **Existing mods (Thunderstore, searched package names/descriptions only, 7264 packages, 2026-12-18):**
  - [Jazzyy-Enemy_Timer](https://thunderstore.io/c/repo/p/Jazzyy/Enemy_Timer/): in-level enemy list + respawn timers.
  - [Zichen-MoreUI](https://thunderstore.io/c/repo/p/Zichen/MoreUI/): in-level HUD with monster stats and level info.
  - [Kistras-Valuables_Scanner](https://thunderstore.io/c/repo/p/Kistras/Valuables_Scanner/): scan nearby things in-level.
  - [KurayamiAkari-REPO_LoadingScreen](https://thunderstore.io/c/repo/p/KurayamiAkari/REPO_LoadingScreen/) (deprecated)
    and [FeralElf-The_TARDIS](https://thunderstore.io/c/repo/p/FeralElf/The_TARDIS/): replace the loading *look*.
  - [Omniscye-Repo_Dynamic_Menus](https://thunderstore.io/c/repo/p/Omniscye/Repo_Dynamic_Menus/) (deprecated): generates
    a live level preview as menu backdrop (shows level generation can run outside a normal run).
  - Spawn controllers that change *which* enemies appear: Enemy_And_Valuable_Spawn_Manager, Index154-SpawnConfig.
  - **Gap:** none found that shows the *upcoming* level and its enemies on the loading screen.

## Intent (step 1)
- **Pitch:** while the truck loads, a roulette-style overlay spins through the possible levels, lands on the real one,
  then reels out the monsters waiting there, so the squad can talk about it before touching the ground.
- **Target aesthetic (MDA):** anticipation/dread as a ritual (the reveal is a tension moment), and fellowship (the squad
  plans out loud). **Risk:** knowing the monsters removes surprise/discovery, which is a core part of the horror.
- **Problem in the baseline:** the loading screen is dead time; squads get no information to plan with and no "moment"
  before the level starts.
- **Pillars served:** (1) Keep the tension: the reveal is theatrical and can be redacted by config; (2) Squad first:
  it creates a shared moment and talk before landing; (3) Play nicely: pure display, optional, no gameplay change.
- **Non-goals (v1):** changing which level or enemies spawn (that is feature B, the veto vote:
  [loadingpreview-enemy-veto.md](loadingpreview-enemy-veto.md); when B is on, this overlay shows its result); adding a delay to loading; previewing room layout/modules
  (the owner mentioned it on the voice call; see open questions); the Service Station and Disposal Arena (no monsters
  to preview); new content, so no REPOLib.
- **Success criteria (falsifiable in a playtest):**
  1. In at least 4 of 5 squad sessions someone comments on the preview aloud during loading.
  2. Within 1 minute of landing, testers can name the level and at least 2 of the monsters shown, without help.
  3. Loading-to-control time with the mod is within 0.5 s of vanilla (measured, same machine).
  4. At least 4 of 5 squads rate the level "still tense" at the same level as a vanilla control run.
  5. With `Enabled = false` the game behaves as vanilla and `LogOutput.log` shows no errors from the mod.

## Fit and risk (step 2)
- **Host-only or all clients:** the overlay is client-side UI, but the enemy list is decided by the host
  **[unverified]**. Proposed: everyone with the mod sees the overlay; the host broadcasts the data (custom Photon
  event/RPC); a client without the mod sees nothing; a mod client under a vanilla host degrades to level only (if the
  level is synced) or shows nothing. Needs a decision before prototype 2.
- **Patch targets (names confirmed to exist in game 0.4.4, behaviour and 0.5.0 unverified):** `RunManager.ChangeLevel`,
  `LoadingUI` (already has level number/name texts and a level animation with a completion RPC), `LevelGenerator.Generate`,
  `EnemyDirector.PickEnemies`. See [docs/game](../game/level-loading-and-enemies.md). Postfix only, read-only, so the mod cannot alter
  generation or desync it.
- **Biggest technical risk:** *when* the enemy list exists. If enemies are only chosen after the loading screen is gone
  (or on the host only), the feature shrinks to "level only" or needs a second source. Room layout is very likely generated
  even later **[unverified]**.
- **Known conflicts:** TARDIS and any loading-screen replacer (same UI); spawn controllers (SpawnConfig, Spawn_Manager)
  must be read *after* they act, so the overlay shows what really spawns; MoreUI/Enemy_Timer overlap in function only.
- **Removal / save behaviour:** display only, no save or run state touched, safe to uninstall.
- **Spoiler/tension risk:** mitigated by a config detail level (`LevelOnly` / `LevelAndCounts` / `Full`), per-danger-level
  redaction ("???"), and a host setting that all clients follow.
- **Unknowns -> prototype questions:**
  1. At the moment the loading screen is up, do the host and a client already know the level and the enemy list? (log only)
  2. Is the real load window long enough to read a static list, and does an overlay survive the load without errors?

## Prototype (step 3)
- **Proposed, not started.** Timebox 3 working days, greybox only (log + plain IMGUI text, no animation).
  - P1 (day 1): read-only Harmony postfixes that log, with timestamps, on host and on a client: the next level and the
    enemy list, relative to the moment the loading screen appears. Answers unknown 1.
  - P2 (days 2-3): an ugly text overlay on the loading screen showing level + enemy names; measure load time vs vanilla.
    Answers unknown 2.
  - Gate: go (data is available in time) / change (level only, or move the hook) / kill (nothing usable before landing).
  - Needs a human with the game; the agent cannot run or compile plugin code here.
- Result and decision: _open_.

## Playtests (step 6)
_(none yet)_

## Balance (step 7) & Release notes (step 9)
_(none yet)_
