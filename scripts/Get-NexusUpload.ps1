[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateRange(1, 2147483647)][int]$PullRequestNumber,
    [Parameter(Mandatory)][string]$SourceCommit,
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$GameVersion,
    # Monotonic build counter (the publishing workflow's run number). Nexus versions are
    # <game version>.<build>, e.g. 1.5.7.32, so every upload sorts above the previous one.
    [Parameter(Mandatory)][ValidateRange(1, 2147483647)][int]$BuildNumber,
    [string]$OutputDirectory = 'nexus'
)
# Runs after the maintainer approves a Nexus Mods upload, possibly hours after the build.
# Revalidates that the approved build is still the PR's published preview, then stages its ZIP.
# When anything moved on, it stages nothing: the newer build requests its own approval.
$ErrorActionPreference = 'Stop'
if ($env:GH_REPO -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw 'GH_REPO is required.' }
if ($SourceCommit -notmatch '^[a-f0-9]{40}$') { throw 'Invalid source commit.' }
if ($Package -notmatch '^\d+\.\d+\.\d+\.\d+(-beta)?$') { throw 'Invalid Bannerlord package.' }
if ($GameVersion -notmatch '^\d+\.\d+\.\d+(-beta)?$') { throw 'Invalid game version.' }
$repo = $env:GH_REPO
$tag = "pr-$PullRequestNumber-preview"

function Get-GhObject {
    param([string]$Endpoint, [switch]$AllowMissing)
    $output = & gh api $Endpoint 2>&1
    if ($LASTEXITCODE -ne 0) {
        if ($AllowMissing -and ($output -join "`n") -match 'HTTP 404') { return $null }
        throw "GitHub API request failed: $($output -join "`n")"
    }
    return ($output -join "`n" | ConvertFrom-Json)
}

function Skip([string]$Reason) {
    Write-Host "Not uploading to Nexus Mods: $Reason"
    if ($env:GITHUB_STEP_SUMMARY) { "Nexus Mods upload skipped: $Reason" >> $env:GITHUB_STEP_SUMMARY }
}

$pr = Get-GhObject "repos/$repo/pulls/$PullRequestNumber"
if ($pr.head.repo.full_name -ne $repo -or -not $pr.head.ref.StartsWith('codex/bannerlord-')) { throw 'Not a version-update PR from this repository.' }
if ($pr.state -ne 'open') { Skip "PR #$PullRequestNumber is closed."; return }
if ($pr.head.sha -ne $SourceCommit) { Skip "PR #$PullRequestNumber has newer commits than the approved build."; return }

$release = Get-GhObject "repos/$repo/releases/tags/$tag" -AllowMissing
$reference = Get-GhObject "repos/$repo/git/ref/tags/$tag" -AllowMissing
if (-not $release -or -not $release.prerelease -or $release.draft) { Skip "the $tag prerelease is not published."; return }
if (-not $reference -or $reference.object.sha -ne $SourceCommit) { Skip "the $tag prerelease no longer points at the approved build."; return }

$project = Get-GhObject "repos/$repo/contents/AgricultureEstate/AgricultureEstate.csproj?ref=$SourceCommit"
[xml]$xml = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($project.content))
$versionNode = $xml.SelectSingleNode('/Project/PropertyGroup/Version')
$modVersion = if ($versionNode) { $versionNode.InnerText.Trim() } else { '' }
if ($modVersion -notmatch '^\d+(\.\d+){1,3}$') { throw "Invalid mod version at ${SourceCommit}: '$modVersion'" }
$null = $GameVersion -match '^(\d+\.\d+\.\d+)(-beta)?$'
$version = "$($Matches[1]).$BuildNumber$($Matches[2])"

New-Item -ItemType Directory -Force $OutputDirectory | Out-Null
$zipName = "AgricultureEstate-$tag.zip"
& gh release download $tag --repo $repo --dir $OutputDirectory --clobber --pattern $zipName --pattern "$zipName.sha256"
if ($LASTEXITCODE -ne 0) { throw "Could not download the $tag assets." }
$zipPath = Join-Path $OutputDirectory $zipName
$actualHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$checksum = (Get-Content -LiteralPath "$zipPath.sha256" -Raw).Trim()
if ($checksum -ne "$actualHash  $zipName") { throw 'Preview checksum mismatch.' }

# Players see this name, so describe the contents instead of the PR.
$isCoop = $pr.head.ref.EndsWith('-coop')
$uploadName = if ($isCoop) { "AgricultureEstate-Coop-$version.zip" } else { "AgricultureEstate-$version.zip" }
$uploadPath = Join-Path $OutputDirectory $uploadName
Move-Item -LiteralPath $zipPath -Destination $uploadPath -Force
$displayName = if ($isCoop) { "Agriculture Estate Updated Coop preview $version" } else { "Agriculture Estate Updated $version" }
$description = "For Bannerlord $GameVersion. Mod $modVersion built against reference package $Package " +
    "(commit $($SourceCommit.Substring(0, 12))). Requires Harmony and MCM v5."
if ($isCoop) { $description = "Coop preview. $description" }

if ($env:GITHUB_OUTPUT) {
    "file=$uploadPath`nversion=$version`ndisplay_name=$displayName`ndescription=$description" >> $env:GITHUB_OUTPUT
}
Write-Host "Staged $uploadName (mod $modVersion) for Nexus Mods."
