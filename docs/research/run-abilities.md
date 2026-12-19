# Research: run abilities for R.E.P.O. (pick-one-of-three system)

Status: **research / process step 0 (baseline) + ideation input for step 1 (brief)**. No production code. Nothing here
has been prototyped, compiled or play-tested.
Language: English (repo rule). Requested by the owner in a Hungarian voice session on 2026-12-18.

## 0. Why this exists

Owner's observation: the game is good, but runs are repetitive. Money is collected to buy upgrades so that one can
collect more money; the monsters are random but the *gameplay* of a run (levels 1, 2, 3 ... one "session") is the same
every time. Wanted: a progression/choice layer that makes each run different, keeps the challenge, and gives a reward
that feels good. Direction the owner liked: **choose 1 of 3 abilities** (Archero style, League of Legends *ARAM Mayhem*
augments style), with tiers, combos and ability "progress lines".

### How to read the evidence labels

| Label | Meaning |
|---|---|
| **[S]** | Found by web search in this session; see section 8. Mostly guides, wikis and developer blogs, not peer-reviewed research. |
| **[W]** | From the R.E.P.O. fan wiki (Fandom MediaWiki API), fetched this session. Fan-maintained, numbers approximate; wiki text references source of game v0.3.2 and the v0.5.0 "Sunstone" update, so it may be behind the current game. |
| **[K]** | From the author's background knowledge, **not verified** in this session. Check before building a design on it. |

Search quality was uneven. Gaps are listed in section 7.

---

## 1. What kinds of abilities do games use? (taxonomy)

There is no single canonical taxonomy [S: one search for a "stat vs behavior" taxonomy found none]. The axes below are
assembled from the sources and examples in section 8. Use them as a checklist of *design dimensions*, not as a standard.

### 1.1 By what the ability does

| Type | Meaning | Examples |
|---|---|---|
| **Scale** (stat change) | Same behaviour, bigger number | +20% strength, +10 stamina (R.E.P.O. today [W]); +x% damage |
| **Kind** (new verb or rule) | New thing the player can do, or a changed rule | Double jump, glide, wall-climb (R.E.P.O. [W]); Archero "Through the Wall" [S]; Deep Rock overclocks that change how a weapon works [S] |
| **Trigger / conditional** | Fires on an event, rewards a play pattern | Bloodthirst: heal per kill (Archero) [S]; crit -> heal, crit -> attack speed (Risk of Rain 2) [S] |
| **Transformation** | Two parts combine into a new thing | Vampire Survivors evolution: max-level weapon + paired passive replaces the weapon; "unions" merge two weapons [S] |
| **Trade-off** | Strong upside, deliberate downside | Risk of Rain 2 Lunar items [S]; Deep Rock "Unstable" overclocks [S]; Slay the Spire boss relics like Cursed Key (+1 energy, curses on chest) and Sozu (+1 energy, no potions) [S]; Hades 2 Chaos boons (curse first, bigger reward later) [S] |
| **World / rule modifier** | Changes the level, not the player | Deep Rock mission modifiers (up to two per mission) [S]; Lethal Company weather (e.g. Eclipse: monsters come out into the open) [S] |
| **Player-chosen difficulty** | Opt-in harder run for better reward | Hades 2 Fear / Oath of the Unseen (vows add Fear, Fear gates rewards) [S]; Slay the Spire Ascension (20 levels) [S] |

### 1.2 By how it is acquired

- **Offer of N random options at a milestone** (Archero: 3 at random [S]; ARAM Mayhem: augment selection at 4 points per game, options random but same *tier* for all players, limited rerolls [S]; Hades boon rooms [K]).
- **Shop / currency** (R.E.P.O. Service Station [W]; Lethal Company ship upgrades bought with scrap credits [S]; Content Warning ad revenue -> gear [S]).
- **Found on the map** (chests, shrines, pods) [K for most; Lunar Pods in RoR2 [S]].
- **Crafted / unlocked between runs** (Deep Rock overclocks crafted from cores [S]).

