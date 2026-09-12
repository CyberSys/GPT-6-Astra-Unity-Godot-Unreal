param([ValidateRange(1,6)][int]$Scene=1,[switch]$Packaged)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$engineRoot = & (Join-Path $PSScriptRoot 'FindUnrealEngine.ps1')
$exe = Join-Path $engineRoot 'Engine/Binaries/Win64/UnrealEditor-Cmd.exe'
$arguments = '"' + (Join-Path $projectRoot 'Unreal_Minecraft.uproject') + '" /Game/AstraMinecraft/Maps/AstraWorld -game'
$prefix = 'Astra'
if ($Packaged) {
    $exe = Join-Path $projectRoot 'Builds/Windows/Unreal_Minecraft.exe'
    $arguments = ''
    $prefix = 'AstraPackaged'
}
$log = Join-Path $projectRoot "Saved/Logs/${prefix}Capture${Scene}.log"
$arguments += " -AstraFresh -AstraCapture=$Scene -RenderOffscreen -windowed -ForceRes -ResX=1600 -ResY=900 -unattended -nosplash -nosound"
$arguments += ' -abslog="' + $log + '"'
$process = Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $projectRoot -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0) { throw "Scene capture failed. Exit: $($process.ExitCode). Log: $log" }
Write-Output "Capture complete. Log: $log"
