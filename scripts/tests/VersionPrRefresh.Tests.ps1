# Offline tests for refreshing all open version PRs. No GitHub requests are made.
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$script = Join-Path $root 'scripts/Start-VersionPrRefresh.ps1'
$oldRepo = $env:GH_REPO
$oldSummary = $env:GITHUB_STEP_SUMMARY
$oldExitCode = $global:LASTEXITCODE
$env:GH_REPO = 'owner/mod'
$env:GITHUB_STEP_SUMMARY = $null
$global:RefreshState = @{ Numbers = @(); Fail = $false; Started = [Collections.Generic.List[string]]::new(); Query = $null }

function gh {
    $call = @($args)
    $state = $global:RefreshState
    $global:LASTEXITCODE = 0
    if ($call[0] -eq 'workflow') {
        if ($call[1] -ne 'run' -or $call[2] -ne 'bannerlord-check.yml' -or ($call -join ' ') -notmatch '--repo owner/mod --ref master -f pr_number=\d+$') {
            throw "Unexpected workflow command: $($call -join ' ')"
        }
        if ($state.Fail) { $global:LASTEXITCODE = 1; return 'HTTP 403' }
        $state.Started.Add($call[-1])
        return
    }
    if ($call[0] -ne 'api' -or $call -contains '--method') { throw "Unexpected gh command: $($call -join ' ')" }
    if ($call[1] -eq 'repos/owner/mod') { return 'master' }
    if ($call[1] -eq '--paginate' -and $call[2] -eq 'repos/owner/mod/pulls?state=open&per_page=100') {
        $state.Query = $call[4]
        return $state.Numbers
    }
    throw "Unexpected mock API request: $($call -join ' ')"
}

function Assert-True([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

try {
    $global:RefreshState.Numbers = @('23', '18', '20', '18')
    & $script -Workflow bannerlord-check.yml *> $null
    Assert-True (($global:RefreshState.Started -join ',') -eq 'pr_number=18,pr_number=20,pr_number=23') "Expected one run each for 18, 20, 23, got '$($global:RefreshState.Started -join ',')'."
    $query = $global:RefreshState.Query
    Assert-True ($query -match '\.head\.repo\.full_name == "owner/mod"') 'PRs from forks must be excluded.'
    Assert-True ($query -match '\.base\.ref == "master"') 'Only PRs into the default branch may be refreshed.'
    Assert-True ($query -match 'startswith\("codex/bannerlord-"\)') 'Only version PRs may be refreshed.'

    $global:RefreshState.Started.Clear()
    $global:RefreshState.Numbers = @()
    & $script -Workflow bannerlord-check.yml *> $null
    Assert-True ($global:RefreshState.Started.Count -eq 0) 'No runs should start without open version PRs.'

    $global:RefreshState.Numbers = @('18')
    $global:RefreshState.Fail = $true
    $failed = $false
    try { & $script -Workflow bannerlord-check.yml *> $null } catch { $failed = $true }
    Assert-True $failed 'A failed dispatch must fail the run.'

    $rejected = $false
    try { & $script -Workflow '../evil' *> $null } catch { $rejected = $true }
    Assert-True $rejected 'Workflow names must be plain file names.'

    Write-Host 'Version PR refresh tests passed.'
}
finally {
    Remove-Item function:gh -ErrorAction SilentlyContinue
    Remove-Variable RefreshState -Scope Global -ErrorAction SilentlyContinue
    $env:GH_REPO = $oldRepo
    $env:GITHUB_STEP_SUMMARY = $oldSummary
    $global:LASTEXITCODE = $oldExitCode
}
