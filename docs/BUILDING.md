# Building and releasing AgricultureEstate

## Release for a Bannerlord update

One-time setup:

1. Push the workflows and supporting files to the repository's default branch.
2. In **Settings → Actions → General → Workflow permissions**, enable **Allow GitHub Actions to create and approve pull requests**. Organization policy must permit this too. The workflow only creates PRs; it does not approve or merge them.
3. Ensure repository/organization policy permits the requested job permissions for creating branches/PRs, reporting commit statuses, and publishing tags/releases. No API keys or additional secrets are required.

The workflows are numbered in the order a game update goes through them:

| Workflow | Runs | Use it to |
| --- | --- | --- |
| **1. Create version PR** | manually | open a `codex/bannerlord-…` PR for a new game version |
| **2. Refresh version PRs / build PRs** | on every PR, or manually | build and test PRs; run it manually to merge the default branch into the open version PRs (`all`, the default) or one of them (its number) and rebuild their previews |
| **3. Publish version PR preview** | after 1 or 2, daily, or manually | publish the `pr-<n>-preview` prerelease (and mirror it to Nexus); the daily run, or a manual run without input, removes previews of closed PRs; a manual run with a run ID publishes that build |
| **4. Release merged version PR** | when a version PR is merged | publish the release |

Open **Actions → 1. Create version PR → Run workflow**, select the default branch, enter a version, and run it.

The workflow creates a branch and PR that pins the exact NuGet reference version in `BannerlordVersion.props`. It then builds and tests that PR commit and attaches a **Bannerlord initial compatibility** status with a link to the logs. The PR remains open even if compilation fails. Fix any API changes manually on the PR branch, review the changes, and merge when ready. There are no AI actions or automatic source patches.

**2. Refresh version PRs / build PRs** checks subsequent PR updates using the pinned references. It also builds and tests every other PR: when a PR has no `BannerlordVersion.props`, it uses the newest `Bannerlord.ReferenceAssemblies` version published on NuGet (beta included; stable wins over a beta of the same version). Those PRs only get a build and test run, never a preview or release. Depending on GitHub's policy, a bot-created PR's automatic checks may require approval; the manual preparation workflow performs its own initial validation regardless.

Successful builds also create or update **one GitHub prerelease per open version PR**, tagged `pr-<number>-preview`. Download its ZIP from Releases to test before merging. The tag, ZIP, checksum, and notes are updated for each successful build; notes identify the exact PR commit and source workflow. Failed builds leave the previous successful preview available, so check its commit before testing. Previews never become the latest release.

The build jobs have read-only repository access. A separate **3. Publish version PR preview** workflow, running trusted publisher code from the default branch, validates the source run, PR, pinned version, archive paths, and checksum before publishing. It skips builds for outdated PR commits. Publication and cleanup are serialized per PR.

After installing these changes, existing PRs can stay open. Run **Actions → 2. Refresh version PRs / build PRs → Run workflow** and select the default branch. Leave the input at `all` to refresh every open version PR, or enter one PR number (for example `18`). Each PR gets the default branch merged in, then is built and previewed using the default branch's packaging helpers. `all` starts one ordinary run per PR, so each PR succeeds or fails on its own. GitHub does not trigger other workflows from runs started by the workflow token, so each of those runs ends by asking **3. Publish version PR preview** to publish its build, passing its run ID. Merging the default branch into each PR also starts a regular PR build, which may wait for approval; you can ignore it, because the refresh run already builds the same commit. Use it whenever the open version PRs should pick up changes from the default branch. Refreshing is never started automatically, a release is published only when you merge a version PR, and Nexus uploads still wait for your approval.

Once a version PR is closed or merged, the next daily run of **3. Publish version PR preview** removes its temporary prerelease and tag. To remove it at once, run that workflow manually and leave its input empty. To publish a particular successful build of a version PR, run it with that build's run ID instead. GitHub blocks `pull_request_target` on public repositories by default, so the cleanup cannot run at the moment a PR closes. Merging also removes the preview; the separate merged-release workflow still rebuilds and publishes the reviewed merge commit. Release immutability must remain disabled for rolling previews. If a preview has been made immutable, cleanup/update stops instead of modifying it.

### Mirror previews to Nexus Mods

Each version PR's preview can be mirrored to its own file on the Nexus Mods page, for example "AgricultureEstate for Bannerlord 1.3.15". Every successful preview asks for approval before uploading, so approve only builds you have tested in-game. The mirror uses the official [Nexus Mods upload action](https://github.com/Nexus-Mods/upload-action) (beta, v3 API).

One-time setup:

