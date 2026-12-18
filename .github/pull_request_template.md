## What and why

<!-- Short description; link the issue (Closes #N). -->

## Checklist

- [ ] Logic lives in `*.Core` and has tests; the plugin project is thin glue
- [ ] `dotnet test RepoMods.Core.slnf` passes
- [ ] `CHANGELOG.md` updated
- [ ] Version bumped in the `.csproj` **and** `thunderstore.toml` (`tools/check-versions.sh`)
- [ ] Host-only / all-clients requirement documented in the mod README
- [ ] No game assemblies or `Directory.Repo.props` committed
