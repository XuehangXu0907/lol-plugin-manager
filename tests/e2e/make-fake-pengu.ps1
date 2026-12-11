# Builds a fake Pengu Loader folder tree for the end-to-end smoke test.
# Refuses the real install (D:\Pengu Loader) and, unless -Force is given, anything outside E:\tmp.
param(
    [Parameter(Mandatory = $true)][string]$Root,
    [switch]$NoPlugins,   # skip room-shuffle, dev-link and the release files (phase 2 start state)
    # The built exe, also served as the fake app release (LobbyBuddy-<its version>.exe). Never started from there.
    [string]$AppExe,
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 leaves $PSScriptRoot empty in parameter defaults, so the default is set here.
if (-not $AppExe) { $AppExe = Join-Path $PSScriptRoot '..\..\src\PluginManager\bin\Release\net48\Leagueforge.exe' }

$full = [System.IO.Path]::GetFullPath($Root).TrimEnd('\')
$real = 'D:\Pengu Loader'
$cmp = [System.StringComparison]::OrdinalIgnoreCase
if ($full.Equals($real, $cmp) -or $full.StartsWith($real + '\', $cmp)) {
    throw "Refusing to use '$full': it is the real Pengu Loader folder."
}
if (-not $Force -and -not $full.StartsWith('E:\tmp\', $cmp)) {
    throw "Refusing '$full': not under E:\tmp (use -Force to override)."
}

function Write-Text($path, $text) {
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [System.IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

$pengu = Join-Path $full 'pengu'

# Reset any plugins left by an earlier run, so reruns on the same Root start clean.
# Junctions are removed first with rmdir (never Remove-Item -Recurse through a junction in PowerShell 5.1).
$oldPlugins = Join-Path $pengu 'plugins'
if (Test-Path -LiteralPath $oldPlugins) {
    foreach ($child in (Get-ChildItem -LiteralPath $oldPlugins -Force)) {
        if ($child.Attributes -band [System.IO.FileAttributes]::ReparsePoint) { cmd /c rmdir "`"$($child.FullName)`"" | Out-Null }
    }
    Remove-Item -LiteralPath $oldPlugins -Recurse -Force
}
New-Item -ItemType Directory -Force $pengu | Out-Null
Write-Text (Join-Path $pengu 'core.dll') ''
Write-Text (Join-Path $pengu 'Pengu Loader.exe') ''
Write-Text (Join-Path $pengu 'version') '1.1.6+test'

# Same form as the real plugins (Lobby Buddy: export const VERSION = '1.3.2'), so the app's version read is exercised.
if (-not $NoPlugins) {
    Write-Text (Join-Path $pengu 'plugins\room-shuffle\index.js') "export const VERSION = '1.3.0';`n"
    Write-Text (Join-Path $full 'dev\index.js') "export const VERSION = 'dev';`n"
    $link = Join-Path $pengu 'plugins\dev-link'
    if (-not (Test-Path $link)) {
        New-Item -ItemType Junction -Path $link -Target (Join-Path $full 'dev') | Out-Null
    }

    $stage = Join-Path $full 'zipstage'
    Write-Text (Join-Path $stage 'lobby-buddy\index.js') "export const VERSION = '1.4.0';`n"
    $releases = Join-Path $full 'releases'
    New-Item -ItemType Directory -Force $releases | Out-Null
    $zip = Join-Path $releases 'lobby-buddy-v1.4.0.zip'
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
    Remove-Item $stage -Recurse -Force

    # The app release: a copy of the built exe, named with its own version so the installed copy reads as current.
    $exe = (Resolve-Path -LiteralPath $AppExe).Path
    $appVersion = ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -split '\+')[0]
    Get-ChildItem -LiteralPath $releases -Filter 'LobbyBuddy-*.exe' | Remove-Item -Force
    Copy-Item -LiteralPath $exe -Destination (Join-Path $releases "LobbyBuddy-$appVersion.exe")
} else {
    New-Item -ItemType Directory -Force (Join-Path $pengu 'plugins') | Out-Null
}
Write-Host "Fake Pengu folder ready: $pengu"