1. Create a Nexus Mods API key at <https://www.nexusmods.com/settings/api-keys>.
2. In **Settings → Environments**, create an environment named `nexus`. Add yourself under **Required reviewers**, restrict deployments to the default branch, and add the key as the environment secret `NEXUSMODS_API_KEY`. The workflow refuses to upload if the environment has no required reviewers.

For each game version you want to mirror:

1. Upload the PR's preview ZIP by hand once. Nexus Mods can only add versions to an existing file; it cannot create new files through the API.
2. Copy the file ID from **Files → Advanced** on the mod page, or from the file's edit menu on **Manage Files**.
3. Add it to [`.github/nexus-files.json`](../.github/nexus-files.json) on the default branch. Keys are `x.y.z` for a stable game version, `x.y.z-beta` for a beta, or an exact reference package:

   ```json
   {
     "files": {
       "1.3.15": { "file_id": 12345, "update_mod_version": true },
       "1.5.4-beta": { "file_id": 12346, "category": "optional" }
     }
   }
   ```

   `category` defaults to `main`. Set `update_mod_version` to `true` for one file only, usually the newest stable game version, because the mod page has a single version field.

   **Coop previews** (version PRs whose branch ends in `-coop`) use a separate `coop_files` list with the same format, and never the `files` list, so they can't replace a normal version. While it is empty, they aren't uploaded and don't ask for approval. To start uploading them, upload the Coop ZIP by hand once as a new Nexus file and add its ID there:

   ```json
   "coop_files": {
     "1.5.7": { "file_id": 12347, "category": "optional" }
   }
   ```

   The next refresh of that PR then asks for approval.

After each successful preview publication, **3. Publish version PR preview** looks up the game version in the mapping. Unmapped versions are skipped without asking for approval. For mapped versions, the `nexus` job waits for approval. A newer build of the same file replaces an approval that is still waiting. After approval, the job checks that the PR is still open, that the preview still points at the approved commit, and that the ZIP matches its checksum. If anything has changed, it skips the upload, because the newer build requests its own approval. It then uploads the ZIP as a new version of the mapped file and archives the previous version. The Nexus version is `<game version>.<build>`, for example `1.5.7.32` or `1.5.5.33-beta`. `<build>` is the run number of **3. Publish version PR preview** (including its daily cleanup runs), so it only ever increases, though not in steps of one. The ZIP is named `AgricultureEstate-<Nexus version>.zip` and the display name is `Agriculture Estate Updated <Nexus version>`. Coop previews are named `AgricultureEstate-Coop-<Nexus version>.zip` and `Agriculture Estate Updated Coop preview <Nexus version>`. The mod `<Version>` from the csproj appears in the file description.

The upload runs the default branch's scripts. Only the approved job sees the API key, and it has read-only repository access. Removing a closed version PR's GitHub preview leaves its Nexus file: archive that file on Nexus Mods by hand, and remove its mapping entry.

### Release merged version PRs

Merging the generated version PR into the default branch triggers **4. Release merged version PR**. It checks that the PR changed `BannerlordVersion.props`, checks out the exact merge commit, builds and tests again, then publishes a GitHub release (still marked as a prerelease when targeting a beta game package). Closing without merging does not publish a merged release. Ordinary PRs, direct pushes, and merges to other branches do not publish through this workflow. Keep the generated `codex/bannerlord-...` branch name until merging. Merge using your GitHub account; merges performed with a workflow's `GITHUB_TOKEN` do not trigger the closed-PR release event.

Accepted inputs:

- `1.4.8` or `v1.4.8`: select the highest published stable reference build for that game version.
- `1.4.8.119303`: select exactly that reference package.
- `1.5.4-beta` or `1.5.4.123627-beta`: select a beta build. The release is marked as a prerelease.

