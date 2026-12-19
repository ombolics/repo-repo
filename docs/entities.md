# R.E.P.O. entities (monsters)

Source: community wiki https://repo-2025horror.fandom.com/wiki/Monsters (30 monsters, checked 2026-12-18; game at v0.5.0).
Danger level (1-3) controls spawn amount per level. Wiki names are used as-is; verify against the game's own type/prefab names with ILSpy before patching (see `docs/architecture.md`).

| Level | Entity | Notes |
|---|---|---|
| 1 | Apex Predator | |
| 1 | Bella | new in v0.3.0 (Monster update); rings a bell, screams when enraged |
| 1 | Birthday Boy | new in v0.3.0 |
| 1 | Elsa | new in v0.3.0; squishy inflate sounds when enraged |
| 1 | Gnome | alternate sounds during Halloween |
| 1 | Peeper | |
| 1 | Shadow Child | shrieks |
| 1 | Spewer | |
| 1 | Tick | new in v0.3.0; warning sound before lunge |
| 2 | Animal | reacts to noise |
| 2 | Banger | |
| 2 | Bowtie | |
| 2 | Chef | |
| 2 | Gambit | new in v0.3.0; circus-like tune from its wheel |
| 2 | Headgrab | new in v0.3.0 |
| 2 | Heart Hugger | new in v0.3.0 |
| 2 | Hidden | |
| 2 | Mentalist | |
| 2 | Oogly | new in v0.3.0 |
| 2 | Rugrat | |
| 2 | Upscream | alternate sounds during Halloween |
| 3 | Cleanup Crew | new in v0.3.0; voice changes by growth stage |
| 3 | Clown | |
| 3 | Headman | teeth clacking, scream, piano stinger on detection; v0.5.0 mentioned (added vs changed unclear); alternate sounds during Halloween |
| 3 | Huntsman | detects by sound/touch |
| 3 | Loom | new in v0.3.0 |
| 3 | Pony | new in v0.5.0 (Sunstone update) |
| 3 | Reaper | |
| 3 | Robe | |
| 3 | Trudge | |

Code/prefab names for every monster (verified against game v0.5.4): see [game/enemies.md](game/enemies.md). The v0.5.4
localization lists exactly these 30; `EnemyVirus` exists in code but is unreleased.
