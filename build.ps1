#requires -Version 5.1
<#
    Build ChartShelf and deploy it into the game's Mods folder.

    Usage:
        .\build.ps1               build + deploy
        .\build.ps1 -NoDeploy     build only
#>
param(
    [string]$GameDir = 'D:\SteamLibrary\steamapps\common\A Dance of Fire and Ice',
    [switch]$NoDeploy
)

$ErrorActionPreference = 'Stop'
$root    = $PSScriptRoot
$project = Join-Path $root 'src\ChartManager\ChartManager.csproj'
$modDir  = Join-Path $GameDir 'Mods\ChartShelf'

Write-Host "==> Build $project"
dotnet build $project -c Release "-p:GameDir=$GameDir" --nologo
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE)" }

if ($NoDeploy) { Write-Host '==> Deploy skipped'; exit 0 }

$outDll = Join-Path $root 'src\ChartManager\bin\Release\ChartShelf.dll'
if (-not (Test-Path $outDll)) { throw "Output DLL not found: $outDll" }

Write-Host "==> Deploy to $modDir"
New-Item -ItemType Directory -Path $modDir -Force | Out-Null
Copy-Item $outDll (Join-Path $modDir 'ChartShelf.dll') -Force
Copy-Item (Join-Path $root 'src\ChartManager\Info.json') (Join-Path $modDir 'Info.json') -Force

Write-Host '==> Done'
Get-ChildItem $modDir | Select-Object Name, Length
