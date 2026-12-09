# Starts one refresh run of the calling workflow (`pr_number` input) for every open version-update
# PR, so each PR is refreshed, built and previewed exactly as if it had been started by hand.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_.-]+\.ya?ml$')][string]$Workflow
)
$ErrorActionPreference = 'Stop'
if ($env:GH_REPO -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw 'GH_REPO is required.' }
$repo = $env:GH_REPO

function Invoke-Gh {
    param([Parameter(Mandatory)][string[]]$Arguments)
    $output = & gh @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "GitHub command failed: $($output -join "`n")" }
    return $output
}

$defaultBranch = (Invoke-Gh -Arguments @('api', "repos/$repo", '--jq', '.default_branch')) -join ''
$query = '.[] | select(.head.repo.full_name == "' + $repo + '" and .base.ref == "' + $defaultBranch +
    '" and (.head.ref | startswith("codex/bannerlord-"))) | .number'
$numbers = @(Invoke-Gh -Arguments @('api', '--paginate', "repos/$repo/pulls?state=open&per_page=100", '--jq', $query) |
    ForEach-Object { [int]$_ } | Sort-Object -Unique)

if (-not $numbers.Count) {
    Write-Host 'No open version PRs to refresh.'
    if ($env:GITHUB_STEP_SUMMARY) { 'No open version PRs to refresh.' >> $env:GITHUB_STEP_SUMMARY }
    return
}

foreach ($number in $numbers) {
    Invoke-Gh -Arguments @('workflow', 'run', $Workflow, '--repo', $repo, '--ref', $defaultBranch,
        '-f', "pr_number=$number") | Out-Null
    Write-Host "Started a refresh of PR #$number."
}
if ($env:GITHUB_STEP_SUMMARY) {
    "Started a refresh run for: $(($numbers | ForEach-Object { "#$_" }) -join ', ')." >> $env:GITHUB_STEP_SUMMARY
}
