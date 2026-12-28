#!/usr/bin/env pwsh
# Checks which backend tests a change runs, one case per rule, on a small made-up test project. No git, no dotnet.
#
# Choose-BackendTests -ChangedFiles <paths> -TestSources <path -> text> -BackendPattern <regex> answers one object:
#   Runs     Nothing, Chosen or FastSet
#   Terms    the filter terms of a Chosen run, otherwise empty
#   Reasons  { Path, Kind } per changed file
#   NotRun   { Class, Live } per changed class outside the fast set; Live: it talks to a real tracker

$ErrorActionPreference = 'Stop'

try {
    $line = Get-Content (Join-Path $PSScriptRoot 'path-classifier.sh') | Where-Object { $_ -match "^BACKEND_REGEX='" }
    if (-not $line) { throw 'path-classifier.sh holds no BACKEND_REGEX.' }
    $backendPattern = $line -replace "^BACKEND_REGEX='(.+)'\s*$", '$1'

    # While the script is missing, the cases fail and not the set-up.
    $chooser = Join-Path $PSScriptRoot 'Choose-BackendTests.ps1'
    if (Test-Path $chooser) { . $chooser }
}
catch {
    Write-Output "set-up failed: $_"
    exit 2
}

$tests = 'Lighthouse.Backend/Lighthouse.Backend.Tests'
$test = '{ [Test] public void Works() { } }'

function Source([string] $namespace, [string[]] $lines) {
    "namespace $namespace`n{`n$(($lines | ForEach-Object { "    $_`n" }) -join '')}`n"
}

$sources = @{
    "$tests/API/StateTest.cs"                  = Source 'Tests.API' '// Unlike MentionedTest.', '[Category("acceptance")]', 'public class StateTest', $test
    "$tests/API/DaysTest.cs"                   = Source 'Tests.API' 'public class DaysTest', $test, 'public static class Days', '{ public static int InDays(this TimeSpan span) => span.Days; }'
    "$tests/API/InheritedTest.cs"              = Source 'Tests.API' 'public class InheritedTest : Scenario', $test
    "$tests/Architecture/GuardTest.cs"         = Source 'Tests.Architecture' 'public class GuardTest', '{ [Test] public void Works() { Allow(typeof(MentionedTest)); } }'
    "$tests/Contracts/WireScenario.cs"         = Source 'Tests.Contracts' 'public abstract class WireScenario : IntegrationFixture', '{ }'
    "$tests/Contracts/WireTest.cs"             = Source 'Tests.Contracts' 'public class WireTest : WireScenario', $test
    "$tests/Contracts/JiraTest.cs"             = Source 'Tests.Contracts' '[Category("JiraIntegration")]', 'public class JiraTest : IntegrationFixture', $test
    "$tests/Models/AgeTest.cs"                 = Source 'Tests.StoredData' 'public class AgeTest', '{ [Test] public void Works() { Today.Pin(); } }', '[TestFixture(1)]', 'public class LimitTest(int limit)', $test
    "$tests/Models/MentionedTest.cs"           = Source 'Tests.Models' 'public class MentionedTest', $test
    "$tests/Reports/WeeklyTest.cs"             = Source 'Tests.Reports' 'public partial class WeeklyTest', $test
    "$tests/Reports/WeeklyTest.Steps.cs"       = Source 'Tests.Reports' 'public partial class WeeklyTest', '{ }'
    "$tests/Reports/ReportsSetUp.cs"           = Source 'Tests.Reports' '[SetUpFixture]', 'public class ReportsSetUp', '{ }'
    "$tests/Scenarios/Builder.cs"              = Source 'Tests.Scenarios' 'public class Builder', '{ }'
    "$tests/Scenarios/Scenario.cs"             = Source 'Tests.Scenarios' 'public abstract class Scenario', '{ private readonly Builder builder = new(); }'
    "$tests/Today.cs"                          = Source 'Tests' 'public static class Today', '{ }'
    "$tests/TestHelpers/IntegrationFixture.cs" = Source 'Tests.TestHelpers' '[Category("Integration")]', 'public abstract class IntegrationFixture;'
}
foreach ($folder in 'TestHelpers', 'TestDoubles', 'Factories', 'PlacementFixtures') {
    $sources["$tests/$folder/${folder}Test.cs"] = Source "Tests.$folder" "public class ${folder}Test", $test
}

$many = 1..101 | ForEach-Object { "Many${_}Test" }
$sources["$tests/Models/ManyTest.cs"] = Source 'Tests.Models' ($many | ForEach-Object { "public class $_", $test })

$passed = 0
$failed = 0

