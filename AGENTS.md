# AGENTS.md

Instructions for AI coding agents (Claude Code, and any tool that reads `AGENTS.md`) working in this repository.
Humans: this is also a good short orientation. Details live in [README.md](README.md) and
[docs/architecture.md](docs/architecture.md); do not duplicate them here, link to them.

> **How to grow this file:** when you learn something that would have saved you time (a gotcha, a command that
> works, a convention the user corrected), add it to the right section below. Keep entries short and factual.
> Put things that are *only* about one mod into that mod's own `README.md`/notes, not here.

## 1. What this repo is

A monorepo of mods for the game **R.E.P.O.** (BepInEx 5 / HarmonyX / Unity Mono), published on Thunderstore.
Owner/author namespace: `ombolics`. Language: C#. Conversation with the owner may be in Hungarian; code, comments,
commit messages and docs are in English.

## 2. About the game (R.E.P.O.)

*Facts below come from the community wiki and Steam; they change with game updates. When a detail matters
for a patch, verify it against the current game assemblies (section 7), not this section.*

- **What it is:** an online co-op horror game with physics, proximity voice chat and monsters. Up to 6 players
  (the wiki says "you and up to 5 other players") enter dangerous locations and use a physics-based grab beam to
  carry **valuables** out. Similar in spirit to Lethal Company and Content Warning.
