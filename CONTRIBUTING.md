# Contributing

Thanks for helping out! Read [docs/architecture.md](docs/architecture.md) first; this is the short version.

## Layout rule

- **`<Mod>.Core`**: all decisions, rules, math and parsing. Plain .NET, no game references, unit-tested.
- **`<Mod>`** (plugin): thin glue only: entry point, config, Harmony patches. A patch reads game state,
  asks Core what to do, and applies the answer. If a patch grows testable `if` logic, move it to Core.

## Running tests

```sh
dotnet test RepoMods.Core.slnf
tools/check-versions.sh   # csproj version must match thunderstore.toml
```

Plugin projects need the game installed to compile, so CI only builds and tests Core.

## Adding a mod

```sh
tools/new-mod.sh <ModName>
```

Then fill in the mod's `README.md`, `CHANGELOG.md`, descriptions and `icon.png` (see the architecture doc).

## Pull requests

Use the PR template checklist. Bump the version in both the `.csproj` and `thunderstore.toml`, update the
CHANGELOG, and state whether the mod is host-only or needs to be installed on all clients.
Never commit game assemblies or `Directory.Repo.props`.
