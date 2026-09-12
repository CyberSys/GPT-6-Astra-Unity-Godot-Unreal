param([switch]$Game)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$engineRoot = & (Join-Path $PSScriptRoot 'FindUnrealEngine.ps1')
$projectFile = Join-Path $projectRoot 'Unreal_Minecraft.uproject'
$targetName = if ($Game) { 'Unreal_Minecraft' } else { 'Unreal_MinecraftEditor' }
& (Join-Path $engineRoot 'Engine/Build/BatchFiles/Build.bat') $targetName Win64 Development "-Project=$projectFile" -WaitMutex -NoHotReloadFromIDE
if ($LASTEXITCODE -ne 0) { throw "Unreal build failed ($LASTEXITCODE)." }