### 1.3 By lifetime

- **Run-scoped** (reset on death/wipe): Archero abilities [S], Hades boons [S]. This is what the owner wants: it is what makes runs *different*.
- **Persistent / meta**: Hades House of Hades currencies [S]; unlocks that add *variety*, not power (design note: "meta as variety, not power" [S]).
- **Temporary / charges**: cooldown actives, once-per-level effects [K].

### 1.4 By synergy mechanism (how picks combine)

- **Tags / sets**: ARAM Mayhem set bonuses; a weaker pick can be right if it completes a set [S].
- **Pairs**: Hades Duo boons require a specific pair of gods [S].
- **Catalyst evolution**: Vampire Survivors weapon + passive [S].
- **Stacking the same effect**: Risk of Rain 2 item stacks [S].
- **Implicit physics/system synergy**: no explicit rule, the systems interact (the R.E.P.O. style; see section 3).
- **Anti-synergy exists too**: Archero's Piercing Shot is wasted on a weapon that already pierces [S].

### 1.5 By scope in co-op *(partly [K], no search result covered this)*

Self-only; targeted at one teammate; aura around the user; team-wide; world/level-wide. In co-op, abilities that need
or reward a teammate create communication; purely selfish ones do not.

---

## 2. Design literature and what it says for us

All items are practitioner writing, not controlled studies [S]. Where it matters, the claim is attributed.

1. **Scale vs kind.** Escapist article on roguelite item power: differences in *scale* should excite the player by changing
   how they play, otherwise prefer differences in *kind*; pure numeric upgrades can force enemy health to rise in step
   (Conan Chop Chop is the cited example). Another write-up: games can add *variety* or raise *base stats*, but mixing the
   two inconsistently confuses players.
   **For us:** R.E.P.O.'s current shop upgrades are mostly scale (strength, range, stamina, sprint, health, see section 3). A new
   layer should be mostly *kind*, otherwise it reproduces the "collect money to collect money" problem.
2. **A random pool cannot be uniformly strong.** Game Developer's Archero analysis: abilities are offered 3 at random and
   reset on death; if every option were good, landing the one you wanted would not feel rewarding.
   **For us:** offer mixes of strong, situational and "meh" options; the *feel* of getting a great pick is the reward the owner asked for.
3. **Interesting decisions, no dominant strategy.** Sid Meier's "game is a series of interesting decisions" (GDC 2012 panel); Meier
   also cautions that something interesting once is not necessarily interesting ten times [S]. A design-skill write-up defines
   a meaningful decision as one that changes tactics, risk, resources, routes or future options, and warns about false choices
   with one dominant answer [S, low authority]. Heavy customisation tends to collapse into a few ideal choices [S].
   **For us:** every offer needs at least two options that are right in *different situations* (team size, level, current build).
4. **Hidden side effects hurt agency.** A progression-systems article: small tweaks that unexpectedly change other parts of the build reduce the
   sense of agency [S].
   **For us:** tooltips must state cross-ability interactions; avoid invisible global modifiers.
5. **Build diversity.** One devlog suggests run-specific or act-specific emphasis to push different builds [S]. Combined with
   ARAM's tier-per-phase and Archero's reset, this supports: *offer pools that vary by run/level, not one flat pool*.
6. **Player-controlled difficulty.** Hades Fear/Heat and StS Ascension let the player trade risk for reward [S]. This is the cleanest
   answer to "we must not become much stronger than the monsters": the game does not decide; the team does.
7. **Pacing over stat inflation (Left 4 Dead AI Director).** Game Developer argues the Director is not dynamic difficulty tuning; it
   shapes the *experience* (pacing, intensity) and can change difficulty and intensity independently [S]. Valve's goals: robust behaviour, replayability, dramatic pacing.
   **For us:** the counterweight to stronger players should be *different pressure* (new behaviours, noise sensitivity, spawn rhythm), not only more HP.
