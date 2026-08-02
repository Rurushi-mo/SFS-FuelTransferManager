param(
    [Parameter(Mandatory = $true)]
    [string]$SteamGameRoot
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$resolvedGameRoot = [System.IO.Path]::GetFullPath($SteamGameRoot)
$managedPath = Join-Path $resolvedGameRoot `
    "Spaceflight Simulator_Data\Managed"
if (-not (Test-Path -LiteralPath $managedPath -PathType Container)) {
    $nestedRoot = Join-Path $resolvedGameRoot "Spaceflight Simulator Game"
    $nestedManaged = Join-Path $nestedRoot `
        "Spaceflight Simulator_Data\Managed"
    if (Test-Path -LiteralPath $nestedManaged -PathType Container) {
        $resolvedGameRoot = $nestedRoot
        $managedPath = $nestedManaged
    }
}

$distPath = Join-Path $projectRoot "dist\FuelTransferManager-v1.0.0"
$checksumsPath = Join-Path $distPath "SHA256SUMS.txt"
$cecilPath = Join-Path $managedPath "Mono.Cecil.dll"
foreach ($required in @($distPath, $checksumsPath, $cecilPath)) {
    if (-not (Test-Path -LiteralPath $required)) {
        throw "Required package-test input is missing: $required"
    }
}

$dlls = @(Get-ChildItem -LiteralPath $distPath -Filter "*.dll" -File)
if ($dlls.Count -ne 1 -or $dlls[0].Name -ne "FuelTransferManager.dll") {
    throw (
        "Distribution must contain exactly FuelTransferManager.dll; found: " +
        (($dlls | ForEach-Object { $_.Name }) -join ", ")
    )
}

Add-Type -Path $cecilPath
$assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dlls[0].FullName)
try {
    if ($assembly.Name.Version.ToString() -ne "1.0.0.0") {
        throw "Assembly version must remain 1.0.0.0."
    }

    $modTypes = @(
        $assembly.MainModule.Types |
            Where-Object {
                -not $_.IsAbstract -and
                $_.BaseType -and
                $_.BaseType.FullName -eq "ModLoader.Mod"
            }
    )
    if ($modTypes.Count -ne 1) {
        throw "The package must register exactly one ModLoader.Mod type."
    }

    $modType = $modTypes[0]
    $nameGetter = $modType.Methods |
        Where-Object { $_.Name -eq "get_ModNameID" } |
        Select-Object -First 1
    $versionGetter = $modType.Methods |
        Where-Object { $_.Name -eq "get_ModVersion" } |
        Select-Object -First 1
    $modName = @(
        $nameGetter.Body.Instructions |
            Where-Object {
                $_.OpCode.Code -eq [Mono.Cecil.Cil.Code]::Ldstr
            } |
            ForEach-Object { [string]$_.Operand }
    ) | Select-Object -First 1
    $modVersion = @(
        $versionGetter.Body.Instructions |
            Where-Object {
                $_.OpCode.Code -eq [Mono.Cecil.Cil.Code]::Ldstr
            } |
            ForEach-Object { [string]$_.Operand }
    ) | Select-Object -First 1
    if ($modName -ne "FuelTransferManager" -or $modVersion -ne "1.0.0") {
        throw "Single Mod identity/version mismatch: $modName $modVersion"
    }
}
finally {
    $assembly.Dispose()
}

$checksumLines = @(
    Get-Content -LiteralPath $checksumsPath |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
)
if ($checksumLines.Count -ne 1 -or
    $checksumLines[0] -notmatch "\s+FuelTransferManager\.dll$") {
    throw "SHA256SUMS.txt must contain exactly the main DLL entry."
}

$expectedHash = ($checksumLines[0] -split "\s+")[0].ToUpperInvariant()
$actualHash = (Get-FileHash -Algorithm SHA256 `
    -LiteralPath $dlls[0].FullName).Hash
if ($expectedHash -ne $actualHash) {
    throw "Package checksum does not match FuelTransferManager.dll."
}

Write-Output "PASS  One executable Mod DLL"
Write-Output "PASS  One ModLoader.Mod registration"
Write-Output "PASS  FuelTransferManager 1.0.0 identity"
Write-Output "PASS  Package checksum"
