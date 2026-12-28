<#
.SYNOPSIS
Run only the fast backend tests, or with -Changed only those of what changed.

.DESCRIPTION
The quick answer while working: the tests that start no web host and no container, so the run needs
neither Docker nor a token. It leaves out the Integration category and the five live-connector categories,
which means it cannot reach a real Jira, Linear, Azure DevOps, ServiceNow or GitHub instance. The filter is
fixed on purpose, so this script cannot be pointed at those tests. What -Changed chooses only narrows it.

This is not a gate: a change is done when the full dotnet test run in CLAUDE.md passes.

Exit code 0 means that no test failed; with -WhatIf it only means that the choice was printed. It does not show
that a test ran and passed: a test marked [Explicit] can be skipped, also when it is the only one chosen.
Exit code 2 means that no test ran. Any other code is the one of the failed dotnet test.

Verified under pwsh on Linux only. Windows is unverified.

.PARAMETER NoBuild
Skip the build and run the tests of the last Debug build, as a plain dotnet build leaves it.

.PARAMETER Changed
Run the tests of the files that are not committed yet: staged, unstaged and untracked. These are the changed test
classes or their folder. Production code, a test helper used outside its folder and anything not known here run the
whole fast set. Documents, frontend and end-to-end files run no test.

.PARAMETER Since
With -Changed: take everything that changed since the current branch left this commit.

.EXAMPLE
./Test-Fast.ps1
Build, then run the fast tests.

.EXAMPLE
./Test-Fast.ps1 -NoBuild
Run the fast tests against the last Debug build.

.EXAMPLE
./Test-Fast.ps1 -Changed -WhatIf
Print which tests the uncommitted changes need, and run nothing.

.EXAMPLE
./Test-Fast.ps1 -Changed -Since origin/main
Build, then run the tests of everything the branch changed, committed or not.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [switch] $NoBuild,
    [switch] $Changed,
    [string] $Since
)

$ErrorActionPreference = 'Stop'

$fastFilter = 'TestCategory!=Integration&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
$testProject = Join-Path $PSScriptRoot 'Lighthouse.Backend.Tests'
$filter = $fastFilter
$hasSince = $PSBoundParameters.ContainsKey('Since')

if ($Changed -and $NoBuild) {
    Write-Output 'No test ran: -Changed does not go with -NoBuild, because the last build does not hold the changes. Leave out -NoBuild.'
    exit 2
}
if ($hasSince -and -not $Changed) {
    Write-Output 'No test ran: -Since only works together with -Changed. Add -Changed.'
    exit 2
}

