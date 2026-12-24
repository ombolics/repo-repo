# Pop-up structures  (mod: BetterUtilities, game version: 0.5.4, status: released in 0.2.0)

*Process step: 8. The owner approved it on 2026-12-23, asked for the decoy's look and mood, tried both structures and had them released.
**Not played with several players yet**, so reviews D and E stay open.
Origin: owner's idea, 2026-12-23 (a tower that collapses after 20 s, then "a bridge or something", not overpowered). Ticket: not
opened yet. Code facts were read in the local decompile of v0.5.4 (Steam build 26893562).
Thunderstore facts are from package names, descriptions and some readmes, 2026-12-23.*

## Baseline (step 0)
**Where players get stuck today** (community wiki):

| Problem | Where | Vanilla answer |
|---|---|---|
| Loot too high | [Manor](https://repo-2025horror.fandom.com/wiki/Headman_Manor), [Swiftbroom](https://repo-2025horror.fandom.com/wiki/Swiftbroom_Academy), [Museum](https://repo-2025horror.fandom.com/wiki/Museum_of_Human_Art), [Sunstone](https://repo-2025horror.fandom.com/wiki/Sunstone_Valley_Resort) | jump upgrades, a second player, stacking props |
| Gaps and pits | rooms with pits; Sunstone's plank floors break under weight | [Extra Jump, Tumble Wings, Tumble Climb](https://repo-2025horror.fandom.com/wiki/Upgrades), all bought |
| A monster is after you | everywhere | hide, run, weapons |

- **Need:** strongest early in a run, before the upgrades. McJannek needs it least: its loot is within a normal jump.
- **Monsters and height:** being up high is **not** safe from everything. Birthday Boy, Apex Predator, Elsa, Headgrab, Reaper, Spewer and
  Pony have code for reaching a player above them. Huntsman and Clown shoot, Mentalist hits an area, Oogly comes from the ceiling.
- **Existing mods:** blocks without a limit ([Minecraft_Creative_Mode](https://thunderstore.io/c/repo/p/SadTocino/Minecraft_Creative_Mode/),
  [Minecraft_Blocks](https://thunderstore.io/c/repo/p/Omniscye/Minecraft_Blocks/), deprecated), a shop
  [Trampoline](https://thunderstore.io/c/repo/p/Omniscye/Trampoline/) (deprecated), a [cart with a ramp](https://thunderstore.io/c/repo/p/Skript/RampCart/),
  a one-per-run glove that prints a bridge ([Repossessor](https://thunderstore.io/c/repo/p/CrazyGOATs_team/Repossessor/)).
  Not found (not proven absent): a small set of temporary structures that collapse.

## Intent (step 1)
- **Pitch:** throw down a box, a wobbly thing unfolds, and you have 20 seconds to use it before it falls apart under you.
- **Target aesthetic (MDA):** *fellowship* (hurry, hold on, it is cracking!) and *challenge*. Risk: a safe spot on demand removes the *tension*.
- **Pillars:** (1) *Keep the tension*: it buys time, it never solves the problem. (2) *Squad first*: one
  person builds, everybody uses it.
  (3) *Plays nicely*: nothing saved, can be switched off.

**The set** (sizes and times are guesses for the prototype):

| Structure | Use | Its price |
|---|---|---|
| **Bridge** (4 m plank, also a ramp) - v1 | cross a gap, get over a step | 20 s; what is on it falls |
| **Tower** (2.5 m stand for 2) - v1 | reach a high shelf, get away from walkers | 20 s; only some monsters are stopped; you land where they wait |
| **Barricade** (closes one doorway) - later | hold a door for a moment | about 8 s, less when hit; closes your way too |
| **Loot mat** (soft landing) - later | drop loot from a height | one landing, then it is flat |

**Not overpowered, by rule:**
- **An ability like the Decoy** (owner, 2026-12-23): every player has it, no inventory slot, free, ready at the start of a level, with a
  **cooldown**. Bridge and tower share one cooldown: 180 s (guess; the Decoy has 120 s). It starts when you build.
- One standing structure per player and at most two in the level, so a full squad cannot chain towers into a permanent refuge.
- Unfolding is loud and draws monsters nearby. From 15 s it creaks and shakes: a warning for everybody.
- No building in the truck, the shop, the arena or on an extraction point. Not repairable, no upgrades.
- It never deals damage and never makes anyone invulnerable. The fall is an ordinary fall.

- **Left out on purpose:** turrets and healing stations (stronger than the shop's items), teleporters (skip the level), permanent walls
  (safe room), trampoline (exists).
- **Success criteria (falsifiable):** (a) both v1 structures get used in most levels; (b) players hold it back for a better moment instead
  of building whenever it is ready;
  (c) at least once per session somebody is caught by the collapse, and laughs; (d) deaths per level do not drop noticeably against
  sessions without it; (e) squads still buy jump upgrades.

## Fit and risk (step 2)
- **All clients.** Each player's movement runs on their own machine, so the structure must exist there: a player without the mod would see
  others stand on air and would fall through. The host owns the limits, the position, the timer and the collapse. As with the decoy, only the
  host's mod is checked; the README warns the others.
- **What it needs:** an aim preview with "fits / does not fit" (ceiling, walls, ground), a cooldown and timer in Core with tests (`DecoyCharge` does the cooldown already), one message
  type, simple models, creak and collapse sounds. The Decoy already has throwing, aiming, HUD icon, event channel and debris to build on.
  No REPOLib: nothing is a game item.
- **Physics:** plain fixed colliders on layer `Default`, the layer of the level itself. Valuables collide with it, and cart wheels collide with
  the level. **Monsters do not collide with `Default`** ([luring-monsters.md](../game/luring-monsters.md)).
- **Consequences for monsters:** they walk on a NavMesh built once per level. They will walk *through* the tower's legs and will not use the
  bridge. Fine for v1. The barricade needs a hole cut in the NavMesh on the host while it stands, which is why it comes later.
- **Player on a structure:** the game keeps the last walkable point below the player, and most chases go there. Expected: monsters crowd below.
- **Conflicts:** mods that change pits or fall damage; block-building mods. Not checked.
- **Removal:** nothing is saved.
- **Biggest unknowns -> prototype questions:**
  1. Can a player stand, jump and carry loot on it without jitter, also as a client?
  2. Does a loaded cart get over the bridge?
  3. What do the monsters really do under the tower: wait, leave, climb, or glitch?
  4. Is there room? How often does 2.5 m not fit under the ceiling?

## Prototype (step 3)
- **Timebox:** one evening. **Greybox:** grey boxes, two keys (bridge, tower), 20 s, no cooldown, no sounds, no models. First alone, then two
  players. Monsters for question 3: Trudge, Robe, Reaper, Huntsman.
- **Kill or change if** carts and players jitter, or the tower is the best answer to every monster. **Decision:** open.

## Open questions for the owner
1. Is 180 s right, and one shared cooldown (as built) or one each?

## As built (2026-12-23)
- Code: `mods/BetterUtilities/Structures/`, rules in `mods/BetterUtilities.Core/Structures/`, network event 176.
- **The tower lifts the player.** The game has no ladders, so the platform pops up under the builder on scissor arms and takes along whoever
  stands close. It gets lower under a low ceiling (1.2 to 3.2 m) and needs 1.7 m above it.
- **Models, sounds and dust are computed in code**, like the decoy's (owner: the decoy is the benchmark for style and mood). The CC0 files
  below are on the owner's machine in `~/RepoStructureAssets` as a reserve; none is used.
- Key `C` (tap switches, hold aims, release builds): the game itself uses `B`, `E`, `G`, `Q`, `T`, `V`.
- Left out for now: the overload rule (two heavy things break the bridge), because the weights of carts were not checked.

- First playtest (owner, 2026-12-23): both work; asked for a better look and a taller tower. Since then: 3.2 m instead of 2.4 m, a slower
  rise (1.4 s), and new shapes with cut edges, wood grain, railings, a coil spring and a wind-up key. The owner approved it for release as 0.2.0. Not covered:
  a test with several players.

**Next playtest, look at:** does the tower lift smoothly, also as a client and with loot in the beam; does a loaded cart get on and over the
bridge; do the lamps, dust and debris look right in a dark room; what do monsters do below; is 1.7 m of head room enough.

## Assets (step 8, reserve)
All **CC0** on their own page (read 2026-12-23), so they may go into the repo and the released mod. Seen as previews only, not heard.

| For | Candidate | Size | Notes |
|---|---|---|---|
| Tower | [Guard Tower](https://poly.pizza/m/sbaM8I229r), Quaternius | 24 KB | Best fit: a platform on four open legs. Drop the roof, or it needs a high ceiling |
| Bridge | [Metal Support](https://poly.pizza/m/ZyUjmgnTyw) truss with [Wood Planks](https://poly.pizza/m/hwQ1Fx5P8U), Quaternius | planks 11 KB | Flat, so carts can cross. Needs assembling |
| Bridge, backup | [Small Bridge](https://poly.pizza/m/j4KsIuJYnq), Quaternius | 73 KB | Prettier, but arched: a cart may get stuck |
| Barricade (later) | [Barricade](https://poly.pizza/m/JSTjgVIyX8), Kenney | 18 KB | Four nailed boards |
| Creak (warning) | [Tree creaking](https://opengameart.org/content/tree-creaking), [100 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) (squeaking wood) | 71 KB, 2 MB | |
| Crack, collapse | [35 wooden cracks, hits, destructions](https://opengameart.org/content/35-wooden-crackshitsdestructions), [75 breaking, falling, hit](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx) | 3.9 MB (`.7z`), 1.6 MB | Take single files, not the packs |
| Unfolding | [Mechanical sounds](https://opengameart.org/content/mechanical-sounds) (clank, rattle, ratchet) | under 100 KB per file seen | |
| Dust | [Kenney Smoke Particles](https://kenney.nl/assets/smoke-particles) (70), [Smoke Vapor](https://opengameart.org/content/smoke-vapor-particles) (4) | 4 x 0.11-0.17 MB for the second | One or two images are enough |
| Splinters, sparks | [Kenney Particle Pack](https://kenney.nl/assets/particle-pack) (80, 512 px) | see page | Splinters can also be real pieces, see below |

- **Not CC0, avoid or credit:** Poly Pizza's `1_PM9UWLgAb` scaffolding, `fETtk2OoFZe` metal scaffold and `35P9nOuvRN` metal bridge are CC BY 3.0.
- **Look:** the models are plain-coloured and cartoonish, the game is darker and dirty. They need a grime texture like the Decoy's. The monster
  kit's material conversion turns plain colours white (`ASSETS.md` in the new-monster skill), so do not reuse it unchanged.
- **Particles are our own:** a texture is only an image; the dust burst is a small `ParticleSystem` set up in code.
- **Collapse:** `DecoyDebris` already throws loose parts around without tripping anyone. The model must therefore come in separate pieces.
- **The game's own breaking floor** (`BreakableFloor`) has creak and break sounds and dust, but apparently only on Sunstone. Not usable
  everywhere; good as a reference for how it should feel.

## Playtests (step 6), Balance (step 7), Release notes (step 9)
- Not started. Reviews D, E and F need a human with the game.
