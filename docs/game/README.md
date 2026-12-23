# Game notes (our own words)

Per-subsystem notes on how R.E.P.O. works, written while building mods, so the next mod does not start from zero.
Rules: write **what you verified and how** (game version, tool), keep decompiled code and game DLLs **out of the repo**,
mark anything unverified. One file per subsystem; add a row here when you add a file.

| File | Subsystem |
|---|---|
| [level-loading-and-enemies.md](level-loading-and-enemies.md) | Changing level, the loading screen, level generation, enemy selection |
| [enemy-basics.md](enemy-basics.md) | Enemy classes, NavMesh agents, how a player is hurt (`Hurt`, `enemyIndex`) |
| [rooms-fog-and-culling.md](rooms-fog-and-culling.md) | Room volumes, per-room fog, which "culling" code exists and what it does not do |
| [voice-chat.md](voice-chat.md) | The local microphone stream, how to listen to it, muting |
| [hud.md](hud.md) | HUD canvas, text style, colours and motion |
| [luring-monsters.md](luring-monsters.md) | Making a monster drop its target and go somewhere: noise, blinding, state changes, physics layers |
