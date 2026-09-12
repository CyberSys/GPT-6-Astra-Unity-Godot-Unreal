$ErrorActionPreference = 'Stop'

$GodotVersion = '4.7.2'
$ArchiveName = "Godot_v$GodotVersion-stable_win64.exe.zip"
$DownloadUrl = "https://github.com/godotengine/godot/releases/download/$GodotVersion-stable/$ArchiveName"
$ExpectedSha512 = '83decd58fdf67b9d657958a1ae6bf1929c20785315a81effe245874cdc57acb709bf868e00778a96984338c1b29dafdb453c6847747694621c6ecf5da2259993'
$ProjectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$RuntimeRoot = Join-Path $env:LOCALAPPDATA "AstraBlockworld\Godot-$GodotVersion"
$ArchivePath = Join-Path $RuntimeRoot $ArchiveName
$GodotExe = Join-Path $RuntimeRoot "Godot_v$GodotVersion-stable_win64.exe"

try {
    if (-not (Test-Path -LiteralPath $GodotExe -PathType Leaf)) {
        New-Item -ItemType Directory -Force -Path $RuntimeRoot | Out-Null
        Write-Host "Downloading official Godot $GodotVersion..."
        Invoke-WebRequest -Uri $DownloadUrl -OutFile $ArchivePath -UseBasicParsing

        $ActualSha512 = (Get-FileHash -LiteralPath $ArchivePath -Algorithm SHA512).Hash.ToLowerInvariant()
        if ($ActualSha512 -ne $ExpectedSha512) {
            Remove-Item -LiteralPath $ArchivePath -Force -ErrorAction SilentlyContinue
            throw 'The downloaded Godot archive failed its SHA-512 integrity check.'
        }

        Write-Host 'Extracting Godot...'
        Expand-Archive -LiteralPath $ArchivePath -DestinationPath $RuntimeRoot -Force
        Remove-Item -LiteralPath $ArchivePath -Force
    }

    if (-not (Test-Path -LiteralPath $GodotExe -PathType Leaf)) {
        throw "Godot executable was not found after extraction: $GodotExe"
    }

    Write-Host 'Starting Astra Blockworld...'
    $QuotedProjectRoot = '"' + $ProjectRoot + '"'
    Start-Process -FilePath $GodotExe -ArgumentList @('--path', $QuotedProjectRoot)
}
catch {
    Write-Error $_
    exit 1
}
