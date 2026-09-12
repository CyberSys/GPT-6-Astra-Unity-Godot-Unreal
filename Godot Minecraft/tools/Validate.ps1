[CmdletBinding()]
param([string]$Godot = '', [switch]$SkipRuntime)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Common.ps1')
$projectRoot = Split-Path -Parent $PSScriptRoot
$engine = Resolve-ProjectGodot -Godot $Godot
$logFolder = Join-Path $projectRoot '.astra-run'
New-Item -ItemType Directory -Path $logFolder -Force | Out-Null
function Invoke-ValidationPass {
    param([string]$Name, [string[]]$EngineArguments)
    Write-Host "Validating: $Name"
    $log = Join-Path $logFolder ("validate-" + $Name + ".log")
    & $engine @EngineArguments 2>&1 | Tee-Object -FilePath $log
    $result = $LASTEXITCODE
    if ($result -ne 0 -or (Select-String -LiteralPath $log -Pattern 'SCRIPT ERROR|Parse Error|^ERROR:|VALIDATION FAIL|ASSERTION FAILED' -Quiet)) {
        throw "Validation failed: $Name. See $log"
    }
}
Invoke-ValidationPass -Name 'import' -EngineArguments @('--headless','--editor','--path',$projectRoot,'--quit')
foreach ($script in @('game/tools/generate_assets.gd','game/tools/test_registry.gd','game/world/test_world.gd','game/world/test_foliage.gd','game/entities/test_entities.gd')) {
    if (Test-Path -LiteralPath (Join-Path $projectRoot $script)) {
        Invoke-ValidationPass -Name ([IO.Path]::GetFileNameWithoutExtension($script)) -EngineArguments @('--headless','--path',$projectRoot,'--script',("res://" + $script))
    }
}
if (-not $SkipRuntime) {
    Invoke-ValidationPass -Name 'integration' -EngineArguments @('--headless','--path',$projectRoot,'--','--self-test')
    Invoke-ValidationPass -Name 'progression' -EngineArguments @('--headless','--path',$projectRoot,'--','--progression-test')
    Invoke-ValidationPass -Name 'startup' -EngineArguments @('--headless','--path',$projectRoot,'--','--smoke-test')
}
Write-Host 'All requested Godot validation passes succeeded.'
