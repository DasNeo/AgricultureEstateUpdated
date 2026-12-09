# Finds PR previews (tags pr-<n>-preview, with or without their prerelease) whose PR is no longer
# open, and writes their PR numbers as a JSON array to the `numbers` step output. Read-only: the
# cleanup itself is Manage-Prerelease.ps1 -Cleanup, run once per number.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if ($env:GH_REPO -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw 'GH_REPO is required.' }
$repo = $env:GH_REPO

function Invoke-GhApi {
    param([Parameter(Mandatory)][string[]]$Arguments)
    $output = & gh api @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "GitHub API request failed: $($output -join "`n")" }
    return $output
}

$refs = @(Invoke-GhApi -Arguments @('--paginate', "repos/$repo/git/matching-refs/tags/pr-", '--jq', '.[].ref'))
$numbers = @($refs | ForEach-Object {
        if ([string]$_ -match '^refs/tags/pr-([1-9][0-9]{0,9})-preview$') { [int]$Matches[1] }
    } | Sort-Object -Unique)

$stale = [Collections.Generic.List[int]]::new()
foreach ($number in $numbers) {
    $state = (Invoke-GhApi -Arguments @("repos/$repo/pulls/$number", '--jq', '.state')) -join ''
    if ($state -ne 'open') { $stale.Add($number) }
    Write-Host "PR #${number}: $state"
}

$json = ConvertTo-Json -InputObject @($stale) -Compress
Write-Host "Previews to remove: $json"
if ($env:GITHUB_OUTPUT) { "numbers=$json" >> $env:GITHUB_OUTPUT }
if ($env:GITHUB_STEP_SUMMARY) {
    $line = if ($stale.Count) { "Removing previews of closed PRs: " + (($stale | ForEach-Object { "#$_" }) -join ', ') }
            else { 'No previews of closed PRs.' }
    $line >> $env:GITHUB_STEP_SUMMARY
}
