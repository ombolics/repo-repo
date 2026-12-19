# Skins: custom looks for the Semibot (and maybe more)  (mod: Skins, game version: 0.5.4, status: idea)

*Process step: 0-2 done (baseline, intent, fit/risk). Review A (design) and B (feasibility) are open: they need the owner.
Origin: owner's idea, 2026-12-18. Mod name is a working title. Written without the game installed on this machine, so
nothing below is verified in the assemblies: every "how it works" line about the game's cosmetics code is an assumption.*

## Baseline (step 0)
- **The game already has a skin system.** Since v0.4.0 "Cosmetics Update" (2026-05-07) players customise their Semibot
  with cosmetic parts and colours. The wiki counts **547 cosmetics** (280 common, 131 uncommon, 105 rare, 31 ultra-rare;
  v0.5.0 added 10 more). They are unlocked by extracting **Cosmetic Boxes** -> **Tax Tokens** -> the token machine in the
  Service Station (no duplicates; when a rarity is complete the token pays money instead). Cosmetics are saved to the
  player's account, and v0.5.0 added a shop mirror. Worn parts react to each other (shrink, move, hide).
  Sources: wiki [Cosmetics](https://repo-2025horror.fandom.com/wiki/Cosmetics),
  [Cosmetic Boxes](https://repo-2025horror.fandom.com/wiki/Cosmetic_Boxes),
  [V0.4.0](https://repo-2025horror.fandom.com/wiki/V0.4.0), [Versions](https://repo-2025horror.fandom.com/wiki/Versions)
  (v0.5.0 entry), checked 2026-12-18. The wiki is fan-maintained: counts are approximate.
- **In the code:** about 23 `Cosmetic*` types and a `Cosmetics` menu page exist ([overview.md](../game/overview.md),
  [ui-and-debug.md](../game/ui-and-debug.md)); `GameManager.IsWIPActive(WIPTypes.Cosmetic)` shows cosmetics have WIP
  gating. **Nobody on this team has read how they are stored, synced and rendered yet** (no `.game-src` here).
- **Game version:** docs baseline is v0.5.4 (Steam build 26893562, [game/README.md](../game/README.md)); the wiki's newest
  entry is v0.5.0 (2026-10-29). Fast-moving game: v0.5.x already renamed things.
- **Existing mods (Thunderstore, checked 2026-12-18), this area is already crowded:**
  - `Xuaun/MoreHeadBridge` 3.1.1 (~35.7K downloads): turns MoreHead `.hhh` cosmetic files into vanilla cosmetics: same menu,
    multi-equip, per-cosmetic colours, animated colours, a following "Mini-Semibot"; outfits and colours synced to other
    players. Needs REPOLib 4.5.1, game >= 0.5.2. Page implies other players need the mod to *see* some of it (inference).
    Source: <https://github.com/xuaun/MoreHeadBridge>.
  - `Purtzel_HD/SkinCopy` 1.4.0 (~5.2K): F3 player list, copy another player's outfit/colours, saved outfits (up to 1000).
    **Only the user needs it**; the new look travels through the game's normal sync (only unlocked cosmetics apply).
  - `Aori/MixAndMatchCosmetics` (wear any number, optional unlock-all), `Pxntxrez/UnlockAllCosmetics`,
    `BOT10/MoreRepoCosmetics`, `Thighs/ThighsCosmetics`, `Xuaun/RepoPride`, `Omniscye/Pokemon_Cosmetics`,
    `Omniscye/Sims_Cosmetics`, `KurayamiAkari/REPO_Reimagined_Cosmetics`, plus an RGB-colour mod and packs (FNAF, TF2 hats).
  - `JustSomeDevGuy/EnemySkinManager` 0.1.1 **alpha** (~53.8K downloads, 26 dependants): enemy re-skins (materials and
    textures only), API in code and about to be rewritten, **multiplayer sync not implemented**, skins not persistent.
  - Press: [PC Gamer, best REPO mods](https://www.pcgamer.com/games/horror/best-repo-mods) lists cosmetics among the
    popular categories. Searches were quick; there may be more mods than listed.
  - **Not found in the search (not proven absent):** a re-skin of valuables / items / cart / extraction point, a synced
    enemy skin framework, a host-pushed "everyone looks like X" mode.

## Intent (step 1)
- **Pitch:** *Different skins* = look changes the base game and the existing mods do not give: a decision for the owner,
  see the options below. Without a gap, this idea is "install MoreHeadBridge".
- **What "skin" can mean (pick one for v1):**
  | | Option | Overlap with existing | Art cost |
  |---|---|---|---|
  | A | **Own content pack**: new cosmetic parts/colours for the Semibot, shipped through the vanilla cosmetics system | High: MoreHeadBridge + `.hhh` packs, REPOLib | High (3D models in Unity) |
  | B | **Whole-body / texture skin** (retexture or material of the Semibot body, not an add-on part) | Unknown: not found | Medium (textures) |
  | C | **Enemy skins, synced** (a skin pack using EnemySkinManager, or a host-assigned skin for everyone) | Partial: EnemySkinManager has no sync | Medium (textures) |
  | D | **Valuable / item / cart skins** (visual retheme) | Not found | Medium |
  | E | **Quality-of-life on top of what exists** (e.g. outfit presets per squad, host-forced "uniform") | SkinCopy covers part | Low |
- **Target aesthetic (MDA):** *expression* (look how I made my robot), *fellowship* (matching squad, in-jokes, funny
  debrief), some *discovery* (new looks to find). Risk: **tension**: a loud/bright skin on enemies or valuables can break
  the horror readability (enemy silhouette, valuable visibility), and a skin that hides a teammate's identity or looks
  like an enemy confuses the squad.
- **Problem in the baseline:** to be confirmed at Review A. Candidates: the 547 vanilla parts are unlockable only through
  luck/progress; there is no whole-body retexture; enemies cannot be re-skinned with sync; squads cannot share a look.
- **Pillars (max 3):** (1) *Keep the tension*: no skin makes enemies or valuables harder to read than vanilla (or it is
  opt-in per player). (2) *Squad first*: a look that others see and talk about; the host decides in lobbies where it
  affects everyone. (3) *Vanilla-safe and reversible*: removing the mod falls back to the default look, never breaks a
  save, a vanilla client does not error.
- **Non-goals (v1):** new 3D models for the vanilla cosmetic slots (until A is chosen), changing what cosmetics are
  unlocked or the token economy, sound/voice changes, gameplay stats tied to a skin (no pay-to-win), UI re-skins,
  replacing other cosmetic mods.
- **Success criteria (falsifiable; to be fixed once the option is chosen):**
  1. In a 2-player test (host + client, both with the mod) the client sees the other's custom skin within 5 s of a level
     load, in the shop and in a level.
  2. A **vanilla** client joining the same lobby sees the default look and its log has no new errors.
  3. Disabling or removing the mod returns the player to a valid vanilla look without a reset of cosmetics or tokens
     (save untouched).
  4. In a squad playtest at least half the players mention the skins unprompted, and nobody says they could no longer
     tell a teammate from an enemy or find a valuable.
  5. No measurable frame-time regression with the skin active (technical, 6 players).

## Fit and risk (step 2)
- **Host-only or all clients:**
  - **Visible to others** = new rendering data the vanilla clients do not have: **every client needs the mod** to see it
    (yellow in [modding-limits.md](../game/modding-limits.md)); vanilla clients must keep seeing a default look.
    Reusing **already-unlocked vanilla cosmetics** (the SkinCopy approach) is *client-only*: the game's own sync
    carries it. That is the cheapest case; B/C/D with new textures are the "all clients" case.
  - **Only you see it** (local retexture) = green, client-only, no sync needed, but then it is "my view only".
  - Enemy / valuable skins: choose between a *deterministic* skin (derived from the level seed or enemy id, no network
    traffic) and a host-assigned one (needs a sync channel). EnemySkinManager shows the sync is the part that is missing.
- **Patch targets / REPOLib (all unverified):** the `Cosmetic*` types and the cosmetics menu page; the player avatar's
  visual/renderer setup (`PlayerAvatar` has a visuals child, see [player.md](../game/player.md)); where outfits are
  stored and synced (stats/save or Photon custom properties, see [stats-and-saves.md](../game/stats-and-saves.md),
  [networking.md](../game/networking.md)). REPOLib is the community route for new cosmetic content; the ecosystem builds on
  it (MoreHeadBridge requires 4.5.1). Packaging assets means an Asset Bundle built in Unity, which this repo has no
  pipeline for yet (Core/test split does not apply to assets).
- **Known conflicts:** MoreHead / MoreHeadBridge, SkinCopy, MixAndMatchCosmetics, UnlockAllCosmetics, MoreRepoCosmetics,
  any mod that patches the cosmetics menu or avatar renderers; EnemySkinManager and `ColorfulEnemyVariants` for enemy
  skins. Plan: build on them (depend on or register through the same route) instead of patching the same methods.
- **Removal behaviour:** cosmetics are saved to the player's **account** (wiki trivia, and a Steam Cloud caveat from the
  UnlockAllCosmetics page). If the mod writes an unknown cosmetic id into that save, removing the mod might leave a broken
  or empty slot. Must be verified (prototype question 3) before any release; never edit save files (red in
  modding-limits).
- **Legal / content:** TF2 hats, FNAF, Pokemon and others in the existing packs are third-party IP; our art must be our
  own or licensed. Not a code issue, but it decides what we can ship on Thunderstore.
- **Biggest unknowns -> prototype questions:**
  1. **Where do outfits live and how are they synced?** (read-only spike on the `Cosmetic*` types, no mod code): which
     data identifies a cosmetic (id, index, string path), is it in the save, who sends it to whom.
  2. **Can a new look be shown to a second client without desync, and does a vanilla client fall back cleanly?**
  3. **What happens to the save/outfit when the mod is removed?**
  4. **Gap check:** is any of options B-E really free? (30-minute Thunderstore/GitHub search per option, plus asking the
     owner what they saw that is missing.)

## Prototype (step 3)
- **Proposed first spike (no mod code, about 1-2 days):** decompile with `tools/decompile-game` and write the answers to
  unknowns 1 and 3 into `docs/game/cosmetics.md`. Cheap, and it can kill or reshape the idea by itself.
- **Then, only if the spike and Review A leave a gap:** *Can one custom texture (greybox: a flat colour or a checker) be
  applied to the local Semibot and appear on a second client that also has the mod, while a vanilla client sees the default
  and logs no errors?* Greybox: hard-coded texture, no menu, no config UI, one level. Timebox **1 week** after the spike
  (our rule says 2 weeks for mechanics; this is visual-only), then go / change / kill.
- Result / decision: *pending*

## Playtests (step 6)
- *Not started. Needs a human squad with the game.*

## Balance (step 7) & Release notes (step 9)
- *Not started. Open reviews: A, B (owner), D, E, F (a human with the game). Sound/VFX and UI polish come in step 8.*