8. **Trade-offs make abilities memorable.** Deep Rock players describe downsides that complement upsides as more fun than straight upgrades [S]; but
   Risk of Rain 2 Lunar items show both failure modes: some have almost no downside (Transcendence), some are widely called not worth it (Focused Convergence) [S].
   **For us:** a trade-off must change *what you do*, not just subtract a number.
9. **Co-op cohesion needs pressure.** L4D commentary: close collaboration and shared resources, friendly-fire caution, pressure forces the team to stay together [S].
   **For us:** abilities should reward being near/helping teammates at least sometimes.

Further reading to verify or pull in later *(all [K], not checked)*: Björk & Holopainen, *Patterns in Game Design*; Jesse Schell,
*The Art of Game Design* (lenses); Ernest Adams, *Fundamentals of Game Design*; Steve Swink, *Game Feel* (for the juice step);
the Berlin Interpretation of roguelikes; GMTK roguelike persistence video; Soren Johnson's Game Developer column on Meier's lessons.

---

## 3. Gameplay elements of R.E.P.O. that abilities can hook into [W]

### 3.1 Loop and verbs

- Loop: truck drops team -> find valuables -> bring to **Extraction Points** until the level's quota is met (all points closed) ->
  **Service Station** (no monsters; random items and ~10 upgrades; infinite ammo for testing; shopkeeper; appeal for a discount: 1-in-3 chance, max 3 appeals, a refused item is destroyed) -> next level. Total wipe -> Disposal Arena, run over.
- Player verbs: walk/sprint (stamina), crouch (smaller; monster detection time ~1 s -> ~2 s; crawl under furniture ~5 s), roll, jump,
  **grab beam** (pick up, rotate, throw anything; scroll to move object; can also pass health to a teammate but not the last HP),
  **tumble / object mode** (physics body; Tumble Launch, Tumble Wings glide, Tumble Climb grapple on surfaces), flashlight (unlimited, not
  upgradable), map (shows valuables, items, heads, extraction points), text-to-speech chat, self-destruct.
- Death: head remains, can be carried to an extraction and revived with 1 HP; **Death Head Battery** gives dead players limited control (look, small jump, talk).

### 3.2 What currently exists as upgrades (12 unique, five colour categories) [W]

| Category | Upgrade | Scale or kind? |
|---|---|---|
| Grab | Strength (+20% grab strength), Range (+40%, capped effect around the 8th level unless Tumble Climb) | scale |
| Stamina | Stamina (+10), Sprint Speed (+20%, more drain), Crouch Rest (faster regen) | scale |
| Health | Health (+20) | scale |
| Movement | Tumble Launch (+3 force), **Tumble Wings** (glide, 1 s +0.25 s per level), **Extra Jump**, **Tumble Climb** | launch = scale; others = kind |
| Misc | Map Player Count, **Death Head Battery** | mostly utility |

Observation: of 12, about 8 are plain scale. The *kind* upgrades are all in movement/death, none touch monsters, valuables, noise or the team.
Also existing purchasables (so new abilities must not duplicate them blindly): melee, guns, grenades/mines, drones (Recharge, Indestructible, Roll, Feather,
Zero Gravity), C.A.R.T. and Pocket C.A.R.T., Valuable/Extraction Detector, Zero Gravity Orb, Phase Bridge, Defibro, Leaf Blower, staves (Roll, Zero Gravity, Void), vehicles.

### 3.3 Monsters [W]

~30 monsters, danger levels 1-3 control spawn count and the value of their drop. Each has weight class (very light ... very heavy) and mass.
Strength breakpoints decide whether grabbing can stun them. Behaviours worth hooking: roam/detect/leave; an "action timer" in a room makes **all** monsters leave
rooms with players; monsters despawn/respawn on timers; **noise shortens respawn timers** (loud valuables, breaking valuables, gunshots, explosions); the extraction alarm attracts monsters;
killed monsters respawn after triple time and drop **enemy valuables (orbs)** at most 3 times each per level. Kill methods: pits (instant), valuables thrown (5-120 damage), stun (grabbing, Prodzap/Boltzap/Stun Grenade/Tranq), knockback.

