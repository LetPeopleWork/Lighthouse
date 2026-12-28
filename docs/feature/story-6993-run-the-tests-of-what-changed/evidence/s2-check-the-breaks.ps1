#!/usr/bin/env pwsh
# Checks the recorded runs of the four deliberate breaks in s2-breaks.json: each run failed, the named test outside the
# broken file went red, and the chooser as it is today, asked with the real test files, still makes the recorded choice.
# The run times of these runs and of one without a break are there.
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$project = 'Lighthouse.Backend/Lighthouse.Backend.Tests'
$recordFile = Join-Path $PSScriptRoot 's2-breaks.json'
if (-not (Test-Path $recordFile)) {
    Write-Output "FAIL: there are no recorded runs. Run s2_breaks.py, which writes $recordFile."
    exit 1
}
$record = Get-Content $recordFile -Raw | ConvertFrom-Json -AsHashtable

. (Join-Path $root 'Scripts/test-selection/Choose-BackendTests.ps1')
$testSources = @{}
foreach ($file in Get-ChildItem (Join-Path $root $project) -Recurse -File -Filter *.cs) {
    $path = [IO.Path]::GetRelativePath($root, $file.FullName) -replace '\\', '/'
    if ($path -notmatch '/(bin|obj)/') { $testSources[$path] = [IO.File]::ReadAllText($file.FullName) }
}
$classifier = Join-Path $root 'Scripts/test-selection/path-classifier.sh'
$backendPattern = (Select-String "^BACKEND_REGEX='(.+)'" $classifier).Matches[0].Groups[1].Value

# The line Test-Fast.ps1 prints for a choice of folders or of the whole set.
function Get-ChoiceLine($choice) {
    if ($choice.Runs -ne 'Chosen') { return "Runs: the whole fast set" }
    $folders = $choice.Terms | ForEach-Object {
        $folder = $_ -replace '^FullyQualifiedName~Lighthouse\.Backend\.Tests\.' -replace '\.$' -replace '\.', '/'
        "all fast tests in $folder"
    }
    "Runs: $($folders -join ', ')"
}

$failed = 0
foreach ($id in 'BaseClass', 'PartialClass', 'Helper', 'Csv', 'Plain') {
    $run = $record.runs[$id]
    if (-not ($run.secondsUntilTestsStart -gt 0 -and $run.secondsOfTestRun -gt 0)) {
        $failed++
        Write-Output "FAIL ${id}: its run times are missing"
    }
}
foreach ($id in 'BaseClass', 'PartialClass', 'Helper', 'Csv') {
    $run = $record.runs[$id]
    $problems = @()
    if (-not $run) { $problems += 'no run is recorded' }
    else {
        if ($run.exitCode -eq 0) { $problems += 'the run ended with 0' }
        if (-not ($run.red | Where-Object { $_.test -like "*$($run.mustTurnRed)*" -and $_.file -and $_.file -ne $run.file })) {
            $problems += "$($run.mustTurnRed) did not go red outside $($run.file)"
        }
        $today = Get-ChoiceLine (Choose-BackendTests -ChangedFiles $run.file -TestSources $testSources -BackendPattern $backendPattern)
        if ($today -ne $run.choice) { $problems += "today's choice is '$today', recorded was '$($run.choice)'" }
    }
    if ($problems) {
        $failed++
        Write-Output "FAIL ${id}: $($problems -join '; ')"
    }
    else { Write-Output "ok   ${id}: exit $($run.exitCode), $($run.choice)" }
}
if ($failed) { exit 1 }
