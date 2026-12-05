# Builds GwfMoneyOverride.dll against a local install of the game.
#
# Usage:
#   .\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\Gamble With Your Friends"

param(
    [Parameter(Mandatory = $true)]
    [string]$GameDir,

    [string]$OutFile
)

$ErrorActionPreference = 'Stop'

$gameExe = Join-Path $GameDir 'Gamble With Your Friends.exe'
if (-not (Test-Path $gameExe)) {
    throw "Game not found at '$GameDir' (expected Gamble With Your Friends.exe)."
}

$managed = Join-Path $GameDir 'Gamble With Your Friends_Data\Managed'
$core    = Join-Path $GameDir 'BepInEx\core'

if (-not (Test-Path (Join-Path $core 'BepInEx.dll'))) {
    throw "BepInEx.dll not found in '$core'. Install BepInEx 5 x64 into the game folder first."
}

if (-not $OutFile) {
    $OutFile = Join-Path $PSScriptRoot 'GwfMoneyOverride.dll'
}

$references = @(
    (Join-Path $managed 'netstandard.dll'),
    (Join-Path $managed 'mscorlib.dll'),
    (Join-Path $managed 'System.Runtime.dll'),
    (Join-Path $managed 'UnityEngine.CoreModule.dll'),
    (Join-Path $managed 'UnityEngine.InputLegacyModule.dll'),
    (Join-Path $managed 'UnityEngine.dll'),
    (Join-Path $core 'BepInEx.dll')
)

foreach ($reference in $references) {
    if (-not (Test-Path $reference)) {
        throw "Missing reference assembly: $reference"
    }
}

$netFxCsc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $netFxCsc)) {
    throw "csc.exe not found. Install .NET Framework 4.x, or use 'dotnet build' instead."
}

$arguments = @('/target:library', "/out:$OutFile", '/nologo', '/nostdlib+', '/nowarn:0618', '/optimize+')
$arguments += $references | ForEach-Object { "/r:$_" }
$arguments += (Join-Path $PSScriptRoot 'src\MoneyOverridePlugin.cs')

& $netFxCsc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed (exit code $LASTEXITCODE)."
}

Write-Host "Built: $OutFile"
Write-Host "Copy it to: $core\..\plugins\"
