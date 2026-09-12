$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$engineRoot = & (Join-Path $PSScriptRoot 'FindUnrealEngine.ps1')
& (Join-Path $engineRoot 'Engine/Binaries/Win64/UnrealEditor-Cmd.exe') (Join-Path $projectRoot 'Unreal_Minecraft.uproject') -run=pythonscript "-script=$(Join-Path $PSScriptRoot 'generate_assets.py')" -unattended -nosplash "-abslog=$(Join-Path $projectRoot 'Saved/Logs/AstraAssets.log')"
if ($LASTEXITCODE -ne 0) { throw "Asset generation failed ($LASTEXITCODE)." }