### 3.4 Valuables and quota [W]

Valuables range from Very Cheap ($250-500) to Expensive++ ($45k-50k) and have size and durability types; they lose value when handled roughly (drops, impacts, jumping on them, explosions).
Extraction Points are padded (no collision damage inside). Level quota scales by level; surplus returns as a tax-return money bag.

### 3.5 Where the repetition most likely comes from *(hypothesis, to be tested with players)*

1. The decision "what do I do this level?" never changes: find loot, avoid monster, extract.
2. Upgrades are mostly scale, so decisions in the shop are "more of X".
3. Difficulty scales by counts/levels, not by new situations.

---

## 4. Ability families (the "types")

Nine families, each anchored to something from section 3. A family is a *design lane*; a run's offers should mix lanes.

| # | Family | Anchored on | Fantasy |
|---|---|---|---|
| F1 | **Grab & Physics** | Grab beam, physics objects | "I bend the physics" |
| F2 | **Movement & Traversal** | Tumble, jump, glide, stamina, walls | "I go where others cannot" |
| F3 | **Stealth & Senses** | Crouch, noise, detection, map | "They never hear me" / "I hear everything" |
| F4 | **Monster Control & Combat** | Weight, stun, pits, orbs | "I handle monsters on my terms" |
| F5 | **Cargo & Valuables** | Durability, value, C.A.R.T., extraction | "I move loot better than anyone" |
| F6 | **Team & Co-op** | Health transfer, revive, death head | "We are stronger together" |
| F7 | **Economy & Extraction** | Quota, extraction alarm, shop, appeal | "I bend the money rules" |
| F8 | **Survival & Body** | Health, stamina, revive at 1 HP | "I survive what I should not" |
| F9 | **Run Rules & Contracts** | Level modifiers, optional curses | "We chose this danger" |

Synergy **tags** (for set bonuses and offer weighting): `Physics`, `Mobility`, `Stealth`, `Noise`, `Combat`, `Cargo`, `Team`, `Risk`, `Economy`, `Light`, `Heavy`.
An ability may carry two tags; completing a tag set (e.g. 3x `Stealth`) would grant a bonus, the ARAM-style set idea [S].

### Rarity / tier suggestion (borrowing ARAM Silver/Gold/Prismatic [S])

- **Common**: small kind change or clean scale. **Rare**: clear new verb, small downside. **Epic**: build-defining, real downside or conditions.
- Option sets in one offer share one tier at first (ARAM style) so choices are comparable; higher tiers unlock deeper into the run.

---

## 5. Guardrails: staying challenging while feeling powerful

1. **Kind over scale**: at least ~70% of offers should add or change a verb (starting heuristic, to be playtested).
2. **Non-uniform pool**: every offer has one clear-power option, one situational option, one risky/trade-off option (starting rule).
3. **Trade-off rule**: a downside must alter behaviour (louder, heavier, riskier), not just subtract a stat.
4. **Pressure scaled by *shape*, not only HP**: e.g. louder levels, new monster behaviour variants, earlier spawns; the game already scales monster counts by level [W].
5. **Opt-in difficulty with reward** (F9): the team may take curses for extra pay; never forced.
6. **Visible interactions**: tooltips list tags and the interactions with currently held abilities.
7. **Limited rerolls**, as in ARAM [S]. Rerolls are a resource, so saving them for a high-tier offer becomes a decision.
8. **Run-scoped**: abilities reset on wipe; keep them separate from the existing shop upgrades so the shop keeps its role.

---

## 6. Ability ideas by family

