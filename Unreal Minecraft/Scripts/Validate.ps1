param([switch]$Packaged)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$engineRoot = & (Join-Path $PSScriptRoot 'FindUnrealEngine.ps1')
$report = Join-Path $projectRoot 'Saved/AstraValidation.txt'
$exe = Join-Path $engineRoot 'Engine/Binaries/Win64/UnrealEditor-Cmd.exe'
$arguments = '"' + (Join-Path $projectRoot 'Unreal_Minecraft.uproject') + '" /Game/AstraMinecraft/Maps/AstraWorld -game'
$log = Join-Path $projectRoot 'Saved/Logs/AstraValidation.log'
if ($Packaged) {
    $exe = Join-Path $projectRoot 'Builds/Windows/Unreal_Minecraft/Binaries/Win64/Unreal_Minecraft.exe'
    $report = Join-Path $projectRoot 'Builds/Windows/Unreal_Minecraft/Saved/AstraValidation.txt'
    $arguments = ''
    $log = Join-Path $projectRoot 'Saved/Logs/AstraPackagedValidation.log'
}
New-Item -ItemType Directory -Force -Path (Split-Path $report -Parent),(Split-Path $log -Parent) | Out-Null
Set-Content -LiteralPath $report -Value ''
$arguments += ' -AstraTest -NullRHI -unattended -nosplash -nosound -abslog="' + $log + '"'
$process = Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $projectRoot -WindowStyle Hidden -PassThru -Wait
$result = Get-Content -LiteralPath $report -Raw
Write-Output $result
if ($process.ExitCode -ne 0 -or $result -notmatch 'RESULT: [1-9][0-9]* checks, 0 failures' -or $result -match '(?m)^FAIL') {
    throw "Runtime validation did not pass. Engine exit: $($process.ExitCode). Inspect $report and $log."
}
