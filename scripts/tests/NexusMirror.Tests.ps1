# Offline tests for the Nexus Mods mirror. No GitHub or Nexus Mods requests are made.
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$fixture = Join-Path $root "artifacts/nexus-tests-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force $fixture | Out-Null
$resolver = Join-Path $root 'scripts/Resolve-NexusTarget.ps1'
$stager = Join-Path $root 'scripts/Get-NexusUpload.ps1'
$oldRepo = $env:GH_REPO
$oldOutput = $env:GITHUB_OUTPUT
$oldSummary = $env:GITHUB_STEP_SUMMARY
$oldExitCode = $global:LASTEXITCODE

function Assert-True([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function Assert-Throws([scriptblock]$Action, [string]$Message) {
    $threw = $false
    try { & $Action | Out-Null } catch { $threw = $true }
    Assert-True $threw $Message
}
function New-Config([string]$Json) {
    $path = Join-Path $fixture "config-$([guid]::NewGuid().ToString('N')).json"
    $Json | Set-Content -Encoding utf8 $path
    return $path
}

try {
    $env:GITHUB_OUTPUT = $null
    $env:GITHUB_STEP_SUMMARY = $null

    # --- Resolve-NexusTarget ---
    $branch = 'codex/bannerlord-test'
    $config = New-Config '{"files":{"1.3.15":{"file_id":111,"update_mod_version":true},"1.5.4-beta":{"file_id":222,"category":"optional"},"1.2.12.99":{"file_id":333}}}'
    $stable = & $resolver -ConfigPath $config -Package '1.3.15.123456' -HeadRef $branch
    Assert-True ($stable.file_id -eq 111 -and $stable.category -eq 'main' -and $stable.update_mod_version -eq 'true' -and $stable.game_version -eq '1.3.15') 'Stable game version should map by x.y.z with defaults.'
    $beta = & $resolver -ConfigPath $config -Package '1.5.4.123627-beta' -HeadRef $branch
    Assert-True ($beta.file_id -eq 222 -and $beta.category -eq 'optional' -and $beta.update_mod_version -eq 'false') 'Beta game version should map separately.'
    $stableOfBeta = & $resolver -ConfigPath $config -Package '1.5.4.123627' -HeadRef $branch
    Assert-True ($null -eq $stableOfBeta.file_id) 'A stable package must not use the beta mapping.'
    $exact = & $resolver -ConfigPath $config -Package '1.2.12.99' -HeadRef $branch
    Assert-True ($exact.file_id -eq 333) 'An exact package key should map.'
    $unmapped = & $resolver -ConfigPath (New-Config '{"files":{}}') -Package '1.4.8.119303' -HeadRef $branch
    Assert-True ($null -eq $unmapped.file_id -and $unmapped.game_version -eq '1.4.8') 'Unmapped versions should resolve to no file.'
    Assert-Throws { & $resolver -ConfigPath $config -Package '1.3.15' -HeadRef $branch } 'Malformed packages should be rejected.'
    Assert-Throws { & $resolver -ConfigPath (New-Config '{"files":{"1.3.15":{"file_id":0}}}') -Package '1.3.15.1' -HeadRef $branch } 'Invalid file IDs should be rejected.'
    Assert-Throws { & $resolver -ConfigPath (New-Config '{"files":{"1.3.15":{"file_id":1,"category":"main; x"}}}') -Package '1.3.15.1' -HeadRef $branch } 'Invalid categories should be rejected.'
    Assert-Throws { & $resolver -ConfigPath (New-Config '{"files":{"1.3.15":{"file_id":1,"update_mod_version":"yes"}}}') -Package '1.3.15.1' -HeadRef $branch } 'Non-boolean update_mod_version should be rejected.'
    $coopConfig = New-Config '{"files":{"1.5.7":{"file_id":111}},"coop_files":{"1.5.7":{"file_id":444}}}'
    Assert-True ((& $resolver -ConfigPath $coopConfig -Package '1.5.7.1' -HeadRef 'codex/bannerlord-1.5.7.1-coop').file_id -eq 444) 'A Coop preview should use its own file.'
    Assert-True ((& $resolver -ConfigPath $coopConfig -Package '1.5.7.1' -HeadRef 'codex/bannerlord-1.5.7.1-9-1').file_id -eq 111) 'A normal version should not use the Coop file.'
    Assert-True ($null -eq (& $resolver -ConfigPath $config -Package '1.3.15.1' -HeadRef 'codex/bannerlord-1.3.15.1-coop').file_id) 'An unmapped Coop preview must not use the normal file.'
    Assert-True ($null -eq (& $resolver -ConfigPath (Join-Path $root '.github/nexus-files.json') -Package '1.0.0.1' -HeadRef $branch).file_id) 'The committed mapping should parse.'

    # --- Get-NexusUpload ---
    $env:GH_REPO = 'owner/mod'
    $source = 'b' * 40
    $assets = Join-Path $fixture assets
    New-Item -ItemType Directory -Force $assets | Out-Null
    $zipName = 'AgricultureEstate-pr-18-preview.zip'
    [IO.File]::WriteAllBytes((Join-Path $assets $zipName), [byte[]](1, 2, 3))
    $hash = (Get-FileHash (Join-Path $assets $zipName) -Algorithm SHA256).Hash.ToLowerInvariant()
    $global:NexusTestGame = '1.3.15'
    $global:NexusTestState = @{ State = 'open'; Head = $source; TagSha = $source; Release = $true; Version = '1.4.7.2'; Ref = 'codex/bannerlord-test'; Checksum = "$hash  $zipName" }

    function gh {
        $call = @($args)
        $state = $global:NexusTestState
        $global:LASTEXITCODE = 0
        if ($call[0] -eq 'release' -and $call[1] -eq 'download') {
            $dir = $call[$call.IndexOf('--dir') + 1]
            Copy-Item (Join-Path $assets $zipName) $dir
            $state.Checksum | Set-Content -Encoding ascii (Join-Path $dir "$zipName.sha256")
            return
        }
        switch -Regex ($call[1]) {
            '/pulls/18$' { return (@{ state = $state.State; head = @{ sha = $state.Head; ref = $state.Ref; repo = @{ full_name = 'owner/mod' } } } | ConvertTo-Json -Depth 4) }
            '/releases/tags/pr-18-preview$' {
                if ($state.Release) { return '{"prerelease":true,"draft":false}' }
                $global:LASTEXITCODE = 1; return 'HTTP 404'
            }
            '/git/ref/tags/pr-18-preview$' { return (@{ object = @{ sha = $state.TagSha } } | ConvertTo-Json) }
            '/contents/AgricultureEstate/AgricultureEstate.csproj' {
                $xml = "<Project><PropertyGroup><Version>$($state.Version)</Version></PropertyGroup></Project>"
                return (@{ content = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($xml)) } | ConvertTo-Json)
            }
            default { throw "Unexpected mock request: $($call -join ' ')" }
        }
    }

    function Invoke-Stager {
        $out = Join-Path $fixture "out-$([guid]::NewGuid().ToString('N'))"
        $env:GITHUB_OUTPUT = Join-Path $fixture "output-$([guid]::NewGuid().ToString('N')).txt"
        & $stager -PullRequestNumber 18 -SourceCommit $source -Package '1.3.15.123456' -GameVersion $global:NexusTestGame -BuildNumber 42 -OutputDirectory $out | Out-Null
        $outputs = @{}
        if (Test-Path $env:GITHUB_OUTPUT) {
            foreach ($line in Get-Content $env:GITHUB_OUTPUT) { $name, $value = $line -split '=', 2; $outputs[$name] = $value }
        }
        $env:GITHUB_OUTPUT = $null
        return $outputs
    }

    $staged = Invoke-Stager
    Assert-True ($staged.version -eq '1.3.15.42') 'The Nexus version should be <game version>.<build>.'
    Assert-True ($staged.file -like '*AgricultureEstate-1.3.15.42.zip' -and (Test-Path $staged.file)) 'The ZIP should be staged under its Nexus version.'
    Assert-True ($staged.display_name -eq 'Agriculture Estate Updated 1.3.15.42') 'Display name should carry the Nexus version.'
    Assert-True ($staged.description -match 'Mod 1\.4\.7\.2 ' -and $staged.description.Length -le 255) 'Description should name the mod version and fit the Nexus limit.'
    $global:NexusTestGame = '1.5.5-beta'
    $beta = Invoke-Stager
    Assert-True ($beta.version -eq '1.5.5.42-beta' -and $beta.display_name -eq 'Agriculture Estate Updated 1.5.5.42-beta') 'Beta game versions should keep the beta suffix.'
    $global:NexusTestGame = '1.3.15'

    $global:NexusTestState.Ref = 'codex/bannerlord-1.3.15-coop'
    $coop = Invoke-Stager
    Assert-True ($coop.file -like '*AgricultureEstate-Coop-1.3.15.42.zip' -and $coop.display_name -match 'Coop' -and $coop.description -match '^Coop preview' -and $coop.description.Length -le 255) 'Coop uploads should be named as such.'
    $global:NexusTestState.Ref = 'codex/bannerlord-test'

    $global:NexusTestState.State = 'closed'
    Assert-True ((Invoke-Stager).Count -eq 0) 'A closed PR should not be uploaded.'
    $global:NexusTestState.State = 'open'
    $global:NexusTestState.Head = 'c' * 40
    Assert-True ((Invoke-Stager).Count -eq 0) 'A PR with newer commits should not be uploaded.'
    $global:NexusTestState.Head = $source
    $global:NexusTestState.TagSha = 'c' * 40
    Assert-True ((Invoke-Stager).Count -eq 0) 'A preview that moved on should not be uploaded.'
    $global:NexusTestState.TagSha = $source
    $global:NexusTestState.Release = $false
    Assert-True ((Invoke-Stager).Count -eq 0) 'A missing preview should not be uploaded.'
    $global:NexusTestState.Release = $true
    $global:NexusTestState.Checksum = "$('0' * 64)  $zipName"
    Assert-Throws { Invoke-Stager } 'A checksum mismatch should fail.'
    $global:NexusTestState.Checksum = "$hash  $zipName"
    $global:NexusTestState.Version = '1.4.7.2; rm'
    Assert-Throws { Invoke-Stager } 'A malformed mod version should fail.'

    Write-Host 'Nexus mirror tests passed.'
} finally {
    Remove-Item function:gh -ErrorAction SilentlyContinue
    $env:GH_REPO = $oldRepo
    $env:GITHUB_OUTPUT = $oldOutput
    $env:GITHUB_STEP_SUMMARY = $oldSummary
    $global:LASTEXITCODE = $oldExitCode
    Remove-Item -Recurse -Force $fixture -ErrorAction SilentlyContinue
}