> **All ideas are unverified proposals.** Feasibility against the actual game code is **not checked** (game assemblies are not
> in the repo and the plugin cannot be compiled in this environment). "Scope" is a *hypothesis*: **O** = effect local to the owner
> (likely only the owner's client needs the mod, but still verify), **H** = needs host authority (monsters, valuables, level),
> **A** = every client must have the mod. "Risk" is the author's guess at implementation difficulty (L/M/H).
> Several ideas intentionally resemble existing items (e.g. Phase Bridge); duplication has to be checked before a brief.

### F1 Grab & Physics (`Physics`, `Cargo`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Magnet Grip | Common | Small valuables within ~2 m of the beam drift toward it | Also pulls loose junk/hazard objects | Physics, Cargo | O/H | M |
| Shock-Absorbing Beam | Common | Held valuable takes reduced impact damage | Throws are weaker | Cargo, Heavy | O/H | M |
| Charged Throw | Rare | Hold to charge; thrown objects deal bonus stun damage to monsters | The thrown valuable takes extra damage on impact (value loss) | Combat, Physics | H | M |
| Dual Beam | Epic | Hold two small objects at once | Each beam is weaker; stamina drain while holding both | Physics, Cargo | O | H |
| Beam Relay | Rare | Hand an object to a teammate within range (smooth transfer, no drop) | Both players are locked in place for the handoff | Team, Cargo | A | H |
| Heavy Lifter | Rare | Carry objects one weight class heavier | Slower walk while holding; louder footsteps | Heavy, Noise | O | M |

### F2 Movement & Traversal (`Mobility`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Wrecking Tumble | Common | Tumbling into small monsters stuns them briefly | You take damage on impact | Mobility, Combat | O/H | M |
| Slide Roll | Common | Crouch-roll keeps momentum and carries a held small object | Longer recovery after the roll | Mobility, Stealth | O | M |
| Featherfall | Common | No fall damage, slow descent | Lower max sprint speed | Mobility, Light | O | L |
| Phase Step | Epic | Short step through a thin wall or door (cooldown) | Loud at the destination; cannot carry heavy objects | Mobility, Noise | O/H | **H** (collision, netcode, abuse) |
| Springboard | Rare | A thrown object can launch you (bounce pad effect) | Object is damaged | Physics, Mobility | A | H |
| Second Wind | Rare | Perfect landing / tumble recovery refunds stamina | Needs timing, otherwise costs stamina | Mobility | O | M |

### F3 Stealth & Senses (`Stealth`, `Noise`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Whisper Joints | Common | Footsteps and carrying noise reduced | Slower sprint | Stealth, Light | O/H | M |
| Shadow Fold | Rare | Crouch detection time extended further; crouch regen bonus | Cannot sprint for 1 s after standing | Stealth | H | M |
| Decoy Chirp | Rare | Throwable that makes a sound at a spot to pull monsters there (cooldown) | Monsters that reach it become alerted to the area; may drag them toward the team | Noise, Combat | H | M |
| Sonar Ping | Rare | Brief map reveal of monsters nearby | The ping itself is a noise event | Noise, Stealth | H | M |
| Listener | Common | See sound sources (valuable noise, monster footsteps) on the map | Map UI clutter, reduces visibility of valuables | Stealth | O | M |
| Dead Silence | Epic | For 10 s you make no noise at all | You also cannot talk / chat during it; once per level | Stealth, Risk | O/H | M |

### F4 Monster Control & Combat (`Combat`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Pit Whisperer | Common | Stunned monsters count as lighter when pushed toward pits | Only near pit edges | Combat, Physics | H | M |
| Static Grip | Rare | Grabbing a stunned monster releases a pulse that stuns nearby small monsters | Your stamina drains fast | Combat | H | M |
| Bounty Hunter | Epic | Enemy valuables (orbs) worth +50% | Killing a monster calls monsters of the same level to the kill site (loud) | Combat, Risk, Economy | H | M |
| Lure Beacon | Rare | Deployable lure monsters walk toward (cooldown); used to bait them off ledges | Lured monsters may linger afterwards | Noise, Combat | H | M |
| Berserker Beam | Rare | While a monster is stunned, grab strength counts as +2 levels | Cannot use the beam on valuables during that time | Combat, Heavy | O/H | M |

### F5 Cargo & Valuables (`Cargo`, `Economy`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Appraiser | Common | Valuable tier and fragility shown on the map and through a quick scan | Takes a beat to scan; map gets busier | Cargo | O | M |
| Bubble Wrap | Rare | Valuables near you take less damage | Slower sprint while carrying | Cargo, Heavy | H | M |
| Insurance | Rare | First valuable broken each level refunds half the lost value | -10% value on all other extractions | Cargo, Economy | H | M |
| Cursed Crate | Epic | Mark one valuable per level: worth x2 | It becomes loud (acts as a noise source like the loud valuables) | Cargo, Noise, Risk | H | M |
| Stack Master | Common | Cart handling improved, items slide less | Cart is louder | Cargo | O/H | L |

### F6 Team & Co-op (`Team`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Field Medic | Rare | Health transfer is faster; revived allies return with more than 1 HP | You are slower for a few seconds after healing | Team | A | M |
| Rally Aura | Epic | Allies within 8 m regenerate stamina faster | You alone are worse off when far from the team | Team, Risk | A | M |
| Haunt | Rare | A dead player can trigger a noise at a chosen spot (cooldown), diverting monsters | Costs the head's battery charge | Team, Noise | A | H |
| Tag Team | Common | Two players carrying the same item also lower its weight further | Both are slowed | Team, Heavy | A | H |
| Buddy Beacon | Common | See teammates through walls only when they are below 50% HP | Cosmetic UI cost | Team | A | L |

### F7 Economy & Extraction (`Economy`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Haggler | Common | Higher chance that the shopkeeper approves an appeal | A refused appeal costs more | Economy, Risk | H | M |
| Quick Closer | Rare | Extraction countdown shortened | The alarm is louder | Economy, Noise | H | M |
| Overtime | Epic | Surplus money bag is larger | Quota rises on the next level | Economy, Risk | H | M |
| Fence | Rare | One extraction per level can be bypassed by delivering to a different point | Delivered value reduced by 20% | Economy | H | H |

### F8 Survival & Body (`Light`, `Heavy`, `Risk`)

| Name | Tier | Effect | Trade-off / counterplay | Tags | Scope | Risk |
|---|---|---|---|---|---|---|
| Adrenal Surge | Common | Below 25% HP: sprint speed up and no stamina drain for 5 s (once per level) | Brief shaking, harder aim | Mobility | O | L |
| Last Bolt | Rare | Survive one lethal hit per level at 1 HP | Health max is lower | Risk | O/H | M |
| Battery Heart | Common | Death head charges faster and jumps farther | Normal health is a bit lower | Team | O | L |
| Glass Cannon | Epic | Strength +2 levels | Max health halved | Combat, Risk | O | M |

### F9 Run Rules & Contracts (`Risk`, level modifiers)

Offered *before* a level as an optional contract. Total chosen risk could be shown as a score (Hades 2 Fear idea [S]) that gates rewards.

| Name | Reward | Rule | Tags | Scope | Risk |
|---|---|---|---|---|---|
| Blackout | +25% value | Level is dark; your flashlight stays on but nothing else lights up | Risk, Stealth | A | M |
| Echo Hall | +20% | Noise carries farther (monster hearing up) | Noise, Risk | H | M |
| Fragile Day | +30% | All valuables are more fragile | Cargo, Risk | H | M |
| Short Leash | +15% | Monster idle time shortened; they start moving earlier | Combat, Risk | H | L (game already has a 20% chance of early start [W]) |
| Hush Pact | +25% | Voice chat range reduced (if supported) | Team, Risk | A | M |
| Heavy Rain | +20% | Outdoor levels only: weather changes footsteps and visibility | Noise, Risk | A | H |

### Example build archetypes (to check whether combos feel different)

- **Ghost Courier** (`Stealth` + `Mobility`): Whisper Joints, Slide Roll, Shadow Fold, Phase Step. Fast and quiet, weak in a fight.
- **Wrecking Crew** (`Combat` + `Physics`): Charged Throw, Pit Whisperer, Static Grip, Bounty Hunter. Hunts monsters for orbs; loud.
- **Appraiser's Gambit** (`Cargo` + `Risk`): Appraiser, Cursed Crate, Insurance, Overtime. Big payouts, big noise.
- **Medic Convoy** (`Team`): Field Medic, Rally Aura, Tag Team, Haunt. Needs the team to stay together.

---

## 7. Open questions, gaps and next steps

### Decisions the owner must make (they shape the brief)

1. **Pick scope:** one offer *per player* (each builds individually) or one *team* offer voted by all? Per-player is simpler to balance; team pick forces conversation.
2. **When do offers appear?** After every level at the Service Station (replaces or sits next to shop upgrades?), at the end of a level in the truck, or at set levels only?
3. **Host-only vs every client** (AGENTS.md section 6): most F1-F2 ideas look owner-local, F3-F5 and F9 need host authority; F6 needs everyone. Decide on the target (all players must install?).
4. **Reroll rules**, **tier progression** and the **tag set bonus**.
5. **How much opt-in difficulty (F9)** vs how much automatic pressure.

### Evidence gaps (not covered by search this session)

- Lethal Company and Content Warning only got shallow coverage; Phasmophobia none; Vampire Survivors and Slay the Spire from guides only.
- No source for ARAM Mayhem's *current* exact tier rules (guides disagree, the mode's availability window was given as ending January 2026) [S].
- No formal ability taxonomy found; the one in section 1 is assembled.
- The R.E.P.O. wiki may lag the current game version; **the current game version was not determined**.
- Nothing about whether R.E.P.O. already has a run-level modifier/mutator system in recent updates.

