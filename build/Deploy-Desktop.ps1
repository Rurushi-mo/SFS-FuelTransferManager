param(
    [Parameter(Mandatory = $true)]
    [string]$SteamGameRoot
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$resolvedGameRoot = [System.IO.Path]::GetFullPath($SteamGameRoot)
$nestedRoot = Join-Path $resolvedGameRoot "Spaceflight Simulator Game"
if (-not (Test-Path -LiteralPath `
        (Join-Path $resolvedGameRoot "Spaceflight Simulator_Data") `
        -PathType Container) -and
    (Test-Path -LiteralPath `
        (Join-Path $nestedRoot "Spaceflight Simulator_Data") `
        -PathType Container)) {
    $resolvedGameRoot = $nestedRoot
}

$distPath = Join-Path $projectRoot "dist\FuelTransferManager-v1.0.0"
$sourceMain = Join-Path $distPath "FuelTransferManager.dll"
$checksumsPath = Join-Path $distPath "SHA256SUMS.txt"
$modsRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $resolvedGameRoot "Mods"))
$mainModPath = [System.IO.Path]::GetFullPath(
    (Join-Path $modsRoot "FuelTransferManager"))
$installedMain = [System.IO.Path]::GetFullPath(
    (Join-Path $mainModPath "FuelTransferManager.dll"))
$sidecarModPath = [System.IO.Path]::GetFullPath(
    (Join-Path $modsRoot "FuelTransferManager.UIFix"))
$legacySidecar = [System.IO.Path]::GetFullPath(
    (Join-Path $mainModPath "FuelTransferManager.UIFix.dll"))
$artifactsPath = Join-Path $projectRoot "artifacts"

if (Get-Process -Name "Spaceflight Simulator" -ErrorAction SilentlyContinue) {
    throw "Spaceflight Simulator is running. Exit it before deployment."
}

foreach ($required in @(
    $sourceMain,
    $checksumsPath,
    $modsRoot,
    $mainModPath,
    $installedMain
)) {
    if (-not (Test-Path -LiteralPath $required)) {
        throw "Required deployment input is missing: $required"
    }
}

$expectedMainModPath = [System.IO.Path]::GetFullPath(
    (Join-Path $modsRoot "FuelTransferManager"))
$expectedSidecarModPath = [System.IO.Path]::GetFullPath(
    (Join-Path $modsRoot "FuelTransferManager.UIFix"))
if ($mainModPath -ne $expectedMainModPath -or
    $sidecarModPath -ne $expectedSidecarModPath -or
    -not $mainModPath.StartsWith($modsRoot + [System.IO.Path]::DirectorySeparatorChar) -or
    -not $sidecarModPath.StartsWith($modsRoot + [System.IO.Path]::DirectorySeparatorChar)) {
    throw "Resolved Mod paths are outside the expected Steam Mods directory."
}

$checksumLine = Get-Content -LiteralPath $checksumsPath |
    Where-Object { $_ -match "\s+FuelTransferManager\.dll$" } |
    Select-Object -First 1
if (-not $checksumLine) {
    throw "SHA256SUMS.txt has no FuelTransferManager.dll entry."
}
$expectedHash = ($checksumLine -split "\s+")[0].ToUpperInvariant()
$sourceHash = (Get-FileHash -Algorithm SHA256 `
    -LiteralPath $sourceMain).Hash
if ($sourceHash -ne $expectedHash) {
    throw "Packaged main DLL checksum mismatch."
}

New-Item -ItemType Directory -Force -Path $artifactsPath | Out-Null
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss-fff"
$mainBackup = Join-Path $artifactsPath `
    "FuelTransferManager-before-single-mod-$timestamp.dll"
Copy-Item -LiteralPath $installedMain -Destination $mainBackup

$sidecarArchive = ""
if (Test-Path -LiteralPath $sidecarModPath -PathType Container) {
    $sidecarArchive = Join-Path $artifactsPath `
        "FuelTransferManager.UIFix-archived-$timestamp"
    if (Test-Path -LiteralPath $sidecarArchive) {
        throw "Sidecar archive target already exists: $sidecarArchive"
    }
    Move-Item -LiteralPath $sidecarModPath -Destination $sidecarArchive
}

$legacyArchive = ""
if (Test-Path -LiteralPath $legacySidecar -PathType Leaf) {
    $legacyArchive = Join-Path $artifactsPath `
        "FuelTransferManager.UIFix-legacy-$timestamp.dll"
    Move-Item -LiteralPath $legacySidecar -Destination $legacyArchive
}

Copy-Item -LiteralPath $sourceMain -Destination $installedMain -Force
$installedHash = (Get-FileHash -Algorithm SHA256 `
    -LiteralPath $installedMain).Hash
if ($installedHash -ne $expectedHash) {
    throw "Installed main DLL failed post-copy verification."
}

$verificationPath = Join-Path $artifactsPath `
    "single-mod-deployment-verification.txt"
$verification = @(
    "FuelTransferManager single-Mod deployment",
    "Timestamp: $((Get-Date).ToString('o'))",
    "Installed: $installedMain",
    "SHA-256: $installedHash",
    "Main backup: $mainBackup",
    "Sidecar archive: $sidecarArchive",
    "Legacy sidecar archive: $legacyArchive"
)
Set-Content -LiteralPath $verificationPath `
    -Value $verification `
    -Encoding UTF8

Write-Output "Single FuelTransferManager 1.0.0 deployed and verified."
Write-Output "SHA-256: $installedHash"
Write-Output "Main backup: $mainBackup"
if ($sidecarArchive) {
    Write-Output "Sidecar archive: $sidecarArchive"
}
if ($legacyArchive) {
    Write-Output "Legacy sidecar archive: $legacyArchive"
}
