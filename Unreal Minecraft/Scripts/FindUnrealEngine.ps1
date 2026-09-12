$ErrorActionPreference = 'Stop'

function Test-Unreal58([string]$Candidate) {
    if (-not $Candidate) { return $false }
    $versionFile = Join-Path $Candidate 'Engine/Build/Build.version'
    if (-not (Test-Path -LiteralPath $versionFile)) { return $false }
    try {
        $version = Get-Content -LiteralPath $versionFile -Raw | ConvertFrom-Json
        return $version.MajorVersion -eq 5 -and $version.MinorVersion -eq 8
    } catch {
        return $false
    }
}

$candidates = [System.Collections.Generic.List[string]]::new()
if ($env:UE_ROOT) { $candidates.Add($env:UE_ROOT) }

$launcherKey = 'HKLM:\SOFTWARE\EpicGames\Unreal Engine\5.8'
if (Test-Path $launcherKey) {
    $install = (Get-ItemProperty -Path $launcherKey -ErrorAction SilentlyContinue).InstalledDirectory
    if ($install) { $candidates.Add($install) }
}

$customKey = 'HKCU:\Software\Epic Games\Unreal Engine\Builds'
if (Test-Path $customKey) {
    $properties = Get-ItemProperty -Path $customKey
    foreach ($property in $properties.PSObject.Properties) {
        if ($property.Name -notmatch '^PS' -and $property.Value -is [string]) {
            $candidates.Add($property.Value)
        }
    }
}

if ($env:ProgramFiles) { $candidates.Add((Join-Path $env:ProgramFiles 'Epic Games/UE_5.8')) }

foreach ($candidate in $candidates) {
    if (Test-Unreal58 $candidate) {
        (Resolve-Path -LiteralPath $candidate).Path
        exit 0
    }
}

throw 'Unreal Engine 5.8 was not found. Install it with Epic Games Launcher or set UE_ROOT to the engine folder.'
