param([Parameter(ValueFromRemainingArguments = $true)][string[]]$ExtraArgs)
$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path $PSScriptRoot -Parent
$projectFile = Join-Path $projectRoot 'Unreal_Minecraft.uproject'
$engineRoot = & (Join-Path $PSScriptRoot 'FindUnrealEngine.ps1')

& (Join-Path $PSScriptRoot 'Build.ps1')
if ($LASTEXITCODE -ne 0) { throw "Editor module build failed ($LASTEXITCODE)." }

$editor = Join-Path $engineRoot 'Engine/Binaries/Win64/UnrealEditor.exe'
$arguments = @(
    "`"$projectFile`"",
    '/Game/AstraMinecraft/Maps/AstraWorld',
    '-game', '-windowed', '-ForceRes', '-ResX=1600', '-ResY=900'
) + $ExtraArgs

Start-Process -FilePath $editor -ArgumentList $arguments -WorkingDirectory $projectRoot