- **Developer / engine / release:** [semiwork](https://semiwork.se/) (Sweden), Unity, Steam release 2025-02-26
  ([Steam app 3241660](https://store.steampowered.com/app/3241660/REPO/)). It is still updated, so game
  internals shift between versions.
- **Name & setting:** *Retrieve, Extract, and Profit Operation*. Players are **Semibots** (robot repossession agents)
  working for the **Taxman** / Aratal Automations.
- **Core loop:** truck drops the team at a **location** -> find valuables -> carry them to the
  **Extraction Point(s)** until the level's value quota is met (all extraction points must be closed to finish) ->
  go to the **Service Station** (shop) and spend the money on items and upgrades -> next level. If every player dies
  the run ends in the **Disposal Arena**.
- **Locations:** five normal levels (Headman Manor, McJannek Station, Swiftbroom Academy, Museum of Human Art,
  Sunstone Valley Resort), plus the special Service Station (shop, no monsters) and Disposal Arena. Valuables are
  specific to the location they spawn in.
- **Valuables:** value types range from "Very Cheap" ($250-500) up to "Expensive++" ($45k-50k) and have size types
  that decide where and how many spawn. They break when handled roughly, which lowers their value.
- **Monsters (enemies):** about 30 types, grouped into danger levels 1-3 that control how many spawn per level.
  Each has a weight class (very light ... very heavy) and can be stunned by grabbing once enough strength upgrades
  are bought.
- **Upgrades & items:** upgrade boxes (colour-coded: Grab, Movement, Stamina, Health, Misc) raise Semibot stats
  (base health 100, stamina 40); items include weapons, health packs, grenades/mines, extra C.A.R.T. carts and
  Energy Crystals that refill the truck's energy. Prices scale with level and with how many you already own.
- **Networking:** built on Photon PUN. A mod feature is either host-only or needed on every client; decide and
  document that for every feature (see section 6).

### Where to read more

| Topic | Link |
|---|---|
| Wiki home (community, Fandom) | https://repo-2025horror.fandom.com/wiki/Repo_Wiki |
| Game overview | https://repo-2025horror.fandom.com/wiki/R.E.P.O. |
| Monsters | https://repo-2025horror.fandom.com/wiki/Monsters |
| Valuables | https://repo-2025horror.fandom.com/wiki/Valuables |
| Locations | https://repo-2025horror.fandom.com/wiki/Locations |
| Extraction Point | https://repo-2025horror.fandom.com/wiki/Extraction_Point |
| Service Station (shop) | https://repo-2025horror.fandom.com/wiki/Shop |
| Purchased items | https://repo-2025horror.fandom.com/wiki/Purchased_Items |
| Upgrades | https://repo-2025horror.fandom.com/wiki/Upgrades |
| Player (Semibot) | https://repo-2025horror.fandom.com/wiki/Semibot_(Player) |
| Lore | https://repo-2025horror.fandom.com/wiki/Lore |
| Update / version history | https://repo-2025horror.fandom.com/wiki/Updates |
| Chat commands, settings, tutorial | https://repo-2025horror.fandom.com/wiki/Chat_Commands , `/wiki/Settings` , `/wiki/Tutorial` |
| Mod ecosystem (Thunderstore, R.E.P.O. community) | https://thunderstore.io/c/repo/ |
| REPOLib (items/enemies/levels helper library) | https://github.com/ZehsTeam/REPOLib |
| BepInEx docs | https://docs.bepinex.dev/ |
| HarmonyX / Harmony patching | https://harmony.pardeike.net/articles/intro.html |

**Fetching the wiki from an agent:** plain page requests to Fandom return HTTP 403 (bot protection), but the
MediaWiki API works, e.g.
`curl -sL "https://repo-2025horror.fandom.com/api.php?action=parse&prop=wikitext&redirects=1&format=json&page=Monsters"`
(`action=query&list=allpages` lists every page). In sandboxed sessions the host may need to be on the network
allowlist. The wiki is fan-maintained: treat numbers as approximate and note the game version when you rely on one.

## 2b. Process: features and mechanics are not "code first"

Read [docs/mod-development-process.md](docs/mod-development-process.md) before adding or changing a **mechanic, feature
or whole mod**. Short version: baseline of the current game (version, loop, economy) -> one-page feature brief
(intent, pillars, success criteria) -> fit/risk (netcode, REPOLib, conflicts) -> timeboxed greybox prototype with a
go/change/kill gate -> tested Core logic -> Harmony integration -> playtests -> balance -> visual/audio polish last ->
release -> watch game updates.

Rules for agents:
- For a new or changed mechanic, produce the feature brief (`/feature-brief <Mod> <idea>`) and show it to the user
  **before** writing production code. Say which process step you are on.
- Reviews D (in-game technical), E (playtest) and F (feel/audio) need a human with the game: list them as open, never
  as done.
- Sound, VFX and UI polish are planned in the brief but implemented after the mechanic works.
- **Every new mod or feature idea gets a GitHub issue** (labels `enhancement`, `area:mod`), opened as soon as the idea is
  stated, before or alongside the brief. The issue carries the description (pitch, problem, rules, open questions,
  success criteria, tasks); research and briefs stay in `docs/` and the issue only **links** them (use
  `blob/main` URLs, and check the file exists on `origin/main`, otherwise say which branch holds it). Keep the issue
  and the brief in step: link the issue from the brief and the brief from the issue.
- Bug fixes and config tweaks do not need the full path.

## 3. Repository map

```
mods/<Mod>/            BepInEx plugin: thin glue (Plugin.cs, Config/, Patches/) + Thunderstore files
mods/<Mod>.Core/       Pure logic, no game/Unity/BepInEx references (netstandard2.1)
tests/<Mod>.Core.Tests xUnit tests for Core (net8.0)
mods/RepoDevTools/     Dev-only plugin, NEVER published: balance data dump (docs/game/balance-data.md), local debug console
docs/architecture.md   Conventions, adding a mod, patching, testing, releasing  <- read before structural changes
docs/mod-development-process.md  How to design/build/review/release a feature (steps, review matrix, brief template)
docs/features/         One-page feature briefs (one file per feature)
docs/game/             Game knowledge base: how R.E.P.O. works inside, per subsystem  <- read before patching the game
tools/check-versions.sh  Checks <Version> in .csproj == versionNumber in thunderstore.toml
tools/decompile-game/  Regenerates the local, git-ignored .game-src/ (decompiled game code) for reading
.game-src/             Local only, git-ignored: decompiled game code. Read it, never commit or quote it
RepoMods.sln           Everything (needs game assemblies)
RepoMods.Core.slnf     Game-independent subset: what CI builds and tests
```

Which mod a feature goes into (do not make a new mod for something that fits one of these):

| Mod | Holds |
|---|---|
| `VoiceSwap` | Replacing the voices of the game's monsters |
| `ExoticEnemies` | All of our own monsters, singing Caroler included; built on `MonsterKit` (shared source, not a mod) |
| `BetterUtilities` | Small player abilities and conveniences, one folder each (first: `Decoy/`) |
| `Events` | Level events (first: the item geyser) |
| `DeathReplay` | Filming deaths and playing the clips on the replay station in the shop |
| `RepoDevTools` | Developer-only tools (balance dump, debug console, next-level key); not for players |

`ExampleMod` is the template for new mods. `.claude/commands/new-mod.md` automates copying it.

## 4. Commands

```sh
dotnet test RepoMods.Core.slnf --configuration Release   # the check that must pass; works anywhere, no game needed
tools/check-versions.sh                                  # version sync check (CI runs it too)
dotnet build mods/<Mod>                                  # needs the game installed; copies plugin into BepInEx/plugins
```

- Always name the solution/project: the root holds two solution files, so a bare `dotnet build` is ambiguous.
- The SDK is pinned by `global.json` (.NET 8, roll-forward latest feature).
- **Plugin projects (`mods/<Mod>/`) need game assemblies.** In cloud/CI sandboxes without the game, compile them with
  `dotnet build RepoMods.sln --configuration Release -p:UseGameLibs=true` (stripped public reference package
  `R.E.P.O.GameLibs.Steam`, see `docs/architecture.md`). Never commit game DLLs. A green compile is not a play-test:
  say plainly in your report that the plugin was compiled only (against which GameLibs version) and not play-tested.
- If a change touches only Core + tests, `dotnet test RepoMods.Core.slnf` is full verification.

## 5. Code conventions

- **Decisions in `*.Core`, game interaction in the plugin.** A Harmony patch reads game state, asks Core what to do,
  applies the answer. If a patch grows testable `if` logic, move it to Core and pass plain values, not game types.
- Every new Core behaviour gets xUnit tests; test names read as sentences (`Scale_clamps_the_multiplier...`).
- Patches: one patched type per file named `<Target>Patch`, prefer `Postfix`, use `nameof(...)` and typed
  `[HarmonyPatch(typeof(...))]`, always honour the `Enabled` config, never let an exception escape into the game loop
  (catch at the patch boundary, log once).
- Config: all BepInEx entries in one `ModConfig` class per mod; **config keys and the plugin GUID are stable after
  release** (they identify the config file). Never rename them without a migration.
- Package versions live only in `Directory.Packages.props` (central package management). Do not put `Version=` on
  a `PackageReference`.
- Mod version lives in the mod's `.csproj` `<Version>` **and** `thunderstore.toml` `versionNumber`; keep equal.
- Formatting follows `.editorconfig` (nullable enabled, file-scoped namespaces). Avoid a global "Utils" class.
- Keep comments for the *why*. Don't add dependencies without a reason; REPOLib only for mods that add content.

## 6. Mod design checklist (game-specific)

For every new feature, decide and write down in that mod's README (green/yellow/red guide:
[docs/game/modding-limits.md](docs/game/modding-limits.md)):
1. **Host-only or every client?** (Photon PUN: state authority is the host/master client; each player owns their own
   health and movement. Vanilla and modded players of the same game version can meet in public lobbies.)
2. **Does it affect a save/run in a way that breaks when the mod is removed?**
3. **Which game version did you verify against?** Game updates rename things; typed patches turn that into build errors.
4. Player-facing README text describes behaviour, not implementation (it is the Thunderstore page).

## 7. Finding things in the game code

Start with the knowledge base [docs/game/README.md](docs/game/README.md): architecture, networking, levels, enemies,
valuables, player, items, saves, UI and a patching cookbook, mapped from game v0.5.4. It says which methods to patch and
who (host/client/owner) runs them.

Game code is not in the repo. On a machine with the game, `tools/decompile-game/decompile-game.ps1 -GameDir <game>`
decompiles it into the git-ignored `.game-src/` (one `.cs` per type, global namespace); grep there to verify a detail.
Otherwise open `<game>/REPO_Data/Managed/Assembly-CSharp.dll` in ILSpy. Without the game, the `R.E.P.O.GameLibs.Steam` package
(`ref/netstandard2.1/Assembly-CSharp.dll`) still lists every type, field and method *name* (bodies are stripped), which is
enough to check that a patch target exists. Write what you learn in your own words under `docs/game/`; do not commit
decompiled code or the DLLs. After a game update check
`BepInEx/LogOutput.log` for patch errors first. Local game path overrides go in the git-ignored
`Directory.Repo.props` (template: `Directory.Repo.props.example`).

## 8. Git, PRs and releases

- Develop on the branch the session/user names; open PRs as drafts. Never force-push someone else's branch.
- Commit messages: short imperative subject, body explains *why*. One logical change per commit.
- Never commit: game assemblies, `Directory.Repo.props`, `bin/`/`obj/`/`artifacts/`, secrets or Thunderstore tokens.
- Release flow (also `.claude/commands/release.md`): update `CHANGELOG.md` -> bump version in `.csproj` and
  `thunderstore.toml` -> merge to `main`. `.github/workflows/release.yml` then builds, publishes and tags.
  **Merging a version bump to `main` publishes it, and publishing is outward-facing: only do either when the user
  explicitly asks.** Commit only assets (sounds, model bundles) that may be distributed: the repo and packages are public.

## 9. Agent tooling in this repo

- `CLAUDE.md` imports this file, so Claude Code and other agents share one source of truth. Edit `AGENTS.md`,
  not `CLAUDE.md`.
- `.claude/settings.json`: shared permissions and a SessionStart hook that installs the .NET 8 SDK in cloud sessions.
  Personal overrides go in `.claude/settings.local.json` (git-ignored).
- `.claude/commands/`: `/feature-brief <Mod> <idea>` starts a feature (baseline + one-page brief), `/new-mod <Name>` scaffolds a mod from the template, `/release <Mod> <version>` prepares a release.
- `.claude/skills/new-monster/`: adds a monster to a mod (usually `ExoticEnemies`) from a description and an animated model,
  compares it with the game's own monsters, and carries it to a playtest. Monsters share the code in `mods/MonsterKit`; do not
  copy it into a mod. Agents without skills: read `SKILL.md` there and follow it.

## 10. Known gotchas / learned the hard way

_(Add entries here, newest first. Format: what happened -> what to do instead.)_

- Thunderstore moderators rejected all five mods (2026-12-24): "test your mods before upload, and use the AI Generated category" ->
  keep `ai-generated` in `[publish.categories]` of every `thunderstore.toml`, and do not release a mod version that nobody has
  played in the game. A rejected package is only reinstated by Thunderstore support.
- A TextMeshPro text in the HUD font (Teko) stayed invisible without any error: with `TextOverflowModes.Ellipsis` a line higher
  than its box is dropped whole (`textInfo.characterCount` is 0) -> make the box at least 1.6 x the font size high.
- Releases are compiled against GameLibs (0.4.4), which can be older than the game (0.5.4): `ParticleScriptExplosion.Spawn`
  gained an optional parameter, so the CI-built call would throw `MissingMethodException` -> call such methods through
  reflection, and after touching game calls check the GameLibs-built DLL's references against the installed game (Mono.Cecil).
- BepInEx 5.4.21 (BepInExPack 5.4.2100) on game v0.5.4 / Unity 6000.3 loaded nothing and did not even rewrite
  `BepInEx/LogOutput.log` -> install BepInExPack 5.4.2305 or newer. If `LogOutput.log`'s timestamp does not change
  after a launch, BepInEx did not run: check the pack version before debugging the mod.
- `dotnet build mods/<Mod>` failed with `CS0012 MonoBehaviour ... not referenced` (and MSB3245 for `Assembly-CSharp`):
  Linkoid finds the game only via the Steam uninstall registry key or the default Steam library, not a second library
  such as `D:\SteamLibrary` -> set `GameDirectory` in `Directory.Repo.props` (or pass `-p:GameDirectory=<path>\`).
- docs/game said Unity 2022.3.67, copied from a stale `LogOutput.log`; the game is Unity 6000.3.28 -> take the Unity
  version from `Player.log` ("Initialize engine version") of a launch you just did.
- dnSpy 6.1.8 `net-win64` zip is broken (deps.json lists files the zip lacks; console exe is GUI-subsystem) -> use the
  ILSpy-based `tools/decompile-game/decompile-game.ps1`.
- Old `Player.log` showed `VERSION: v0.3.2` while the installed game was v0.5.4 -> logs can be stale; take the version
  from the `Version - RELEASE` asset or the Steam build id (docs/game/README.md).
- Enemy display names differ from code names (Apex Predator = `EnemyDuck`, Gambit = `EnemySpinny`, ...) -> use
  the table in docs/game/enemies.md or `StreamingAssets/Localizations/Default/HUD.tsv`.

- GameLibs restore fails with `NU1102 UnityEngine.Modules` -> that package lives on the BepInEx feed; `NuGet.Config`
  source mapping must list it (it does). Do not widen the mapping to `*`.
- Fandom pages return 403 to plain HTTP clients -> use the MediaWiki `api.php` (section 2).
- The community modding wiki is https://repomods.com (VitePress). It needed to be added to the cloud network allowlist.