Versions must be available in [Bannerlord.ReferenceAssemblies on NuGet](https://www.nuget.org/packages/Bannerlord.ReferenceAssemblies). This targets Windows Steam/GOG/Epic game builds. Early-access `e...` packages and Xbox/Game Pass builds are not supported by this workflow.

The reference package must exist before a PR can be created. Requesting the version already pinned on the default branch stops without creating another PR. A version PR changes only the reference selection; it does not claim game compatibility until you review and test it.

Successful merged builds publish a ZIP and SHA-256 checksum. The tag points directly to the reviewed merge commit. Tags include the target version, workflow run number, and attempt number, so reruns do not overwrite existing releases. If publishing fails after the merge, rerun the failed release workflow from Actions. Build/test logs are retained as workflow artifacts.

The ZIP installs as `Modules/AgricultureEstate/` and contains all module assets plus the mod's five DLLs and debug symbols: `AgricultureEstate`, `.Application`, `.Domain`, and two optional adapters that the mod loads only when the other mod is loaded: `AgricultureEstate.Coop` (Bannerlord Coop) and `AgricultureEstate.Settings` (the MCM settings page). All but `AgricultureEstate.Settings` are also in `bin/Win64_Shipping_Server`, the only folder Coop's dedicated server loads mods from. Install Harmony and MCM v5 separately. Game assemblies, reference assemblies, Coop's DLLs, and other third-party mod DLLs are not bundled.

Failing builds/tests and infrastructure failures stop publication. Compilation and the existing domain/application tests do not establish in-game, Harmony patch, or save compatibility. Release notes state this limitation. GitHub actions are pinned to commit SHAs, build jobs have read-only repository permissions, and only the publishing/cleanup jobs receive repository write permission for releases.

## Build locally

### Custom UI textures

The sprite sheet is distributed as a complete loose-asset set: its PNG in `AssetSources/GauntletUI`, its definition in `Assets/GauntletUI`, and the matching generated `.rdc` in `RuntimeDataCache`. The cache contains the compiled texture pixels; omitting it can make images work locally but disappear for users. This is an [officially documented distribution option](https://moddocs.bannerlord.com/asset-management/asset-types/overriding_assets/).

`GUI/AgricultureEstateAssets.json` records the SHA-256 checksums of these three files. Release packaging validates their checksums and verifies that the cache filename matches the texture package GUID, both before and after staging. When changing the artwork, regenerate the texture/cache together and update all three manifest checksums. Do not update just the PNG or reuse a cache from different artwork. Verify the final module on a clean game installation.

A packed client export is an alternative when the toolkit is available. To switch to this format, follow the procedure below and omit the loose `Assets` and `AssetSources` folders from the runtime module so the engine uses the packed route.

After changing the sprite sheet, use the [official module export procedure](https://moddocs.bannerlord.com/steam-workshop/uploading_updating_mod/):

1. Enable AgricultureEstate in the Modding Kit launcher and open the Editor.
2. Select **File → Publish Module**, choose **AgricultureEstate**, and enable **Client**.
3. Export to a separate directory, such as `artifacts/published`.
4. Copy the exported module's `AssetPackages` folder into `AgricultureEstate/_Module/AssetPackages` and commit the generated `.tpac` files alongside the updated source images and sprite XML.
5. Run `./scripts/Test-ModuleAssets.ps1 -ModulePath AgricultureEstate/_Module`.
6. Verify the packaged module on a clean game installation without the authoring module or its local runtime cache. Check the land clearance, patrol, storehouse, workers, and stockpile icons in Land Management.

Release packaging checks both the source module and staged module for either the complete loose-asset set or a client package containing the custom sprite sheet. This catches missing data; it does not replace the clean-install check. Exporting a module locally does not upload it to Steam Workshop.

### Compile and package

Before a version PR is merged, local builds default to the existing game/version-switcher references. Once `BannerlordVersion.props` exists, it also pins local builds to NuGet references. An explicit command-line version overrides the pinned version:

```powershell
dotnet build AgricultureEstate.sln -c Release -p:Platform=x64 -p:BannerlordVersion=1.4.8.119303
dotnet test AgricultureEstate.Tests/AgricultureEstate.Tests.csproj -c Release --no-build
```

To reproduce a tagged release, check out the tag and build with its `BannerlordVersion.props`. Reference assemblies are compile-time metadata; running the mod still requires the corresponding installed game.

On Windows, create the same release ZIP locally in a fresh `artifacts/package` directory:

```powershell
./scripts/Read-ReleaseTarget.ps1
./scripts/Build-Release.ps1 -BannerlordVersion 1.4.8.119303 -Package
```

### Bannerlord Coop references

`AgricultureEstate.Coop` compiles against Bannerlord Coop's `Common`, `GameInterface`, `LiteNetLib`, `protobuf-net` and `Autofac` DLLs; the Coop team allows building against them (2026-12-10). They are compile-time references only and never ship. The pinned Coop release is set in `AgricultureEstate.Coop/AgricultureEstate.Coop.csproj` (`CoopVersion`, `CoopZipSha256`). On the first build the project downloads that release from GitHub, checks its SHA-256, and keeps only those DLLs in `artifacts/coop-references/<version>/`; CI does the same, so no workflow step is needed. To build against another Coop folder (for example an installed `Modules\Coop\bin\Win64_Shipping_Client`), pass `-p:CoopAssemblyDir=<folder>` or set `COOP_ASSEMBLY_DIR`.

To move to a new Coop release, update `CoopVersion` and `CoopZipSha256` (the release's `manifest.json` lists the client ZIP's SHA-256), rebuild, and test hosting and joining in-game: the adapter only fails at runtime if Coop changed an interface it uses.

