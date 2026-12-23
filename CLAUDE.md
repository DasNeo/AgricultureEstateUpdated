# AgricultureEstate — agent guide

Mount & Blade II: Bannerlord single-player mod. Players buy village land, earn rent, and run prisoner-labor production from a village **Land Management** menu. Public repo (`DasNeo/AgricultureEstateUpdated`); user-facing docs live in `README.md`, build/release docs in `docs/BUILDING.md`.

Deeper references:
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — layers, game boundary, patches, persistence, UI.
- [docs/agents/bannerlord-update.md](docs/agents/bannerlord-update.md) — fixing a `codex/bannerlord-*` version-update PR.
- [docs/ideas/](docs/ideas/) — collaborative design drafts (see "Design docs" below).

## Build and test

Windows, .NET SDK 10 installed; all projects target `net48`, C# 10, nullable enabled.

```powershell
dotnet build AgricultureEstate.sln -c Release -p:Platform=x64 -p:DeployToGame=false
dotnet test AgricultureEstate.Tests/AgricultureEstate.Tests.csproj -c Release --no-build
```

Game references come from one of (first match wins):
1. `-p:BannerlordVersion=<x.y.z.build>` or a committed `BannerlordVersion.props` → NuGet `Bannerlord.ReferenceAssemblies` (what CI uses).
2. `BANNERLORD_GAME_DIR` env var → the installed game's `bin\Win64_Shipping_Client`.
3. Fallback: `..\BannerlordVersionSwitcher\current` (sibling folder on the maintainer's machine).

Release scripts have plain-PowerShell regression tests in `scripts/tests/` (not Pester, not run by CI). Run them when touching `scripts/`:
```powershell
Get-ChildItem scripts/tests/*.Tests.ps1 | ForEach-Object { & $_.FullName }
```

Release packaging (`scripts/Build-Release.ps1 -Package`) needs a fresh `artifacts/package` folder; `artifacts/` is gitignored.

## Deploying to the game for in-game testing

Unit tests cover only Domain/Application logic and the prisoner transfer/sale boundary. Harmony patches, Gauntlet UI, and save loading need in-game testing, which the maintainer does.

To hand the maintainer a testable build, set the game path and deploy:
```powershell
$env:BANNERLORD_GAME_DIR = 'C:\path\to\Mount & Blade II Bannerlord'
dotnet build AgricultureEstate.sln -c Debug -p:Platform=x64 -p:DeployToGame=true
```
`DeployMod` copies only the mod's DLLs + PDBs (`AgricultureEstate`, `.Application`, `.Domain`, and `AgricultureEstate.Coop` and `AgricultureEstate.Settings` from their own projects) into `Modules\AgricultureEstate\bin\Win64_Shipping_Client`. If you changed anything under `AgricultureEstate/_Module/` (XML prefabs, strings, `SubModule.xml`, sprites), say so — those files must be copied to the game's module folder separately. Ask before deploying if `BANNERLORD_GAME_DIR` is unset rather than guessing a path. Bannerlord must be restarted to load a new build. After deploying, list what to check in-game for the change.

## Project layout

| Project | Role | May reference game? |
| --- | --- | --- |
| `AgricultureEstate.Domain` | Pure estate rules: economy, plot availability, projects, `EstateState`. | No |
| `AgricultureEstate.Application` | Use cases (`EstateManagement`) over ports `IEstateStore`, `IEstateAccount`. | No |
| `AgricultureEstate` | The mod: bootstrap, campaign behavior, Harmony patches, persistence, Gauntlet UI. Ships `_Module/` assets. | Yes |
| `AgricultureEstate.Coop` | Optional Bannerlord Coop adapter (`ICoopBridge`), loaded by reflection only when Coop is loaded. Compiles against Coop's DLLs (pinned release, downloaded at build). | Yes, and Coop |
| `AgricultureEstate.Settings` | Optional MCM adapter: the settings page (`Settings`), loaded by reflection only when MCM is loaded. | Yes, and MCM |
| `AgricultureEstate.Tests` | xUnit tests for Domain/Application; links `SellPrisonersPatch.cs` and `EstatePrisonerTransfer.cs` in with game doubles. | Only via doubles |

`ArchitectureTests` fail the build if Domain/Application reference TaleWorlds, SandBox, StoryMode, MCM, Harmony, or Coop. `AgricultureEstate.dll` must not reference Coop or MCM either: everything Coop-specific goes in `AgricultureEstate.Coop`, everything MCM-specific in `AgricultureEstate.Settings`. The game refuses a mod DLL with a type it can't load, and Coop's dedicated server has no MCM. Read settings through `EstateConfiguration`; a new setting goes in `IEstateSettings`, `DefaultEstateSettings`, `Settings`, `FileEstateSettings` and `_Module/settings.xml` (read instead of MCM on the dedicated server). Put new game-independent logic in Domain/Application and test it there; keep the game project a thin adapter.

## Hard rules

### Save compatibility — never break existing saves
- `SaveDefiner` base ID `1436500002`, the class IDs (`VillageLand` 1, `VillageEstate` 2, `OwnerEstate` 3) and the container definitions must not change.
- Estates are saved as `Dictionary<Settlement, VillageEstate>` under `"_estates_v2"`; each `VillageEstate` holds its owners' `OwnerEstate`s by owner ID. `VillageLand` under `"_village_land"` is the old format: only loaded and converted once (`VillageLand.ToVillageEstate`), never written. Keep it registered so old saves load.
- Never renumber, reuse, or remove `[SaveableProperty]`/`[SaveableField]` IDs on saved types: `VillageLand` 1–19 (frozen), `VillageEstate` 1–7 (next free **8**), `OwnerEstate` 1–13 (next free **14**). Don't rename or re-namespace saved types.
- New saved state: add a new ID, and make the code tolerate the default/null value an old save will load with (see `_plot_settings_initialized` for the pattern).
- New saved types need their own class ID in `SaveDefiner` and any new container definitions.
- Call out any persistence change explicitly in the PR description.

### Game boundary
- Namespaces in the game project are mostly flat `AgricultureEstate` regardless of folder; `SubModule.xml` points at `AgricultureEstate.SubModule`, so don't move/rename that class.
- Harmony patches: attribute patches are applied by `harmony.PatchAll()` in `OnSubModuleLoad`; the clan finance postfix is applied manually in `OnAfterGameInitializationFinished` (and unpatched first to avoid duplicates). Patches target private TaleWorlds methods by string name — verify names against the referenced game version.
- Do not bundle game, Harmony, MCM, or Coop DLLs; only the mod's five assemblies ship (all but `AgricultureEstate.Settings` also in `bin/Win64_Shipping_Server` for Coop's dedicated server).

