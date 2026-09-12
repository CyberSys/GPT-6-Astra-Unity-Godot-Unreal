[CmdletBinding()]
param([string]$Godot = '')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Common.ps1')
$projectRoot = Split-Path -Parent $PSScriptRoot
$engine = Resolve-ProjectGodot -Godot $Godot
& $engine --headless --path $projectRoot --script res://game/tools/generate_assets.gd
exit $LASTEXITCODE
