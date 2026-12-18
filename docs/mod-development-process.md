# How to develop a feature or a whole mod

Modding R.E.P.O. is game development in a borrowed engine: the *code* is the cheap part, the expensive mistakes are
building the wrong thing, building it on a game state that changed, or polishing something that was never fun.
This document is the process we follow for a **new mechanic, a new feature, or a whole new mod**.
It is written for humans and for AI agents (see [AGENTS.md](../AGENTS.md)).

> **Evidence note.** The general game-development parts come from established sources (MDA paper, Schell, GDC-style
> postmortems; links at the bottom). The R.E.P.O.-specific mapping (which review happens where, how to treat game
> updates) is our own synthesis from those sources plus the modding practice of the community. Where a statement is our
> judgement rather than a cited fact, it is marked *(our rule)*. Revise the process when experience says so.

## 1. The short version

```
0 Baseline      What does the game do NOW (version X)?            -> baseline note
1 Intent        What experience do we want to change, and why?    -> one-page feature brief   [REVIEW A: design]
2 Fit           Does it fit the game, the netcode, other mods?    -> fit & risk notes         [REVIEW B: feasibility]
3 Prototype     Cheapest thing that can answer "is it fun?"       -> greybox, timeboxed       [GATE: go / change / kill]
4 Core          Rules and numbers as tested code (*.Core)         -> unit tests               [REVIEW C: code]
5 Integration   Harmony patches, config, networking               -> plugin glue              [REVIEW D: in-game technical]
6 Playtest      Real sessions with real co-op groups               -> findings, not opinions   [REVIEW E: playtest]
7 Balance       Tune numbers from playtest data                    -> config defaults
8 Juice         Visual effects, sounds, UI polish                  -> feel                     [REVIEW F: feel/audio]
9 Release       Hardening, docs, compatibility, packaging          -> Thunderstore release     [REVIEW G: release]
10 Watch        Game updates, bug reports, telemetry from users    -> patch / deprecate / retire
```

Your instinct is right: **a new mechanic does not start with code**, and sound/VFX come late. Two refinements from the
sources: (a) code *does* start early, but as a throw-away prototype whose only job is to answer a design question; (b) feedback
(sound, effects) is not decoration, it is part of how the mechanic is understood, so it gets planned in step 1 and
*implemented* in step 8 after the mechanic works (section 4).

## 2. Principles behind the order

1. **Design from the experience backwards.** The MDA framework (Hunicke, LeBlanc, Zubek) says designers control only
   *mechanics*, which produce runtime *dynamics*, which produce the player's *aesthetics* (emotions: tension, fellowship,
   discovery, ...). Players meet it in the opposite order. So we state the intended aesthetic first and check at every
   gate whether the mechanic really produces it.
2. **Prototype early, cheaply, and answer one question.** Sources agree: get a basic playable test as soon as possible,
   keep it rough, and avoid falling in love with an idea before it is shown to be fun and feasible.
   Timebox it (e.g. 2 weeks) and *stop and evaluate when the box ends* instead of extending *(timebox advice from
   practitioner write-ups; the number is our rule)*.
3. **Pillars are a filter.** A short list of pillars (see 3.2) lets us kill good ideas that do not serve the core. "It is
   cool" is not an argument; "it serves pillar 2" is.
4. **One page or it is too big.** If the feature's essentials do not fit on one page, scope is too large. The brief is a
   living tool: update it when something changes; re-check before building any new idea that appears mid-way.
5. **Playtest with questions, not vibes.** Decide what you want to learn before each session; ask about the *experience*,
   not "what would you change"; do not defend the design; remember that developers are too close to the game to judge it.
6. **Do not add juice to broken fundamentals.** Polish multiplies a working mechanic; it cannot rescue a broken one.
7. **Change one thing at a time** in tests, so a problem can be traced to one feature.
8. **Keep numbers out of code paths.** Balance is iteration on numbers; in this repo numbers live in config and Core, so
   they can be changed and unit-tested without touching Harmony patches.

## 3. The steps in detail

