[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ConfigPath,
    [Parameter(Mandatory)][string]$Package
)
# Maps a Bannerlord reference package (e.g. 1.3.15.123456 or 1.5.4.123627-beta) to the Nexus Mods
# file that mirrors its version PR. The mapping lives on the default branch, never on a PR branch.
# An unmapped game version is not an error: the mirror is simply skipped for it.
$ErrorActionPreference = 'Stop'
if ($Package -notmatch '^(\d+\.\d+\.\d+)\.\d+(-beta)?$') { throw "Invalid Bannerlord package: $Package" }
$gameVersion = "$($Matches[1])$($Matches[2])"

$config = Get-Content -LiteralPath $ConfigPath -Raw | ConvertFrom-Json
$files = $config.files
$entry = $null
$key = $null
if ($files) {
    foreach ($candidate in @($Package, $gameVersion)) {
        $property = $files.PSObject.Properties[$candidate]
        if ($property) { $entry = $property.Value; $key = $candidate; break }
    }
}

$result = [ordered]@{ game_version = $gameVersion }
if (-not $entry) {
    Write-Host "No Nexus Mods file is mapped for Bannerlord $gameVersion; skipping the mirror."
} else {
    $fileId = 0L
    if (-not [long]::TryParse([string]$entry.file_id, [ref]$fileId) -or $fileId -lt 1) { throw "Invalid file_id for '$key'." }
    $category = if ($entry.category) { [string]$entry.category } else { 'main' }
    if ($category -notmatch '^[a-z_]+$') { throw "Invalid category for '$key'." }
    $updateModVersion = $false
    if ($null -ne $entry.update_mod_version) {
        if ($entry.update_mod_version -isnot [bool]) { throw "update_mod_version for '$key' must be true or false." }
        $updateModVersion = $entry.update_mod_version
    }
    $result.file_id = $fileId
    $result.category = $category
    $result.update_mod_version = $updateModVersion.ToString().ToLowerInvariant()
    Write-Host "Bannerlord $gameVersion mirrors to Nexus Mods file $fileId ($category)."
}

if ($env:GITHUB_OUTPUT) {
    foreach ($name in $result.Keys) { "$name=$($result[$name])" >> $env:GITHUB_OUTPUT }
}
[pscustomobject]$result
