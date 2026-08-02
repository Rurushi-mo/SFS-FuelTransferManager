[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$root = [System.IO.Path]::GetFullPath(
    (Split-Path -Parent $PSScriptRoot))
$policyPath = Join-Path $PSScriptRoot "Test-PublicRepository.ps1"
$distPath = Join-Path $root "dist"
$fixturePath = Join-Path $distPath "public-policy-fixture.txt"
$createdDistDirectory = -not (Test-Path -LiteralPath $distPath)
$hostPath = (Get-Process -Id $PID).Path
$temporaryIndex = Join-Path ([System.IO.Path]::GetTempPath()) (
    "sfs-public-policy-{0}.index" -f [Guid]::NewGuid().ToString("N"))
$temporaryRepository = Join-Path ([System.IO.Path]::GetTempPath()) (
    "sfs-public-policy-repo-{0}" -f [Guid]::NewGuid().ToString("N"))
$previousIndex = $env:GIT_INDEX_FILE

function Invoke-PublicPolicy {
    param(
        [string]$RepositoryRoot = $root,
        [switch]$Staged
    )

    $arguments = @(
        "-NoProfile",
        "-File", $policyPath,
        "-RepositoryRoot", $RepositoryRoot
    )
    if ($Staged) {
        $arguments += "-Staged"
    }

    $output = @(& $hostPath @arguments 2>&1)
    return [pscustomobject]@{
        ExitCode = $LASTEXITCODE
        Output = $output
    }
}

if (Test-Path -LiteralPath $fixturePath) {
    throw "Policy-test fixture already exists: $fixturePath"
}

try {
    New-Item -ItemType Directory -Path $distPath -Force | Out-Null
    [System.IO.File]::WriteAllText(
        $fixturePath,
        "ignored local build output")

    $ignoredResult = Invoke-PublicPolicy
    if ($ignoredResult.ExitCode -ne 0) {
        throw (
            "Git-ignored dist output must not fail the public policy.`n" +
            ($ignoredResult.Output -join [Environment]::NewLine))
    }

    Copy-Item -LiteralPath (Join-Path $root ".git\index") `
        -Destination $temporaryIndex
    $env:GIT_INDEX_FILE = $temporaryIndex
    & git -c "safe.directory=$root" -C $root add -f -- `
        "dist/public-policy-fixture.txt"
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to create the isolated staged-policy fixture."
    }

    $stagedResult = Invoke-PublicPolicy -Staged
    $stagedOutput = $stagedResult.Output -join [Environment]::NewLine
    if ($stagedResult.ExitCode -eq 0 -or
        $stagedOutput -notmatch "Forbidden tracked directory content: dist/") {
        throw (
            "A force-staged dist file must fail with the tracked-directory rule.`n" +
            $stagedOutput)
    }

    $env:GIT_INDEX_FILE = $previousIndex
    New-Item -ItemType Directory -Path $temporaryRepository | Out-Null
    $trackedPaths = @(
        & git -c "safe.directory=$root" -C $root ls-files
    )
    foreach ($relativePath in $trackedPaths) {
        $source = Join-Path $root $relativePath
        $destination = Join-Path $temporaryRepository $relativePath
        $destinationDirectory = Split-Path -Parent $destination
        New-Item -ItemType Directory -Path $destinationDirectory `
            -Force | Out-Null
        Copy-Item -LiteralPath $source -Destination $destination
    }

    & git -C $temporaryRepository init -b main --quiet
    & git -C $temporaryRepository config user.name "Policy Test"
    & git -C $temporaryRepository config user.email "policy@example.invalid"
    & git -C $temporaryRepository config core.autocrlf false
    & git -C $temporaryRepository add -A 2>$null
    & git -C $temporaryRepository commit -m "fixture" --quiet
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to create the temporary committed repository fixture."
    }

    [System.IO.File]::AppendAllText(
        (Join-Path $temporaryRepository "README.md"),
        "`n<!-- staged-policy-fixture -->`n")
    & git -C $temporaryRepository add -- "README.md"
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to stage the temporary post-commit fixture."
    }

    $postCommitResult = Invoke-PublicPolicy `
        -RepositoryRoot $temporaryRepository -Staged
    if ($postCommitResult.ExitCode -ne 0) {
        throw (
            "Staged policy must review the full index after the first commit.`n" +
            ($postCommitResult.Output -join [Environment]::NewLine))
    }

    Write-Output "PASS public repository dist behavior"
}
finally {
    $env:GIT_INDEX_FILE = $previousIndex
    if (Test-Path -LiteralPath $temporaryIndex) {
        Remove-Item -LiteralPath $temporaryIndex -Force
    }
    if (Test-Path -LiteralPath $fixturePath) {
        Remove-Item -LiteralPath $fixturePath -Force
    }
    if ($createdDistDirectory -and
        (Test-Path -LiteralPath $distPath) -and
        @(Get-ChildItem -LiteralPath $distPath -Force).Count -eq 0) {
        Remove-Item -LiteralPath $distPath
    }
    $resolvedTempRoot = [System.IO.Path]::GetFullPath(
        [System.IO.Path]::GetTempPath())
    $resolvedTemporaryRepository = [System.IO.Path]::GetFullPath(
        $temporaryRepository)
    if ($resolvedTemporaryRepository.StartsWith(
            $resolvedTempRoot,
            [System.StringComparison]::OrdinalIgnoreCase) -and
        (Split-Path -Leaf $resolvedTemporaryRepository).StartsWith(
            "sfs-public-policy-repo-",
            [System.StringComparison]::Ordinal) -and
        (Test-Path -LiteralPath $resolvedTemporaryRepository)) {
        Remove-Item -LiteralPath $resolvedTemporaryRepository `
            -Recurse -Force
    }
}