### Step 0 - Baseline (before you propose anything)

Establish the current state so that any change can be measured against it.

- **Game version.** Record the exact R.E.P.O. version you target and read the wiki's
  [Updates](https://repo-2025horror.fandom.com/wiki/Updates) page for what changed recently. The game is still being
  updated, so mechanics we rely on may be redesigned. A feature built on something about to change is a risk.
- **Gameplay loop snapshot.** Play (or review recordings of) the relevant part: what is the player doing, feeling and
  deciding at this point in the loop? Pace: where is tension high, where is the lull? Use the wiki pages for
  [Monsters](https://repo-2025horror.fandom.com/wiki/Monsters), [Valuables](https://repo-2025horror.fandom.com/wiki/Valuables),
  [Upgrades](https://repo-2025horror.fandom.com/wiki/Upgrades), [Locations](https://repo-2025horror.fandom.com/wiki/Locations)
  for the numbers and rules, but verify anything important in the game assemblies.
- **Economy snapshot** (if money/value is touched): income per level, upgrade prices and scaling, what the money sinks are.
- **What the existing mod ecosystem already does.** Search [Thunderstore (R.E.P.O.)](https://thunderstore.io/c/repo/) and
  REPOLib's docs; do not build what exists unless we have a clear reason.
- **Output:** a short *baseline note* (a few bullets in the feature brief). Agents: this is research, no code yet.

### Step 1 - Intent: the one-page feature brief  **[Review A: design]**

Fill in the template in section 6. The key content:

- **Player fantasy / target aesthetic** in MDA terms. Co-op horror games lean on tension, fellowship and
  discovery; proximity voice chat both amplifies dread and creates comedy, and silence (teammates dying or splitting up)
  is itself a tension tool. Say which of these the feature strengthens and which it risks weakening.
- **The problem it solves** in the current baseline (from step 0).
- **Pillars** it must serve (3.2) and what it explicitly will *not* do (non-goals).
- **Success criteria** that a playtest can falsify ("squads discuss the choice out loud before extracting").
- **Rough cost** and the timebox for the prototype.

*Review A* is a human conversation (the mod owner, ideally one more player): does this change the experience we want?
Is it in line with the pillars? Kill or reshape ideas here, it is the cheapest place.

### Step 2 - Fit and risk  **[Review B: feasibility]**

Before prototyping, answer the questions that decide *if* it can be built, not *how*:

| Question | Why it matters in R.E.P.O. |
|---|---|
| Does it need state to be correct on **every** client or only the host? | The game runs on Photon PUN; desyncs are the most expensive bug class. Decide host-only vs everyone-needs-it now. |
| Does it use existing game extension points, or must we patch internals? | Internals get renamed in updates; typed patches (`nameof`) turn that into a build error, but still a rewrite. |
| Does it need new content (items, enemies, valuables)? | Then use REPOLib (registers items, valuables, enemies, network prefabs); it ties each release to a game version, so check its current compatibility. |
| Can it conflict with popular mods? | Two mods patching the same method is the classic Harmony conflict. Patch defensively and narrowly; list known conflicts in the README. |
| What happens to a save/run if the mod is removed? | Players uninstall mods. Avoid irreversible state changes outside the mod's own config/data. |
| Is the effort proportionate to the value? | Compare against the brief's success criteria. |

Output: a risk list in the brief, with the one or two biggest unknowns turned into prototype questions.

### Step 3 - Prototype and the go / change / kill gate

- **Greybox first** *(our rule)*: placeholder visuals, placeholder sounds, hard-coded values, ugly UI. The only goal is to answer
  the question from step 1/2. Paper or spreadsheet prototypes are valid for economy/rules questions (change them mid-session,
  test them with friends in minutes).
- Prototype code may be throw-away. **Do not** merge prototype shortcuts into `main`; the production version is rebuilt in
  steps 4-5 on tested Core logic.
- Timebox. At the end, decide: **go** (works, proceed), **change** (promising but pivot, update the brief), or **kill**
  (record why in the brief; this is a success of the process, not a failure).

### Step 4 - Core logic with tests  **[Review C: code]**

Following [architecture.md](architecture.md): decisions, formulas, thresholds and parsing go into `<Mod>.Core` as pure C#,
covered by xUnit tests that read as sentences. Typical Core content for game features: scaling curves, spawn weights and
probabilities, cooldown/timer state machines, value/price calculations. Test the edges (0, negative, max, overflow) and the
invariants from the brief ("never lowers value below X").

*Review C*: ordinary code review. Checklist: logic in Core not in patches; no game types across the boundary; config keys
stable; tests meaningful; no new package without reason.

### Step 5 - Integration  **[Review D: in-game technical]**

Write the thin Harmony glue: read game state, ask Core, apply the answer. Add `Enabled` and tunables to `ModConfig`.
Then a *technical* review in the game, ideally by someone other than the author, with `BepInEx/LogOutput.log` open:

- Patches apply without errors; no exception reaches the game loop; no log spam.
- **Multiplayer test matrix:** host alone; host + 1 client; mod on host only vs all (as designed); client joining mid-run;
  host migration/leaving; level change; death/revive; the Service Station and Disposal Arena (they are different "locations"
  with different rules).
- Performance: no per-frame allocations or `FindObjectOfType` in hot paths; check frame time with the feature active.
- Interaction with the most popular mods (a small, explicit list).
- Disable the feature via config at runtime start: the game must behave as vanilla.

### Step 6 - Playtest  **[Review E: playtest]**

Playtest the *experience*, in the real setting: a squad of 2-6 using voice chat, not a developer alone.

- Write 3-5 **questions to answer** before the session (taken from the brief's success criteria). Examples: "Do players notice
  the new mechanic without being told?", "Do they talk about it?", "Does it change *where* they go or *what* they carry?"
- Observe silently first (watch play, recordings, think-aloud), then interview about experience. Do not explain or defend.
- Tell testers what you changed; do not ask them to be designers.
- Record: what happened, quotes, and a verdict per success criterion. Findings go in the brief, then back to Step 3 (change) or
  forward to Step 7.
- Repeat with fresh players at least once: after you have played a feature ten times you can no longer see it.

### Step 7 - Balance

Treat balance as data work: sources and sinks of the resource (money, health, stamina, time), a spreadsheet or a script that
simulates outcomes across the run, and defaults chosen from playtest data. Heuristics from practitioners: make *big* changes
first (double or halve a value) to find the sensitive range, then fine-tune; check whether anything is overpriced (never
used) or underpriced (dominant, kills variety); verify across weak, average and strong squads. Defaults go in `ModConfig`;
ranges are clamped in Core; document every setting in the mod README.

### Step 8 - Juice: visual effects, sound, UI  **[Review F: feel and audio]**

Now, and only now, add the feedback layer. It matters a lot (weak sound makes objects feel weak) but it is wasted if the
mechanic gets cut or changed.

- Prioritize: the ~10 most frequent/important actions first; keep heavy effects for important moments, subtle feedback for the
  routine.
- Sound, visual and haptic-like effects must land on the same frame.
- In a horror game audio also carries *information and dread*: do not mask enemy cues, do not drown proximity voice chat; keep
  loudness consistent with the game's mix; provide config volume/disable options.
- *Review F*: a short session focusing only on feel: "does it feel good / readable / scary?" with headphones, plus checks for
  accessibility (colour-only signals, flashing, very loud peaks).
- Exception: feedback that is the mechanic's *communication* (a warning that a player must react to) is part of step 5/6 in a
  simple form; the *polish* waits.

### Step 9 - Release  **[Review G: release]**

Use [architecture.md](architecture.md#releasing) for mechanics. Checklist:

- README describes behaviour for players, host-only vs everyone, known conflicts, config table. CHANGELOG updated.
- Version consistent (`tools/check-versions.sh`), game version tested against stated in README.
- Clean install test with only declared dependencies (BepInExPack, REPOLib if used).
- Fresh-profile multiplayer smoke test; uninstall test.
- Tag, publish (human decision: agents never publish on their own).

### Step 10 - Watch the game, not just our code

- On each R.E.P.O. update: read the update notes, reproduce the baseline, run the log check, re-run the multiplayer matrix
  for affected features. The community convention is test single-player, then multiplayer, then with popular mods.
- Dependencies (REPOLib etc.) version with the game: update ours when they require it; state tested versions in the README.
- Breaking a public contract (config keys, GUID, network messages) is a *major* change: version it and write migration notes.
- Retire cleanly: if the game absorbs the feature or it becomes unmaintainable, deprecate in README and say what replaces it.

## 4. Where reviews happen (matrix)

| Review | When | Who | Looks at | Fails if |
|---|---|---|---|---|
| A Design | End of step 1 | Owner (+1 player) | Brief, pillars, target experience | Does not serve pillars; no falsifiable success criterion |
| B Feasibility | End of step 2 | Owner / tech-minded | Netcode, patch targets, conflicts, REPOLib | Unknown that could kill the idea is not turned into a prototype question |
| Gate | End of step 3 | Owner | Prototype results vs brief | Not fun / not feasible and nobody says kill |
| C Code | PR to `main` | Another dev / AI reviewer + CI | Core logic, tests, conventions | Logic in patches; untested rules; unstable config keys |
| D In-game technical | After step 5 | Someone who did not write it | Log, multiplayer matrix, performance, vanilla-off test | Exceptions, desync, perf regression |
| E Playtest | Step 6 (repeat) | Real squads | Success criteria | Criteria unmet; players confused or bored |
| F Feel / audio | Step 8 | Owner + a tester with headphones | Readability, loudness, accessibility | Masks cues; spammy; inconsistent |
| G Release | Step 9 | Owner | Docs, versions, clean install, uninstall | Docs missing; wrong versions; fresh-profile failure |

Small changes (a bug fix, a config tweak) do not need the whole path: use C (+ D if it touches patches).
*(our rule)*: the more a change affects **core loop, economy, multiplayer authority or other players' experience**, the more
of the path applies.

## 5. Rules for AI agents working here

- For anything that adds or changes a **mechanic**, do steps 0-2 and produce the brief *before* writing production code, and
  show it to the user. Start code only after the user confirms scope, or when asked explicitly for a prototype.
- Say which step you are on. Say which reviews are still open (D and E need a human with the game; you cannot do them).
- Never claim a feature is "done" when only Core tests pass: say "Core tested, not compiled/play-tested against the game".
- Put numbers in config/Core with tests, not in patches.
- Keep the brief current: when scope or design changes, update it instead of relying on chat memory.

## 6. Templates

### Feature brief (`docs/features/<mod>-<feature>.md`, one page)

```markdown
# <Feature name>  (mod: <Mod>, game version: <x.y.z>, status: idea | prototype | production | released | killed)

## Baseline (step 0)
- Current behaviour/numbers in the game (with wiki/assembly source):
- Recent updates that touch this area:
- Existing mods doing something similar:

## Intent (step 1)
- Player fantasy / one-sentence pitch:
- Target aesthetic (MDA): <tension | fellowship | discovery | challenge | expression | ...>, and what it might hurt:
- Problem in the baseline it addresses:
- Pillars served (max 3) / Non-goals:
- Success criteria (falsifiable in a playtest):

## Fit and risk (step 2)
- Host-only or all clients:
- Patch targets / REPOLib needed:
- Known conflicts / save-removal behaviour:
- Biggest unknowns -> prototype questions:

## Prototype (step 3)
- Timebox / question to answer / result / decision: go | change | kill (why)

## Playtests (step 6)
- Date, squad size, questions, findings, verdict per criterion

## Balance (step 7) & Release notes (step 9)
```

### Pillars for this repo *(our rule; edit to taste)*

1. **Keep the tension.** R.E.P.O. is a horror game; features should not remove the threat, only change what the threat means.
2. **Squad first.** Good mods create things co-op groups talk about and decide together.
3. **Play nicely with vanilla and other mods.** Optional, reversible, host/client behaviour explicit.

## Sources

- Hunicke, LeBlanc, Zubek, [MDA: A Formal Approach to Game Design and Game Research](https://users.cs.northwestern.edu/%7Ehunicke/MDA.pdf) (AAAI 2004 workshop); overview on [Wikipedia](https://en.wikipedia.org/wiki/MDA_framework); critique/extension in [Revisiting the MDA framework](https://www.gamedeveloper.com/design/revisiting-the-mda-framework)
- Co-op horror analysis using MDA, Lethal Company vs R.E.P.O.: [BINUS journal](https://journal.binus.ac.id/index.php/jggag/article/view/14384)
- Silence and comedy in co-op horror: [How we developed the co-op horror game Cursed Companions](https://gamedeveloper.com/design/how-we-developed-the-co-op-horror-game-cursed-companions); [PC Gamer on Lethal Company](https://pcgamer.com/lethal-companys-co-op-horror-comedy-is-like-phasmophobia-but-immediately-more-chaotic-and-deadly)
- Pre-production, prototype, vertical slice: [What you should take out of pre-production](https://www.gamedeveloper.com/game-platforms/what-you-should-take-out-of-pre-production); [Modern game design process (Perforce)](https://www.perforce.com/blog/hns/modern-game-design-process); [Unity: Production and post-release](https://learn.unity.com/course/game-development-in-a-nutshell/tutorial/production-and-post-release)
- Playtesting: [Jesse Schell, Playtesting 101](https://stewart.sdsu.edu/cs583_spr2013/LearningXNA4_lects/JesseSchell_playtesting101.pdf); [MIT Game Lab, Paper prototyping](https://ocw.mit.edu/courses/cms-611j-creating-video-games-fall-2014/348ee58d265e61e4760d196bd97b1ad1_MITCMS_611JF14_Paper_Prot.pdf); [Game playtesting notes](https://csteach488.github.io/assets/docs/extras/game-design-dev/game-playtesting.pdf)
- One-page design and pillars: [Unity: one-page design document](https://unity.com/blog/one-page-game-design-document); [Raspberry Pi: pillars and triangles](https://www.raspberrypi.com/news/how-pillars-and-triangles-can-focus-your-game-design/); [Core focus power](https://www.gamedeveloper.com/design/core-focus-power-a-game-design-methodology); [Reducing scope mid-development](https://www.gamedeveloper.com/programming/-lessons-learned-from-reducing-scope-mid-development-); [Prototype timeboxing](https://www.wayline.io/blog/scope-creep-prototype-faster-limits)
- Balance: Schreiber & Romero, [Game Balance](https://www.routledge.com/Game-Balance/Schreiber-Romero/p/book/9781315156422); [Economy balancing with spreadsheets](https://www.gamedeveloper.com/design/my-approach-to-economy-balancing-using-spreadsheets); [Cornell CS3152 lecture on balance](https://cs.cornell.edu/courses/cs3152/2013sp/lectures/07-Balance.pdf)
- Game feel / juice: [Game feel](https://en.wikipedia.org/wiki/Game_feel); [Squeezing more juice out of your game design](https://www.gameanalytics.com/blog/squeezing-more-juice-out-of-your-game-design); [Game juice with sound effects](https://creatorsoundspro.com/creating-game-juice-using-sound-effects-to-improve-player-feedback)
- Mod compatibility and updates (community guidance; anecdotal, verify per game): [Caves of Qud: Modding compatibility](https://wiki.cavesofqud.com/wiki/Modding:Compatibility); [RimWorld: Modding tutorials/compatibility](https://www.rimworldwiki.com/wiki/Modding_Tutorials/Compatibility); [Tracking mod compatibility across game versions](https://bugnet.io/blog/how-to-track-mod-compatibility-across-game-versions)
- R.E.P.O. modding: [REPOLib on Thunderstore](https://thunderstore.io/c/repo/p/Zehs/REPOLib/) and [REPOLib on NuGet](https://www.nuget.org/packages/Zehs.REPOLib); R.E.P.O. Modding Wiki (linked from the REPOLib page)
