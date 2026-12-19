# repo-repo

Mods for the game **R.E.P.O.** (BepInEx 5 / Harmony / Unity Mono), kept as one monorepo.

## Layout

```
mods/
  <ModName>/            BepInEx plugin: thin glue (entry point, config, Harmony patches) + Thunderstore files
  <ModName>.Core/       Pure logic. No game / Unity / BepInEx references => unit-testable, CI-buildable
tests/
  <ModName>.Core.Tests/ xUnit tests for the Core project
docs/architecture.md    Conventions, how to add a mod, patching, testing, releasing
tools/                  Helper scripts
```

`ExampleMod` is a working template: copy it to start a new mod (steps in [docs/architecture.md](docs/architecture.md)).

## Quick start

Requirements: [.NET SDK 8](https://dotnet.microsoft.com/download) (a .NET runtime alone is not enough) and R.E.P.O.
installed (Steam) with BepInEx: `BepInEx-BepInExPack` **5.4.2305 or newer** (older packs do not load on the current
Unity 6 game), installed through Gale / r2modman or unzipped into the game folder; then launch the game once.
For packaging: `dotnet tool install -g tcli`.

```sh
dotnet test RepoMods.Core.slnf    # logic tests only, no game needed
dotnet build mods/ExampleMod      # compiles against the local game and copies the plugin into BepInEx/plugins
dotnet run --project mods/ExampleMod   # same, then starts the game
```

(Always name the solution/project: the root holds two solution files, so a bare `dotnet build` is ambiguous.)

If the game is not found automatically (for example it is in a second Steam library such as `D:\SteamLibrary`), copy
`Directory.Repo.props.example` to `Directory.Repo.props` and set the path.

## Rules of thumb

1. Decisions go in `*.Core` (tested). Game interaction goes in the plugin project (thin, defensive).
2. Package versions live only in `Directory.Packages.props`. A mod's version lives in its `.csproj` (and `thunderstore.toml`, checked by CI).
3. Never commit game assemblies or `Directory.Repo.props`.

## Working with AI coding agents

[AGENTS.md](AGENTS.md) holds the instructions for agentic coding tools (game background, wiki links, commands, conventions);
`CLAUDE.md` imports it for Claude Code, and `.claude/` contains shared settings and slash commands (`/new-mod`, `/release`).