### Bannerlord Coop
- In a Coop session the host owns every estate and runs every change (gold, rosters, hearths only change on the host). Guests send `EstateRequest`s and show the copies the host sends back (`EstateNetwork`). Any new estate action must go through `EstateActions` so it works for guests too.
- Use the owner's hero (`EstatePlayers.HeroOf(land.OwnerId)`) for perks, skills, gold, party and faction, never plain `Hero.MainHero`, except in UI code for the local player. Tell owners things through `EstateNotices`, not `InformationManager`, so a guest's news doesn't show on the host.
- Changing `EstateRequest`/`EstateUpdate` means bumping `EstateMessageCodec.FormatVersion`. Don't rename the adapter's message classes (Coop identifies them by full name).
- The Coop build in use is pinned in `AgricultureEstate.Coop.csproj`; see docs/BUILDING.md.

### Localization
- All player-facing text uses `{=agricultureestate_<area>_<name>}Fallback text` IDs. Add every new ID to `_Module/ModuleData/Languages/std_module_strings_xml.xml`. The JP files may lag; don't machine-translate into them unless asked.

### UI sprites
- The sprite sheet PNG, its definition, and the `RuntimeDataCache/*.rdc` must change together and `GUI/AgricultureEstateAssets.json` checksums must be updated. Agents can't regenerate the `.rdc`; don't touch these without the maintainer. Validate with `./scripts/Test-ModuleAssets.ps1 -ModulePath AgricultureEstate/_Module`.

### Versioning
- Mod version appears in both `AgricultureEstate/AgricultureEstate.csproj` (`<Version>`) and `_Module/SubModule.xml` (`v`-prefixed). Keep them in sync if bumping.

## CI / release (summary — details in docs/BUILDING.md)
- Workflows are numbered by stage; their files keep the old `bannerlord-*.yml` names (scripts and the Nexus build number depend on them), and `3.`'s `workflow_run` list must match the `name:` of 1 and 2.
- `1. Create version PR` (manual) creates a `codex/bannerlord-<version>-…` branch that only pins `BannerlordVersion.props`. Keep that branch name — the preview and release workflows key off the `codex/bannerlord-` prefix.
- `2. Refresh version PRs / build PRs` builds/tests every PR and, via `3. Publish version PR preview`, publishes a rolling `pr-<n>-preview` prerelease for version PRs (only when `BannerlordVersion.props` exists). Run 2 manually (input `all`, or one PR number) to refresh the open version PRs from `master`; it is never started automatically for that, by design. Runs started by `all` use `GITHUB_TOKEN`, which never triggers `workflow_run`, so they request 3 via `workflow_dispatch` with `source_run_id`. A daily run of 3 removes previews of closed PRs; `pull_request_target` is blocked on this public repo, so don't use it.
- Each published preview can be mirrored to a Nexus Mods file. The upload is mapped by game version in `.github/nexus-files.json` (`coop_files` for branches ending in `-coop`, `files` for all others) and runs only after approval in the `nexus` environment.
- Merging a version PR that changed `BannerlordVersion.props` publishes a release from the merge commit.
- Workflow actions are pinned to commit SHAs; build jobs are read-only and privileged jobs run default-branch code only. Preserve both when editing workflows.

## Design docs (`docs/ideas/`)
Collaborative drafts written with the maintainer. When discussing design, update the relevant doc: record confirmed decisions in its decision tables/log, keep open questions marked as open, and note superseded decisions rather than deleting them. A design doc alone does not authorize implementation — implement only when explicitly asked.

## Working conventions
- Branch from `master` for changes (`fix/…`, `feature/…`, `ci/…`); PRs target `master`.
- Keep `README.md` in sync when player-visible behavior, settings, or perk effects change.
- Gameplay terms used in code: "slaves" = prisoner workers, "plots" developed vs. undeveloped, "projects" = Land Clearance / Expand Storehouse / Increase Patrols. Legacy misspellings (`Avalible…`, `ClanFiancePatch`) are load-bearing in places (save properties) — don't "fix" them on saved members.
