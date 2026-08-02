[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot),
    [switch]$Staged
)

$ErrorActionPreference = "Stop"
$root = [System.IO.Path]::GetFullPath($RepositoryRoot)
$violations = New-Object System.Collections.Generic.List[string]

function Get-RelativePath {
    param([string]$BasePath, [string]$FullPath)

    $baseUri = New-Object System.Uri(
        ($BasePath.TrimEnd([System.IO.Path]::DirectorySeparatorChar) +
            [System.IO.Path]::DirectorySeparatorChar))
    $fullUri = New-Object System.Uri($FullPath)
    return [System.Uri]::UnescapeDataString(
        $baseUri.MakeRelativeUri($fullUri).ToString()).Replace(
            "/", [System.IO.Path]::DirectorySeparatorChar)
}

$requiredFiles = @(
    "README.md",
    "README.zh-CN.md",
    "LICENSE",
    "CHANGELOG.md",
    "CONTRIBUTING.md",
    "CODE_OF_CONDUCT.md",
    "SECURITY.md",
    "THIRD_PARTY_NOTICES.md",
    ".gitignore",
    ".gitattributes",
    ".editorconfig",
    "FuelTransferManager.sln",
    ".github\CODEOWNERS",
    ".github\BRANCH_PROTECTION.md",
    ".github\workflows\ci.yml",
    "build\Test-PublicRepositoryBehavior.ps1",
    "docs\ARCHITECTURE.md",
    "docs\DEVELOPMENT.md",
    "docs\COMPATIBILITY.md",
    "docs\VALIDATION.md",
    "docs\ANDROID.md",
    "docs\images\README.md",
    "docs\images\multi-route-overview.png",
    "docs\images\one-to-many-detail.png"
)

foreach ($relative in $requiredFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)) {
        $violations.Add("Missing required file: $relative")
    }
}

$forbiddenDirectories = @(
    "artifacts",
    "dist",
    "AndroidMod-making",
    "android-feasibility",
    "docs\superpowers",
    "dependencies\desktop",
    "dependencies\android"
)

$forbiddenExtensions = @(
    ".dll", ".exe", ".pdb", ".apk", ".pack", ".so", ".dat",
    ".log", ".zip", ".7z", ".rar"
)
$textExtensions = @(
    ".cs", ".csproj", ".sln", ".ps1", ".md", ".txt", ".yml",
    ".yaml", ".json", ".xml", ".props", ".example", ".gitignore",
    ".gitattributes", ".editorconfig"
)
$approvedImages = @(
    "docs\images\multi-route-overview.png",
    "docs\images\one-to-many-detail.png"
)

$isGitRepository = @(
    & git -c "safe.directory=$root" -C $root `
        rev-parse --is-inside-work-tree 2>$null
) -contains "true"

if ($isGitRepository) {
    $eligiblePaths = @(
        & git -c "safe.directory=$root" -C $root `
            ls-files --cached --others --exclude-standard
    )
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to enumerate Git-eligible repository files."
    }
    $files = @(
        $eligiblePaths |
            ForEach-Object { Join-Path $root $_ } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
            ForEach-Object { Get-Item -LiteralPath $_ }
    )
}
else {
    $files = Get-ChildItem -LiteralPath $root -Recurse -Force -File |
        Where-Object { $_.FullName -notmatch "[\\/]\.git[\\/]" }
}

foreach ($file in $files) {
    $relative = Get-RelativePath -BasePath $root -FullPath $file.FullName
    $normalizedRelative = $relative.Replace("\", "/")
    $extension = $file.Extension.ToLowerInvariant()

    foreach ($forbiddenDirectory in $forbiddenDirectories) {
        $normalizedDirectory = $forbiddenDirectory.Replace("\", "/")
        if ($normalizedRelative -eq $normalizedDirectory -or
            $normalizedRelative.StartsWith(
                $normalizedDirectory + "/",
                [System.StringComparison]::OrdinalIgnoreCase)) {
            $violations.Add(
                "Forbidden tracked directory content: $normalizedRelative")
            break
        }
    }

    if ($forbiddenExtensions -contains $extension) {
        $violations.Add("Forbidden binary/log/archive: $relative")
    }
    if ($file.Length -gt 5MB) {
        $violations.Add("File exceeds 5 MiB: $relative")
    }
    if ($extension -in @(".png", ".jpg", ".jpeg", ".webp") -and
        $approvedImages -notcontains $relative) {
        $violations.Add("Unapproved image: $relative")
    }

    $isPolicyScript = $relative -eq "build\Test-PublicRepository.ps1"
    if (-not $isPolicyScript -and $textExtensions -contains $extension) {
        $content = Get-Content -LiteralPath $file.FullName -Raw
        $secretPatterns = @(
            "github_pat_[A-Za-z0-9_]",
            "ghp_[A-Za-z0-9]",
            "gho_[A-Za-z0-9]",
            "BEGIN (RSA|OPENSSH|EC) PRIVATE KEY",
            "(?i)(api[_-]?key|client[_-]?secret|access[_-]?token|password)\s*[:=]\s*[^\s<{]"
        )
        foreach ($pattern in $secretPatterns) {
            if ($content -match $pattern) {
                $violations.Add("Possible secret in: $relative")
                break
            }
        }

        $localPathPatterns = @(
            "[A-Za-z]:\\Users\\[^\\\s]+",
            "[A-Za-z]:\\steam\\",
            "[A-Za-z]:\\Desktop\\",
            "com\.StefMorojna\.SpaceflightSimulator[\\/]mod-making"
        )
        foreach ($pattern in $localPathPatterns) {
            if ($content -match $pattern) {
                $violations.Add("Machine-specific path in: $relative")
                break
            }
        }
    }
}

if ($Staged) {
    if (-not (Test-Path -LiteralPath (Join-Path $root ".git") -PathType Container)) {
        $violations.Add("Cannot inspect staged files before git init.")
    }
    else {
        $stagedFiles = @(
            git -c "safe.directory=$root" -C $root `
                ls-files --cached
        )
        $workingFiles = @(
            $files | ForEach-Object {
                (Get-RelativePath -BasePath $root -FullPath $_.FullName).Replace("\", "/")
            } | Sort-Object
        )
        $stagedSorted = @($stagedFiles | Sort-Object)
        $difference = Compare-Object -ReferenceObject $workingFiles `
            -DifferenceObject $stagedSorted
        foreach ($item in $difference) {
            $violations.Add(
                "Staged tree differs from reviewed worktree: $($item.InputObject) [$($item.SideIndicator)]")
        }

        $unstagedFiles = @(
            git -c "safe.directory=$root" -C $root `
                diff --name-only
        )
        foreach ($relative in $unstagedFiles) {
            $violations.Add(
                "Worktree content differs from staged content: $relative")
        }
    }
}

if ($violations.Count -gt 0) {
    Write-Output "FAIL public repository policy"
    $violations | Sort-Object -Unique | ForEach-Object { Write-Output "- $_" }
    exit 1
}

Write-Output "PASS public repository policy"
Write-Output "Files reviewed: $($files.Count)"
exit 0
