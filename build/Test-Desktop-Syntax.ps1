$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$testOutputRoot = Join-Path ([System.IO.Path]::GetTempPath()) `
    "SFS-FuelTransferManager\tests"
$artifactRoot = Join-Path $testOutputRoot "desktop-syntax"
$coreSourceRoot = Join-Path $projectRoot "src\FuelTransfer.Core"
$desktopSourceRoot = Join-Path $projectRoot "src\FuelTransfer.SfsDesktop"
$stubSource = Join-Path $projectRoot "tests\DesktopCompileStubs\Stubs.cs"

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
$outputDll = Join-Path $artifactRoot "FuelTransferManager.SyntaxCheck.dll"
$coreSources = Get-ChildItem -LiteralPath $coreSourceRoot -Filter "*.cs" |
    Select-Object -ExpandProperty FullName
$desktopSources = Get-ChildItem -LiteralPath $desktopSourceRoot -Filter "*.cs" -Recurse |
    Select-Object -ExpandProperty FullName

& $compiler /nologo /warnaserror+ /target:library /optimize+ "/out:$outputDll" `
    $stubSource $coreSources $desktopSources
exit $LASTEXITCODE
