# VoiceSwap: replace enemy sounds with voice clips  (mod: VoiceSwap, game version: 0.5.4, status: prototype)

*Process step: 0-2 done (baseline, intent, fit/risk). Review A (design) and B (feasibility) are open: they need the owner.
Origin: owner's idea, 2026-12-18. Code facts below were read in the local `.game-src` decompile of v0.5.4 (build 26893562);
nothing has been compiled or played yet. Thunderstore facts checked 2026-12-18 and not tried in game.*

## Baseline (step 0)
- **How the game plays enemy sounds.** Every enemy sound is a serialized `Sound` object (field `Sounds` = `AudioClip[]`,
  plus volume/pitch/falloff) on the enemy's components, played locally on each client from animation events or the
  state/RPC handlers. No audio goes over the network, so swapping clips is a purely local change.
- **Huntsman (prefab `Hunter`, `EnemyHunter` + `EnemyHunterAnim`), sound slots that matter for a voice swap:**

  | Event | Called from | Slot(s) |
  |---|---|---|
  | Notices you / starts aiming | `EnemyHunterAnim.AimStart()` (animation event) | `soundAimStart` + `soundAimStartGlobal` |
  | Hurt | `EnemyHunter.OnHurt()` | `soundHurt` |
  | Dies | `EnemyHunter.OnDeath()` | `soundDeath` |
  | Gives up / leaves | `EnemyHunterAnim.LeaveStartSound()` | `soundLeaveStart` |
  | later candidates | spawn, despawn, shoot (`soundShoot`, `soundShootGlobal`, `soundHit`), humming loop, footsteps, reload | not in v1 |

  **Trap:** `AimStart()` overwrites `soundAimStart.Sounds[0]` from `aimStartClips[]` (and the global one from
  `aimStartGlobalClips[]`, same random index) on every call. Replacing `Sounds` alone does nothing for this event: replace
  the two `*Clips` arrays. What the "Global" layer is (lobby-wide sting?) is prefab data, not code: check in game.
- **Game version / updates:** v0.5.4 installed (`Player.log`). Fast-moving game; renames happen between 0.5.x versions.
- **Existing mods (Thunderstore, checked 2026-12-18):**
  - Single-purpose Huntsman swaps exist: `atomiclabs/frenchHuntsman` (~109K downloads, no dependency, last update
    2025-03), `Robo_Eye/MetalGearHunter` (notice sound; **deprecated**). Same trick for other enemies/events:
    `JacuJ/GnomedGnomeSounds`, `LanguidRat/ShootDaWhoop`, `atomiclabs/YippeDucks`, `LanguidRat/BadtotheBone`, ...
  - General engine: `loaforc/loaforcsSoundAPI` 2.0.13 (updated 2026-08, ~9.5M downloads) replaces sounds in Unity games, but
    its R.E.P.O. bindings package `loaforcsSoundAPI_REPO` is **deprecated** (last update 2025-03). Not checked whether
    SoundAPI packs still work on 0.5.4.
  - `eth9n/Mimic` (~4.2M): enemies replay *player voice* recordings. Different idea (live voice), same area.
  - Gap (our reading, not proven): a **folder-based voice pack** system (drop `.ogg` files + a small mapping, many
    enemies/events, per-pack config) with no per-mod coding. Today each sound swap is its own one-off mod.

## Intent (step 1)
- **Pitch:** the monsters talk in the squad's in-jokes: the Huntsman yells a friend's voice clips when it spots you, gets
  hurt, dies or leaves.
- **Target aesthetic (MDA):** *expression* and *fellowship* (squad humour, recognisable voices, funny debrief).
  Risk to *tension*: a funny clip as the Huntsman's "I see you" cue is still a warning, but it must stay recognisable as
  one (loudness, direction, duration), or squads stop reacting to it.
- **Problem in the baseline:** a squad that wants its own voices on monsters must find, install and configure a separate
  mod per sound, or learn SoundAPI.
- **Pillars (max 3):** (1) *Keep the tension*: the cue stays audible, directional and as loud as vanilla (config for
  volume). Shots and impacts stay vanilla in v1. (2) *Squad first*: packs are the squad's own clips, chosen per event.
  (3) *Vanilla-safe*: client-side only, removable at any time, a vanilla guest sees nothing odd.
