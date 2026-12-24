# MonsterKit

Everything a monster can do, as source code that any mod of this repo compiles in. It is not a mod: there is no plugin and
nothing to install. `mods/MonsterKit.Core` holds the decisions (tested in `tests/MonsterKit.Core.Tests`), this folder what
touches the game.

- **Use it:** the `new-monster` skill does it. By hand: import `MonsterKit.props` in the mod's `.csproj`, write one
  `MonsterDefinition` per monster under `Monsters/`, and call `MonsterKit.MonsterHost.Start(this, ...)` once in `Awake`.
- **Per monster:** a config file (`BepInEx/config/<GUID>.<Monster>.cfg`) and a folder next to the plugin
  (`monsters/<monster>/` with the AssetBundle and `sounds/`). A monster's name never changes after a release: both, and the
  network channel, depend on it.
- **Why source and not a DLL:** two mods with different versions of the kit can be installed side by side.
- **What it can and cannot do:** [enemy-behaviour-comparison.md](../../docs/game/enemy-behaviour-comparison.md). The settings are
  in `MonsterConfig.cs`; the Test Monster in `mods/ExoticEnemies` shows all of it with the defaults.
- **One of the game's own enemies:** set `GameEnemy` in the definition. It then has a body that can be lifted, and the game picks it for
  levels; "Two kinds of kit monsters" in the comparison says how.
- **Host or every client:** the host thinks for the monsters; every player needs the mod and the model files to see them.
