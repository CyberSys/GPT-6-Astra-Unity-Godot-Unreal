function Resolve-ProjectGodot {
    param([string]$Godot = '')
    if ($Godot -and (Test-Path -LiteralPath $Godot -PathType Leaf)) { return (Resolve-Path -LiteralPath $Godot).Path }
    if ($env:GODOT_EXE -and (Test-Path -LiteralPath $env:GODOT_EXE -PathType Leaf)) { return $env:GODOT_EXE }
    foreach ($commandName in @('godot', 'godot4', 'godot.exe')) {
        $candidate = Get-Command $commandName -ErrorAction SilentlyContinue
        if ($candidate) { return $candidate.Source }
    }
    $searchRoots = @()
    $projectRoot = Split-Path -Parent $PSScriptRoot
    $projectDrive = [IO.Path]::GetPathRoot($projectRoot)
    foreach ($base in @($projectDrive, $env:ProgramFiles, [Environment]::GetEnvironmentVariable('ProgramFiles(x86)'), (Join-Path $env:USERPROFILE 'Downloads'))) {
        if ($base -and (Test-Path -LiteralPath $base)) {
            $searchRoots += Get-ChildItem -LiteralPath $base -Directory -Filter '*Godot*' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
            $direct = Get-ChildItem -LiteralPath $base -File -Filter '*Godot*.exe' -ErrorAction SilentlyContinue |
                Sort-Object @{Expression={$_.Name -match 'console'}; Descending=$true}, Name -Descending
            if ($direct) { return $direct[0].FullName }
        }
    }
    foreach ($folder in $searchRoots) {
        $candidate = Get-ChildItem -LiteralPath $folder -File -Filter '*Godot*.exe' -Recurse -Depth 2 -ErrorAction SilentlyContinue |
            Sort-Object @{Expression={$_.Name -match 'console'}; Descending=$true}, Name -Descending
        if ($candidate) { return $candidate[0].FullName }
    }
    throw 'Godot 4 was not found. Pass -Godot "C:\path\Godot.exe" or set GODOT_EXE.'
}
