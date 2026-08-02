$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$testOutputRoot = Join-Path ([System.IO.Path]::GetTempPath()) `
    "SFS-FuelTransferManager\tests"
$artifactRoot = Join-Path $testOutputRoot "ui-logic"
$layoutSource = Join-Path $projectRoot `
    "src\FuelTransfer.SfsDesktop\ConfirmButtonLayout.cs"
$rasterizerSource = Join-Path $projectRoot `
    "src\FuelTransfer.SfsDesktop\CheckmarkRasterizer.cs"
$graphicLayoutSource = Join-Path $projectRoot `
    "src\FuelTransfer.SfsDesktop\CheckmarkGraphicLayout.cs"
$cleanerSource = Join-Path $projectRoot `
    "src\FuelTransfer.SfsDesktop\CopiedGraphicCleaner.cs"
$stubSource = Join-Path $projectRoot `
    "tests\DesktopCompileStubs\Stubs.cs"
$testSource = Join-Path $projectRoot `
    "tests\FuelTransfer.UiLogic.Tests\UiLogicTestRunner.cs"

$compilerCandidates = @(
    (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
)
$compiler = $compilerCandidates |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1
if (-not $compiler) {
    throw "Windows .NET Framework compiler is unavailable."
}

New-Item -ItemType Directory -Force -Path $artifactRoot | Out-Null
$testExecutable = Join-Path $artifactRoot "FuelTransfer.UiLogic.Tests.exe"
& $compiler /nologo /warnaserror+ /target:exe /optimize+ `
    "/out:$testExecutable" `
    $stubSource `
    $layoutSource `
    $rasterizerSource `
    $graphicLayoutSource `
    $cleanerSource `
    $testSource
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

& $testExecutable
exit $LASTEXITCODE
