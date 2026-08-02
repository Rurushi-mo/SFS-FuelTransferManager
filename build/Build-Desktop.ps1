param(
    [Parameter(Mandatory = $true)]
    [string]$SteamGameRoot,

    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$resolvedGameRoot = [System.IO.Path]::GetFullPath($SteamGameRoot)
$managedPath = Join-Path $resolvedGameRoot "Spaceflight Simulator_Data\Managed"
if (-not (Test-Path -LiteralPath $managedPath)) {
    $nestedRoot = Join-Path $resolvedGameRoot "Spaceflight Simulator Game"
    $nestedManaged = Join-Path $nestedRoot "Spaceflight Simulator_Data\Managed"
    if (Test-Path -LiteralPath $nestedManaged) {
        $resolvedGameRoot = $nestedRoot
        $managedPath = $nestedManaged
    }
}
$projectPath = Join-Path $projectRoot "src\FuelTransfer.SfsDesktop\FuelTransfer.SfsDesktop.csproj"
$distPath = Join-Path $projectRoot "dist\FuelTransferManager-v1.0.0"

$required = @(
    "0Harmony.dll",
    "Assembly-CSharp.dll",
    "UnityEngine.dll",
    "UnityEngine.CoreModule.dll",
    "UnityEngine.UI.dll",
    "UnityEngine.UIModule.dll",
    "UnityEngine.IMGUIModule.dll",
    "UnityEngine.InputLegacyModule.dll",
    "UnityEngine.TextRenderingModule.dll",
    "netstandard.dll"
)

foreach ($file in $required) {
    $candidate = Join-Path $managedPath $file
    if (-not (Test-Path -LiteralPath $candidate)) {
        throw "Required Steam assembly is missing: $candidate"
    }
}

$programFiles = [Environment]::GetFolderPath("ProgramFiles")
$programFilesX86 = [Environment]::GetFolderPath("ProgramFilesX86")
$msbuildCandidates = @(
    (Join-Path $programFiles "Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"),
    (Join-Path $programFiles "Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"),
    (Join-Path $programFilesX86 "Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe")
)
$msbuild = $msbuildCandidates |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1

if ($msbuild) {
    & $msbuild $projectPath `
        /nologo `
        /t:Rebuild `
        "/p:Configuration=$Configuration" `
        "/p:SfsManagedPath=$managedPath"
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    $builtDll = Join-Path $projectRoot "src\FuelTransfer.SfsDesktop\bin\$Configuration\FuelTransferManager.dll"
}
else {
    $compilerCandidates = @(
        (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
        (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
    )
    $compiler = $compilerCandidates |
        Where-Object { Test-Path -LiteralPath $_ } |
        Select-Object -First 1

    if (-not $compiler) {
        throw "Neither MSBuild nor the Windows .NET Framework C# compiler was found."
    }

    $fallbackOutput = Join-Path $projectRoot "artifacts\desktop-real"
    New-Item -ItemType Directory -Force -Path $fallbackOutput | Out-Null
    $builtDll = Join-Path $fallbackOutput "FuelTransferManager.dll"
    $coreSources = Get-ChildItem -LiteralPath (Join-Path $projectRoot "src\FuelTransfer.Core") `
        -Filter "*.cs" |
        Select-Object -ExpandProperty FullName
    $desktopSources = Get-ChildItem -LiteralPath (Join-Path $projectRoot "src\FuelTransfer.SfsDesktop") `
        -Filter "*.cs" -Recurse |
        Select-Object -ExpandProperty FullName
    $references = @(
        "netstandard.dll",
        "0Harmony.dll",
        "Assembly-CSharp.dll",
        "UnityEngine.dll",
        "UnityEngine.CoreModule.dll",
        "UnityEngine.UI.dll",
        "UnityEngine.UIModule.dll",
        "UnityEngine.IMGUIModule.dll",
        "UnityEngine.InputLegacyModule.dll",
        "UnityEngine.TextRenderingModule.dll"
    ) | ForEach-Object { "/reference:$(Join-Path $managedPath $_)" }
    $optimization = if ($Configuration -eq "Release") { "/optimize+" } else { "/optimize-" }

    & $compiler /nologo /warnaserror+ /target:library $optimization `
        "/out:$builtDll" $references $coreSources $desktopSources
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

if (-not (Test-Path -LiteralPath $builtDll)) {
    throw "Build completed without the expected DLL: $builtDll"
}

& (Join-Path $PSScriptRoot "Test-Desktop-Bindings.ps1") `
    -SteamGameRoot $resolvedGameRoot `
    -ModAssemblyPath $builtDll

New-Item -ItemType Directory -Force -Path $distPath | Out-Null
$staleSidecar = Join-Path $distPath "FuelTransferManager.UIFix.dll"
if (Test-Path -LiteralPath $staleSidecar -PathType Leaf) {
    $legacyPackageRoot = Join-Path $projectRoot `
        "artifacts\legacy-package-components"
    New-Item -ItemType Directory -Force `
        -Path $legacyPackageRoot | Out-Null
    $archiveName = "FuelTransferManager.UIFix-" +
        (Get-Date -Format "yyyyMMdd-HHmmss-fff") + ".dll"
    Move-Item -LiteralPath $staleSidecar `
        -Destination (Join-Path $legacyPackageRoot $archiveName)
}
Copy-Item -LiteralPath $builtDll -Destination (Join-Path $distPath "FuelTransferManager.dll") -Force
Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $distPath "FuelTransferManager.dll") |
    ForEach-Object { "$($_.Hash.ToLowerInvariant())  FuelTransferManager.dll" } |
    Set-Content -LiteralPath (Join-Path $distPath "SHA256SUMS.txt") -Encoding ASCII

Write-Output "Desktop package staged at: $distPath"