- **Non-goals (v1):** other enemies, player/item/ambient sounds, live voice capture (Mimic's job), shipping any voice
  clips in the repo or on Thunderstore.
- **Success criteria (falsifiable):** (a) in a session with the pack on, every squad member who has the mod hears the
  Huntsman's swapped clip for each mapped event, from the right direction; (b) nobody misses the Huntsman's notice cue
  that they would have heard in vanilla (ask: "when did you first know it saw you?"); (c) pack off = vanilla, no log errors.

## Fit and risk (step 2)
- **Host-only or all clients:** **each client that wants to hear it** installs the mod; no host requirement, no network
  messages, no new prefabs. Vanilla players hear vanilla. Never affects saves; removing the mod restores vanilla.
- **Patch targets:** postfix `EnemyHunterAnim.Awake` (per spawned Huntsman, every level): replace `Sound.Sounds` of the
  slots above and the two `aimStart*Clips` arrays. No REPOLib, no SoundAPI: both add dependencies and the SoundAPI R.E.P.O.
  bindings are deprecated. Core (no Unity): pack parsing, event names, validation, clip picking (pure, tested). Plugin: load
  `.ogg` via `UnityWebRequestMultimedia.GetAudioClip` (`UnityEngine.UnityWebRequestAudioModule` ships with the game) and the
  Harmony glue.
- **Conflicts:** other Huntsman sound mods (frenchHuntsman, MetalGearHunter) patch the same slots; last writer wins.
  Document it. Run order is not under our control, so say "do not combine".
- **Content/rights:** the clips are recordings of real people and film audio. They stay **outside the repo** (git-ignored
  pack folder, the owner's `Music\REPO_voice`). A published mod would ship the engine and an empty/sample-free pack folder;
  whether anything is shared later is the owner's call under Thunderstore's content rules. Avoid non-ASCII file names in
  anything that gets zipped (`kalácsképu.ogg` -> `kalacskepu.ogg`).
- **Test tooling (the owner asked for a reliable test mod):**
  - **Recommended: `Omniscye/Empress_Spawn_Browser` 4.6.1** (updated 2026-12-12, its changelog says "Updated for R.E.P.O.
    v0.5.4"). Insert opens a browser: Spawn Forge searches enemies by name and deploys N of them; Ops Deck has god mode,
    enemy-vision toggle, strength/energy/speed. Needs BepInExPack >= 5.4.2305, **MenuLib 2.6.3, REPOConfig 1.3.0**. Its
    readme warns that Tax Tokens edit the saved balance and the Arena command can end the run and delete its save:
    **use a spare run / separate mod-manager profile.** Not yet tried by us; the search term for the Huntsman is
    "Huntsman" (display name) or "Hunter" (prefab).
  - Alternative: `giosuel/Imperium_Repo` 0.5.0 (admin/debug suite, updated 2026-08-04; compatibility with 0.5.4 not checked;
    heavier dependency list).
  - Fallback with no third-party mod: a throw-away local dev plugin (never released) that enables the game's own debug
    commands (`spawn`, `godmode`, `noaggro`, ...), see [ui-and-debug.md](../game/ui-and-debug.md).
  - How to trigger each event: *aim start*: spawn it, stand in its sight with god mode on; *hurt/death*: throw objects at
    it or use a weapon from the spawn list; *leave*: it enters `LeaveStart` after its
    burst (`shotsFiredMax` = 4 shots) and from a few other paths in `EnemyHunter.Update`; with god mode on, just let it
    shoot you 4 times. `aimStart` and `leaveStart` need the real AI states, so log `EnemyHunter.currentState` in the
    prototype instead of guessing.
- **Biggest unknowns -> prototype questions:**
  1. Does a runtime-loaded `.ogg` (Vorbis, stereo 44.1 kHz, confirmed for the four `brandon` clips) play through the
     game's `Sound` pipeline after we swap the array?
  2. Stereo clip on a 3D (spatial) source: still clearly directional, or do we need mono conversion?
  3. Does `Awake` postfix run for every Huntsman on every level (and when spawned by the spawn browser)?
  4. Loudness vs vanilla, and overlap: the clip is longer than the vanilla sting and `AimStart` can fire up to 4 times per
     burst. Does it stack unpleasantly? What does the "Global" layer do if we leave it vanilla, or silence it?
  5. Do clip file names with accents/spaces load (use `Uri`, not string concatenation)?

## Prototype (step 3)
- **Question:** unknowns 1-5 above. **Timebox:** one evening. **Greybox rules:** hard-coded paths and mapping in the
  plugin, one enemy, four events, no config, no Core yet.
- **Proposed mapping to confirm (owner knows what the clips say):**

  | Event | Clip(s) from `brandon\` |
  |---|---|
  | aimStart (notice) | `takarodj`, `pustulsz_innen` (random pick) |
  | hurt | `kalácsképu` |
  | death | `aaaa` |
  | leaveStart | `pustulsz_innen` |
- **Decision gate:** go / change / kill, recorded here after the in-game session.

## Production shape (after the gate, steps 4-5, for planning only)
- Pack = a folder with `.ogg` files and `pack.json` mapping `enemy -> event -> [files]`; one active pack in config, volume
  multiplier and `Enabled` in `ModConfig` (keys stable after release). Core: JSON parse, validation, event/enemy name
  tables, random pick without immediate repeat. Plugin: loader + one `<Target>Patch` per enemy component.
- Adding enemies later = a new event table (Core) + a patch; the other `.game-src` enemy classes follow the same
  `public Sound sound...` pattern (checked for the Huntsman only).

## Playtests (step 6), Balance (step 7), Release notes (step 9)
- Not started. Review D (in-game technical), E (playtest) and F (feel/audio) are **open and need a human with the game**.

## Prototype session checklist (status: built and compiled against v0.5.4 on 2026-12-18, NOT yet played)
Branch `feat/voiceswap-prototype`, plugin `mods/VoiceSwap`. Clips are copied to `BepInEx/config/VoiceSwap/brandon/`
(ASCII names). Install the test mod (Empress Spawn Browser + its dependencies) in a separate profile, start a spare run,
then look in `BepInEx/LogOutput.log` for `Loaded clip ...` (Q1, Q5), `Huntsman '...': aim 2, hurt 1, ...` (Q3) and
`Huntsman event ...` lines. Q2/Q4 are by ear: direction of the sound when you circle the Huntsman, loudness against its
other sounds, and the `Prototype.AimGlobal` setting (`Vanilla` / `Silent` / `Voice`) when it aims several times in a row.

## Prototype result and step 2 of the prototype (2026-12-18, second evening)
- **Played (log evidence, Modding profile, spare run):** the Huntsman prototype worked mechanically. Clips loaded (Vorbis, stereo,
  1.7-2.2 s, fine from `BepInEx/config/VoiceSwap/...`), `EnemyHunterAnim.Awake` ran for 7 Huntsmen, and `aimStart` and
  `leaveStart` fired with our clips in the slot. Vanilla slot volume of the Huntsman is 0.30. **Not yet observed:** hurt and
  death events; *by ear* answers (direction, loudness, overlap) are the owner's.
- **Change after the first prototype (owner asked for more mobs):** the hard-coded Hunter patch was replaced by a
  data-driven design. Each pack is a folder under `BepInEx/config/VoiceSwap/` with a `pack.txt` of lines
  `ComponentType.soundField = clipA, clipB`, plus `.ogg` files. One Harmony patch (`EnemyParent.Awake`) applies the rules by
  reflection to every spawned enemy, so a new mob is a new line, not a new patch. Plain text instead of JSON on purpose
  (no JSON library to rely on in the game's Mono). Core (tested): `PackParser`, `SlotClaims`. Several packs can be active; the
  first pack (alphabetical) to claim a slot wins, the rest are logged. Trade-off: field names are checked at runtime, so a
  game update that renames a field shows up as one log warning, not a build error.
- **Mob assignments the agent chose (owner can edit the `pack.txt` files):** brandon -> Huntsman, damu -> Chef
  (`EnemyTumblerAnim`), shrek -> Trudge (`EnemySlowWalkerAnim`), dredge `oh` -> Gnome (`EnemyGnome` hurt/death),
  bomba `banger` -> Banger (`EnemyBangAnim.soundFuseTell`, `soundDeathVO`). Only slots whose names were read in `.game-src`.
  The Huntsman aim slot is special-cased (`HunterAimFix`); other mobs may have similar re-fill traps, not checked.
