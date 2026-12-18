# Enemy veto vote before loading  (mod: LoadingPreview, game version: 0.5.0, status: idea)

> Process step: 0-2 done at brief level. Reviews A and B open. Builds on
> [loadingpreview-loading-overlay.md](loadingpreview-loading-overlay.md) (feature A, read-only overlay).
> **[unverified]** = from memory/inference, check with ILSpy before relying on it.

## Baseline (step 0)
- Enemy selection per level is random and decided by the host; players have no say (owner's description; see the
  baseline in feature A, and [docs/entities.md](../entities.md) for the 30 monsters and danger levels 1-3).
- **Pool sizes (wiki, v0.5.0, checked 2026-12-18):** 5 normal levels (Headman Manor, McJannek Station, Swiftbroom
  Academy, Museum of Human Art, Sunstone Valley Resort) plus the non-selectable Service Station and Disposal Arena
  ([Locations](https://repo-2025horror.fandom.com/wiki/Locations)); 30 monsters: 9 at danger level 1, 12 at level 2,
  9 at level 3 ([Monsters](https://repo-2025horror.fandom.com/wiki/Monsters)). The veto bans a *monster*, never a
  level, so the level count does not matter. Whether every level can spawn every monster is **[unverified]**: if a
  level has a smaller own pool, the guard below matters more.
- Mods that already change *which* enemies appear: Enemy_And_Valuable_Spawn_Manager (host disables enemies/levels),
  Index154-SpawnConfig (groups, weights). Both are host configuration, **not** a per-run squad vote. Searched
  Thunderstore names/descriptions only (2026-12-18); no per-player veto found.

## Intent (step 1)
- **Pitch:** before the truck starts loading, every player votes for one monster they do not want to meet. The host
  draws one vote at random (every vote has the same chance, so a monster with more votes is more likely to win); the
  monster on the winning vote is **banned for that level**. Only then do loading and the overlay animation begin, so the
  preview shows the real result. Example: 3 players, 3 different votes -> each monster has a 1/3 chance to be the banned one.
- **Target aesthetic (MDA):** fellowship and expression (a squad ritual: "who is scared of what?"), plus tension from a
  hand-made danger. **Risk:** a player who vetoes their nightmare monster removes the thing that scares them most and
  can make runs easier or safer; repeated vetoing of the same monster can flatten variety.
- **Problem in the baseline:** a squad that hates one specific monster (or a mixed-experience squad) has no way to
  shape the run except by host config files.
- **Pillars served:** (2) Squad first: a decision made together; (3) Play nicely: optional, host-controlled, vanilla
  when off. **Pillar 1 risk:** keep the tension: at most one monster is banned per level, so the level is never emptied of danger.
- **Non-goals (v1):** banning more than one monster per level; changing the total threat budget; letting players pick monsters they *want*;
  voting on the level itself (open question); voting during a level.
- **Design rules to prove in Core (owner's rule, 2026-12-18):** each player casts exactly 1 vote; exactly one vote is
  drawn, with equal probability per vote (P(monster) = its votes / all votes); the drawn monster is removed from that
  level's pool. Abstaining players and players without the mod add no vote; with no votes nothing is banned.
  Guard (our proposal): a ban is skipped if it would leave fewer than `MinPoolPerDangerLevel` monsters (config, default 3)
  in that danger level's pool on that level; this protects small or modded pools.
  *Our assumptions, not yet confirmed:* the game's enemy count and danger budget stay as vanilla, so a banned monster is
  replaced by another from the same danger level; a vote for a monster that could not have spawned on that level
  is still a valid vote (it just may change nothing).
- **Success criteria (falsifiable in a playtest):**
  1. Over many simulated draws the banned monster matches the vote shares (Core test), exactly one monster is banned
     per level, and in at least 10 real levels the banned monster never spawned (in-game log).
  2. In at least 4 of 5 squad sessions the squad discusses the votes aloud before starting.
  3. Squads rate runs "still tense" at the same level as a vanilla control run (at least 4 of 5).
  4. No desync: all clients see the same enemy set in the multiplayer matrix (Review D).
  5. With `Enabled = false` the game picks enemies exactly as vanilla.

## Fit and risk (step 2)
- **Authority:** host-only for the decision. Players need the mod to vote; the host must have it, clients without the
  mod cannot vote and are simply not counted. Votes travel to the host with REPOLib's `NetworkedEvent` (`RaiseMasterClient`; works in singleplayer), which makes REPOLib
  a hard dependency.
- **Patch target:** `EnemyDirector.PickEnemies` (exists in game 0.4.4 with `enemiesDifficulty1/2/3`; behaviour and 0.5.0 still
  unverified, see [docs/game](../game/level-loading-and-enemies.md)). This is a
  *behaviour* patch, much riskier than the read-only overlay: it must run after other spawn mods or cooperate with them.
- **Where does the vote UI live?** Needs a moment before loading starts, most likely in the truck at the "start level"
  step **[unverified]**; UI technique (IMGUI, or MenuLib for game-styled menus) is a prototype decision.
- **Known conflicts:** SpawnConfig, Spawn_Manager, any mod replacing enemy selection. Order of patches must be tested.
- **Removal / save behaviour:** votes are per level and not saved; uninstalling leaves no state. Safe.
- **Core fits well:** the vote -> weight -> selection maths is pure and unit-testable in `LoadingPreview.Core`
  (invariants: exactly one monster banned or none, probability equals vote share, deterministic with a seed). Numbers go in config.
- **Biggest unknowns -> prototype questions:**
  1. Can the host's enemy pick be influenced with a postfix/prefix without breaking the danger budget or other mods?
  2. Is there a usable moment and UI hook to collect votes before loading starts?

## Prototype (step 3)
- Proposed after feature A's prototype answers where the enemy list is created. Decision (go | change | kill): _open_.

## Playtests (step 6)
_(none yet)_
