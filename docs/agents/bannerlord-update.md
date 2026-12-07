# Playbook: fixing a Bannerlord version-update PR

Use this when working on a PR from the **Prepare Bannerlord update PR** workflow (branch `codex/bannerlord-<version>-<run>-<attempt>`). Those PRs only change `BannerlordVersion.props`; any compile errors are API changes you fix by hand on the same branch.

## Ground rules
- Stay on the generated branch; never rename it. The preview/release workflows require the `codex/bannerlord-` prefix.
- Don't edit `BannerlordVersion.props` unless the maintainer asks for a different target.
- Keep fixes minimal and behavior-preserving. Don't refactor or change gameplay in a version PR.
- Never change save IDs or saved type names (see `CLAUDE.md`).
- The maintainer merges with their own account — merging via a workflow token would not trigger the release.

## Steps
1. **Read the target.** Open `BannerlordVersion.props` for the pinned package version (e.g. `1.4.8.119303`, or a `-beta` suffix).
2. **Build against it locally:**
   ```powershell
   dotnet build AgricultureEstate.sln -c Release -p:Platform=x64 -p:DeployToGame=false
   dotnet test AgricultureEstate.Tests/AgricultureEstate.Tests.csproj -c Release --no-build
   ```
   With the props file present, references come from NuGet `Bannerlord.ReferenceAssemblies`, so no game install is needed.
3. **Fix compile errors** in the `AgricultureEstate` project only. Domain/Application have no game references and shouldn't break. Check for renamed/moved TaleWorlds types and namespaces, changed method signatures, and removed members. Prefer the new official API over reflection.
4. **Audit Harmony patch targets** — these compile even when the target is gone, and fail at runtime. For each, confirm the type and method name still exist with compatible parameters in the new reference assemblies:
   - `DefaultClanFinanceModel.CalculateClanIncomeInternal` (manual patch in `SubModule`; postfix parameter names must match)
   - `SellPrisonersAction.ApplyForAllPrisoners`, `ApplyForSelectedPrisoners`
   - `Village.GetHearthLevel`
   - `SettlementNameplateVM.RefreshBindValues`

   Inspect the reference assembly (e.g. with `ilspycmd` or reflection over the DLL in the NuGet cache under `~/.nuget/packages/bannerlord.referenceassemblies*`) rather than guessing. Harmony prefix/postfix parameter names (e.g. `sellerParty`, `goldChange`) must match the target's parameter names.
5. **Check Gauntlet prefabs** (`_Module/GUI/Prefabs/*.xml`) if the release notes mention UI widget changes — renamed widgets or brushes fail at runtime, not build time.
6. **Check `SubModule.xml` dependencies** if official modules were renamed/added.
7. **Push to the PR branch.** CI rebuilds, tests, and refreshes the `pr-<n>-preview` prerelease ZIP.
8. **Report** in the PR: what API changes were fixed, which patch targets were verified, and what the maintainer should check in-game (open Land Management, buy/sell plots, transfer prisoners, run a project, check clan income tooltip, village nameplate icon, load an existing save).

## Limits
Compile + unit tests don't prove in-game, Harmony, or save compatibility. Say so explicitly; the maintainer tests the preview build in-game before merging.
