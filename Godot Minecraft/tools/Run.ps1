[CmdletBinding()]
param([string]$Godot = '', [switch]$Editor)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Common.ps1')
$projectRoot = Split-Path -Parent $PSScriptRoot
$engine = Resolve-ProjectGodot -Godot $Godot
$arguments = @('--path', $projectRoot)
if ($Editor) { $arguments += '--editor' }
Write-Host "Starting $engine"
& $engine @arguments
exit $LASTEXITCODE