# Changed: path -> its reason. NotRun: class -> whether it talks to a real tracker.
function Case([string] $name, $changed, [string] $runs, [string[]] $terms = @(), $notRun = @{}) {
    $expected = @("runs $runs") + @($terms | ForEach-Object { "term FullyQualifiedName~$_" }) +
        @($changed.Keys | ForEach-Object { "$_ is $($changed[$_])" }) + @($notRun.Keys | ForEach-Object { "not run $_, live $($notRun[$_])" })
    try {
        $answer = Choose-BackendTests -ChangedFiles @($changed.Keys) -TestSources $sources -BackendPattern $backendPattern
        $actual = @("runs $($answer.Runs)") + @($answer.Terms | Where-Object { $_ } | ForEach-Object { "term $_" }) +
            @($answer.Reasons | ForEach-Object { "$($_.Path) is $($_.Kind)" }) + @($answer.NotRun | Where-Object { $_ } | ForEach-Object { "not run $($_.Class), live $($_.Live)" })
        $problems = @(Compare-Object $expected $actual | ForEach-Object { "$(if ($_.SideIndicator -eq '<=') { 'missing' } else { 'unexpected' }): $($_.InputObject)" })
    }
    catch {
        $problems = @("$_")
    }

    if ($problems) { $script:failed++ } else { $script:passed++ }
    Write-Output "$(if ($problems) { 'failed' } else { 'passed' }): $name"
    $problems | ForEach-Object { Write-Output "    $_" }
}

Case 'a test class nobody uses runs alone' @{ "$tests/API/StateTest.cs" = 'TestClass' } Chosen 'Tests.API.StateTest'

Case 'every class of a file runs, by the namespace in the text and without a dot at the end' `
    @{ "$tests/Models/AgeTest.cs" = 'TestClass' } Chosen 'Tests.StoredData.AgeTest', 'Tests.StoredData.LimitTest'

Case 'a comment line and a name in the architecture rules are no use' `
    @{ "$tests/Models/MentionedTest.cs" = 'TestClass' } Chosen 'Tests.Models.MentionedTest'

Case 'a file used only in its folder, here by the other part of its class, runs the folder' `
    @{ "$tests/Reports/WeeklyTest.Steps.cs" = 'UsedInFolder' } Chosen 'Tests.Reports.'

Case 'a file used outside its folder, here only through a base class, runs the whole fast set' `
    @{ "$tests/Scenarios/Builder.cs" = 'UsedElsewhere' } FastSet

Case 'a shared folder and a helper directly in the project folder run the whole fast set' @{
    "$tests/TestHelpers/TestHelpersTest.cs"             = 'SharedHelper'
    "$tests/TestDoubles/TestDoublesTest.cs"             = 'SharedHelper'
    "$tests/Factories/FactoriesTest.cs"                 = 'SharedHelper'
    "$tests/PlacementFixtures/PlacementFixturesTest.cs" = 'SharedHelper'
    "$tests/Today.cs"                                   = 'SharedHelper'
} FastSet

Case 'an extension method runs the whole fast set, because its callers do not name its class' `
    @{ "$tests/API/DaysTest.cs" = 'SharedHelper' } FastSet

Case 'a file without tests that nobody names runs the whole fast set' `
    @{ "$tests/Reports/ReportsSetUp.cs" = 'SharedHelper' } FastSet

Case 'production code runs the whole fast set' `
    @{ 'Lighthouse.Backend/Lighthouse.Backend/Program.cs' = 'ProductionCode' } FastSet

Case 'a backend file that is not C#, inside or outside the backend folder, runs the whole fast set' `
    @{ "$tests/Services/items.csv" = 'BackendFile'; 'Lighthouse.Frontend/schema.graphql' = 'BackendFile' } FastSet

Case 'docs, frontend and end-to-end files run nothing' @{
    'docs/ci-learnings.md'                         = 'NotBackend'
    'ARCHITECTURE.md'                              = 'NotBackend'
    'Lighthouse.Frontend/src/main.tsx'             = 'NotBackend'
    'Lighthouse.EndToEndTests/tests/smoke.spec.ts' = 'NotBackend'
} Nothing

Case 'a file nobody can place runs the whole fast set' @{ 'tools/new/run.sh' = 'Unknown' } FastSet

Case 'a deleted test file, also a shared one, runs nothing' `
    @{ "$tests/Models/GoneTest.cs" = 'Deleted'; "$tests/TestHelpers/Gone.cs" = 'Deleted' } Nothing

Case 'a class outside the fast set is named as not run' `
    @{ "$tests/Contracts/WireTest.cs" = 'OutsideFastSet'; "$tests/Contracts/JiraTest.cs" = 'OutsideFastSet' } Nothing `
    -notRun @{ 'Tests.Contracts.WireTest' = $false; 'Tests.Contracts.JiraTest' = $true }

Case 'several files add up' @{
    "$tests/API/StateTest.cs"            = 'TestClass'
    "$tests/Reports/WeeklyTest.Steps.cs" = 'UsedInFolder'
    "$tests/Contracts/JiraTest.cs"       = 'OutsideFastSet'
    'docs/index.md'                      = 'NotBackend'
} Chosen 'Tests.API.StateTest', 'Tests.Reports.' @{ 'Tests.Contracts.JiraTest' = $true }

Case 'one file that needs the whole fast set decides for all' ([ordered] @{
        "$tests/API/StateTest.cs"                          = 'TestClass'
        'Lighthouse.Backend/Lighthouse.Backend/Program.cs' = 'ProductionCode'
        "$tests/Contracts/JiraTest.cs"                     = 'OutsideFastSet'
    }) FastSet -notRun @{ 'Tests.Contracts.JiraTest' = $true }

Case 'more than 100 terms run the whole fast set' @{ "$tests/Models/ManyTest.cs" = 'TestClass' } FastSet

Write-Output '' "passed: $passed" "failed: $failed"
if ($failed) { exit 1 }