if ($Changed) {
    $root = Split-Path $PSScriptRoot -Parent
    $selection = Join-Path $root 'Scripts/test-selection'
    . (Join-Path $selection 'Choose-BackendTests.ps1')

    # File names come from git as UTF-8 and separated by NUL, so spaces and umlauts stay as they are.
    [Console]::OutputEncoding = [Text.Encoding]::UTF8
    function Get-PathsFromGit {
        $output = git -C $root @args -z
        if ($LASTEXITCODE -ne 0) { throw "git $args failed with exit code $LASTEXITCODE, so the changed files are not known." }
        "$output" -split "`0" -ne ''
    }

    $base = 'HEAD'
    if ($hasSince) {
        $base = git -C $root merge-base $Since HEAD
        if ($LASTEXITCODE -ne 0) {
            Write-Output "No test ran: git finds no commit '$Since' that shares history with HEAD. Name one that does, for example origin/main."
            exit 2
        }
    }
    $changedFiles = @(@(Get-PathsFromGit diff --name-only --no-renames $base) + @(Get-PathsFromGit ls-files --others --exclude-standard) | Select-Object -Unique)

    $testSources = @{}
    foreach ($file in Get-ChildItem $testProject -Recurse -File -Filter *.cs) {
        $path = [IO.Path]::GetRelativePath($root, $file.FullName) -replace '\\', '/'
        if ($path -notmatch '/(bin|obj)/') { $testSources[$path] = [IO.File]::ReadAllText($file.FullName) }
    }
    $backendPattern = (Select-String "^BACKEND_REGEX='(.+)'" (Join-Path $selection 'path-classifier.sh')).Matches[0].Groups[1].Value
    $choice = Choose-BackendTests -ChangedFiles $changedFiles -TestSources $testSources -BackendPattern $backendPattern

    $reasonTexts = @{
        ProductionCode = 'production code'
        BackendFile    = 'backend file that is not C#'
        SharedHelper   = 'shared test helper'
        UsedElsewhere  = 'used outside its folder'
        UsedInFolder   = 'used only in this folder'
        TestClass      = 'test class, used by no other test'
        OutsideFastSet = 'outside the fast set, NOT RUN'
        Deleted        = 'deleted, nothing left to run'
        NotBackend     = 'not counted as backend'
        Unknown        = 'not known here, so everything runs'
    }
    Write-Output "Changed since $(if ($hasSince) { $Since } else { 'HEAD' }): $($changedFiles.Count) file$(if ($changedFiles.Count -ne 1) { 's' })"
    $shown = $choice.Reasons | ForEach-Object {
        [pscustomobject] @{ Path = $_.Path -replace '^Lighthouse\.Backend/Lighthouse\.Backend(\.Tests)?/'; Kind = $_.Kind }
    }
    $width = ($shown.Path | Measure-Object Length -Maximum).Maximum
    $shown | ForEach-Object { Write-Output "  $($_.Path.PadRight($width))  $($reasonTexts[$_.Kind])" }

    if ($choice.Runs -eq 'Chosen') {
        $filter = "($($choice.Terms -join '|'))&$fastFilter"
        $folders = @($shown | Where-Object Kind -eq 'UsedInFolder' | ForEach-Object { "all fast tests in $($_.Path -replace '/?[^/]+$')" } | Select-Object -Unique)
        $classes = @($choice.Terms -notlike '*.' -replace '.*\.')
        Write-Output "Runs: $(($folders + $classes) -join ', ')"
        if (-not ($choice.Terms -like '*~Lighthouse.Backend.Tests.Architecture.*')) {
            Write-Output 'Not run: the architecture rules, also those that check tests.'
        }
    }
    elseif ($choice.Runs -eq 'FastSet') {
        $isTooLong = -not ($choice.Reasons.Kind -match '^(ProductionCode|BackendFile|SharedHelper|UsedElsewhere|Unknown)$')
        Write-Output "Runs: the whole fast set$(if ($isTooLong) { ', because the choice names more than 100 classes and folders' })"
    }
    foreach ($class in $choice.NotRun) {
        $name = $class.Class -replace '.*\.'
        # The full stop or bracket after the name keeps out classes whose name only starts the same way.
        $byName = "(FullyQualifiedName~$($class.Class).|FullyQualifiedName~$($class.Class)\()&$($fastFilter -replace '^TestCategory!=Integration&')"
        $hint = if ($class.Live) { 'live tracker test, run it on purpose' } else { "run it by name: dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter `"$byName`"" }
        Write-Output "Not run: $name, $hint"
    }
    if ($choice.Runs -eq 'Nothing') {
        Write-Output 'No test ran.'
        if ($WhatIfPreference) { exit 0 }
        exit 2
    }
}

$dotnetTestArguments = @('--filter', $filter)
if ($NoBuild) {
    $dotnetTestArguments += '--no-build'
}

if ($PSCmdlet.ShouldProcess($testProject, "dotnet test $dotnetTestArguments")) {
    dotnet test $testProject @dotnetTestArguments
    if ($LASTEXITCODE -ne 0) {
        Write-Output "dotnet test failed with exit code $LASTEXITCODE."
        exit $LASTEXITCODE
    }
}
