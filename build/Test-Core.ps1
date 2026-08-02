param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$testOutputRoot = Join-Path ([System.IO.Path]::GetTempPath()) `
    "SFS-FuelTransferManager\tests"
$artifactRoot = Join-Path $testOutputRoot "core"
$coreSourceRoot = Join-Path $projectRoot "src\FuelTransfer.Core"
$testSource = Join-Path $projectRoot "tests\FuelTransfer.Tests\TestRunner.cs"

$compilerCandidates = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
)
$compiler = $compilerCandidates |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1

if (-not $compiler) {
    throw "Windows .NET Framework C# compiler was not found."
}

New-Item -ItemType Directory -Force -Path $artifactRoot | Out-Null

$coreDll = Join-Path $artifactRoot "FuelTransfer.Core.dll"
$testExe = Join-Path $artifactRoot "FuelTransfer.Tests.exe"
$coreSources = Get-ChildItem -LiteralPath $coreSourceRoot -Filter "*.cs" |
    Where-Object { $_.Name -ne "AssemblyInfo.cs" } |
    Select-Object -ExpandProperty FullName

& $compiler /nologo /warnaserror+ /target:library /optimize+ "/out:$coreDll" $coreSources
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

& $compiler /nologo /warnaserror+ /target:exe /optimize+ "/reference:$coreDll" "/out:$testExe" $testSource
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

& $testExe
exit $LASTEXITCODE
