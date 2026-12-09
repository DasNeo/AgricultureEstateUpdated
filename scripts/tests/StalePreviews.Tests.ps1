# Offline tests for the closed-PR preview sweep. No GitHub requests are made.
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$script = Join-Path $root 'scripts/Find-StalePreviews.ps1'
$fixture = Join-Path $root "artifacts/stale-preview-tests-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force $fixture | Out-Null
$oldRepo = $env:GH_REPO
$oldOutput = $env:GITHUB_OUTPUT
$oldSummary = $env:GITHUB_STEP_SUMMARY
$oldExitCode = $global:LASTEXITCODE
$env:GH_REPO = 'owner/mod'
$global:StalePreviewState = @{ Refs = @(); States = @{}; Fail = $false }

function gh {
    $call = @($args)
    $state = $global:StalePreviewState
    $global:LASTEXITCODE = 0
    if ($call[0] -ne 'api') { throw "Unexpected gh command: $($call -join ' ')" }
    if ($call -contains '--method') { throw 'The sweep must not modify GitHub.' }
    if ($call[1] -eq '--paginate' -and $call[2] -eq 'repos/owner/mod/git/matching-refs/tags/pr-') {
        if ($state.Fail) { $global:LASTEXITCODE = 1; return 'HTTP 500' }
        return $state.Refs
    }
    if ($call[1] -match '^repos/owner/mod/pulls/(\d+)$') { return $state.States[[int]$Matches[1]] }
    throw "Unexpected mock API request: $($call -join ' ')"
}

function Assert-True([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function Invoke-Sweep {
    $env:GITHUB_OUTPUT = Join-Path $fixture "output-$([guid]::NewGuid().ToString('N')).txt"
    $env:GITHUB_STEP_SUMMARY = Join-Path $fixture summary.md
    & $script *> $null
    return (Get-Content $env:GITHUB_OUTPUT -Raw).Trim()
}

try {
    $global:StalePreviewState.Refs = @(
        'refs/tags/pr-18-preview', 'refs/tags/pr-23-preview', 'refs/tags/pr-7-preview',
        'refs/tags/pr-23-preview',           # duplicates are ignored
        'refs/tags/pr-preview-notes',        # unrelated tags are ignored
        'refs/tags/pr-05-preview', 'refs/tags/pr-9-preview-old')
    $global:StalePreviewState.States = @{ 18 = 'open'; 23 = 'closed'; 7 = 'closed' }
    $output = Invoke-Sweep
    Assert-True ($output -eq 'numbers=[7,23]') "Expected closed PRs 7 and 23, got '$output'."

    $global:StalePreviewState.Refs = @('refs/tags/pr-18-preview')
    $output = Invoke-Sweep
    Assert-True ($output -eq 'numbers=[]') "An open PR's preview must be kept, got '$output'."

    $global:StalePreviewState.Refs = @()
    $output = Invoke-Sweep
    Assert-True ($output -eq 'numbers=[]') "No previews should give an empty list, got '$output'."

    $global:StalePreviewState.Fail = $true
    $failed = $false
    try { Invoke-Sweep | Out-Null } catch { $failed = $true }
    Assert-True $failed 'A failed GitHub request must fail the sweep.'

    Write-Host 'Stale preview sweep tests passed.'
}
finally {
    Remove-Item function:gh -ErrorAction SilentlyContinue
    Remove-Variable StalePreviewState -Scope Global -ErrorAction SilentlyContinue
    $env:GH_REPO = $oldRepo
    $env:GITHUB_OUTPUT = $oldOutput
    $env:GITHUB_STEP_SUMMARY = $oldSummary
    $global:LASTEXITCODE = $oldExitCode
    Remove-Item -Recurse -Force $fixture -ErrorAction SilentlyContinue
}