### Verification needed before any build (game-side)

For each shortlisted ability: does the hook exist in `Assembly-CSharp.dll`; is the relevant state host-authoritative; will it survive the next game update (AGENTS.md section 7).
Plugin projects cannot be compiled here, so every integration step needs a human with the game: **Reviews D (in-game technical), E (playtest), F (feel/audio) are open**.

### Proposed next steps (process, `docs/mod-development-process.md`)

1. Owner picks 2-3 families and answers the five questions above.
2. `/feature-brief <Mod> <idea>` for the *offer system* (UI, rarity, rerolls, persistence) separately from the *abilities*.
3. Greybox prototype of the 3-offer UI with 3-5 abilities; go / change / kill gate.
4. Core logic (offer generation, weighting by tag, tier gating) with xUnit tests, no game types.

---

## 8. Sources

Web search results (this session). Quality notes in the text above.

- ARAM Mayhem: [Riot support page](https://support.riotgames.com/en-us/league-of-legends/events/league-of-legends-aram-mayhem-game-mode), [Mobalytics tier list](https://mobalytics.gg/lol/guides/aram-mayhem-tier-list), [games.gg set combos](https://games.gg/league-of-legends/guides/aram-mayhem-augment-tier-list-set-combos/), [esports.net augments](https://www.esports.net/wiki/guides/lol-mayhem-augments-tier-list/)
- Archero: [Game Developer, "Finding the fun: Archero part 1 - gameplay"](https://gamedeveloper.com/design/finding-the-fun-archero-part-1---gameplay), [part 2 - progression](https://gamedeveloper.com/design/finding-the-fun-archero-part-2---progression), [Gamezebo skill combos](https://www.gamezebo.com/walkthroughs/archero-best-skill-combos-guide-what-skills-work-best-together/), [Android Authority guide](https://www.androidauthority.com/archero-guide-heroes-abilities-1086651)
- Roguelike design: [Escapist, power scale in roguelites](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/), [Game Developer, how to power up players with upgrades](https://gamedeveloper.com/design/how-to-power-up-players-with-upgrades), [meta as variety not power](https://saschb2b.github.io/game-mechanics/concepts/meta-as-variety-not-power), [Game Developer, roguelike item and monster design revisited](https://gamedeveloper.com/design/roguelike-item-and-monster-design-revisited), [Game Developer, when choice is bad](https://www.gamedeveloper.com/design/when-choice-is-bad-finding-the-sweet-spot-for-player-agency), [Game Developer, player controlled progression](https://www.gamedeveloper.com/design/player-controlled-progression), [Making better progression systems](https://vivienmoll.substack.com/p/making-better-progression-systems), [Echoes of Myth devlog](https://echoesofmyth-devblog.blogspot.com/2025/02/balancing-randomness-and-player-agency.html)
- Interesting decisions: [Game Developer, Sid Meier's key design lessons](https://www.gamedeveloper.com/game-platforms/analysis-sid-meier-s-key-design-lessons), [GDC 2012 interesting decisions](https://gamedeveloper.com/design/gdc-2012-sid-meier-on-how-to-see-games-as-sets-of-interesting-decisions)
- Hades: [boons and gods](https://saschb2b.github.io/game-mechanics/games/hades/boons-and-gods), [Hades 2 Chaos boons](https://rogueranker.com/chaos-hades-2/), [Hades 2 Oath of the Unseen](https://mobalytics.gg/hades-2/guides/oath-of-the-unseen), [Hades 2 Fear mechanics](https://deltiasgaming.com/hades-2-fear-mechanics-explained)
- Risk of Rain 2: [item synergies](https://www.naguide.com/risk-of-rain-2-item-synergies/), [Lunar items](https://www.pockettactics.com/risk-of-rain-2/lunar-items), [Lunar items (games.gg)](https://games.gg/risk-of-rain-2/guides/risk-of-rain-2-all-lunar-items-the-full-list-of-25-and-which-id-take/)
- Deep Rock Galactic: [overclock guide](https://www.gamepressure.com/deep-rock-galactic/overclocks-how-to-use-and-unlock/zfd4cd), [best overclocks](https://www.thegamer.com/deep-rock-galactic-best-weapon-overclocks/), [Wikiwand](https://www.wikiwand.com/en/Deep_Rock_Galactic), [Backloggd review](https://backloggd.com/u/Silverhand/review/568261)
- Slay the Spire: [Relics list](https://slaythespire.wiki.gg/wiki/Relics_List), [Boss chest](https://slaythespire.wiki.gg/wiki/Boss_Chest)
- Vampire Survivors: [wiki, Evolution](https://vampire-survivors.fandom.com/wiki/Evolution), [GameSpot, how to evolve weapons](https://www.gamespot.com/articles/vampire-survivors-how-to-evolve-weapons/1100-6508815/)
- Lethal Company: [ship upgrades](https://sportskeeda.com/esports/all-lethal-company-ship-upgrades), [weather conditions](https://sportskeeda.com/esports/all-lethal-company-weather-conditions-explored)
- Content Warning: [Steam store page](https://store.steampowered.com/app/2881650), [GameSpot items](https://gamespot.com/gallery/all-items-in-content-warning-flashlights-mics-and-emotes/2900-5328/)
- Co-op / pacing: [Game Developer, the discomfort zone (AI Director)](https://www.gamedeveloper.com/design/the-discomfort-zone-the-hidden-potential-of-valve-s-ai-director), [Valve, AI systems of L4D](https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- R.E.P.O. fan wiki pages used (Fandom MediaWiki API, see AGENTS.md section 2): [Upgrades](https://repo-2025horror.fandom.com/wiki/Upgrades), [Purchased Items](https://repo-2025horror.fandom.com/wiki/Purchased_Items), [Monsters](https://repo-2025horror.fandom.com/wiki/Monsters), [Valuables](https://repo-2025horror.fandom.com/wiki/Valuables), [Semibot](https://repo-2025horror.fandom.com/wiki/Semibot_(Player)), [Service Station](https://repo-2025horror.fandom.com/wiki/Shop), [Extraction Point](https://repo-2025horror.fandom.com/wiki/Extraction_Point), [Locations](https://repo-2025horror.fandom.com/wiki/Locations)
