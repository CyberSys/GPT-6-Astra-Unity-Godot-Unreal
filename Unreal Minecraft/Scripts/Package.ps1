$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$engineRoot = & (Join-Path $PSScriptRoot 'FindUnrealEngine.ps1')
& (Join-Path $engineRoot 'Engine/Build/BatchFiles/RunUAT.bat') BuildCookRun "-project=$(Join-Path $projectRoot 'Unreal_Minecraft.uproject')" -noP4 -platform=Win64 -clientconfig=Development -build -cook -map=/Game/AstraMinecraft/Maps/AstraWorld -stage -pak -archive "-archivedirectory=$(Join-Path $projectRoot 'Builds/Windows')" -utf8output
if ($LASTEXITCODE -ne 0) { throw "Packaging failed ($LASTEXITCODE)." }
