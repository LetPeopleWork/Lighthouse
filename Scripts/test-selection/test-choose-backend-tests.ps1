#!/usr/bin/env pwsh
# Checks which backend tests a change runs. Every case hands made-up changed files and made-up test sources to
# Choose-BackendTests and compares the whole answer, so nothing here asks git, runs dotnet or reads a real test.
#
#   Choose-BackendTests -ChangedFiles <string[]> -TestSources <hashtable: path -> text> -BackendPattern <regex>
#
# Paths are relative to the repository root, with forward slashes. The answer is one object:
#   Runs     Nothing, Chosen or FastSet
#   Terms    the filter terms of a Chosen run, each once; empty otherwise
#   Reasons  one { Path, Kind } per changed file, Kind being one of
#              TestClass         has tests and no other test uses it
#              UsedInFolder      used in its own folder or below only
#              UsedElsewhere     used outside its folder
#              SharedHelper      any test may depend on it without naming it
#              OutsideFastSet    holds only classes the fast tests leave out
#              Deleted           a test source that is gone, whatever its folder
#              ProductionCode    a C# file of the backend that is no test source
#              BackendFile       anything else that counts as backend
#              NotBackend        docs, a .md file at the repository top, frontend and end-to-end files
#              Unknown           nobody can say what it is
#   NotRun   one { Class, Live } per changed class the fast tests leave out, Class with its namespace,
#            Live true when it talks to a real tracker

$ErrorActionPreference = 'Stop'

$chooser = Join-Path $PSScriptRoot 'Choose-BackendTests.ps1'
$classifier = Join-Path $PSScriptRoot 'path-classifier.sh'

try {
    $backendLine = Get-Content -LiteralPath $classifier | Where-Object { $_ -match "^BACKEND_REGEX='(.+)'\s*$" }
    if (@($backendLine).Count -ne 1) { throw "$classifier does not say once, as BACKEND_REGEX='...', what counts as backend." }
    $backendPattern = $backendLine -replace "^BACKEND_REGEX='(.+)'\s*$", '$1'

    # Without the script every case fails by itself, because then the choice is what is missing, not the set-up.
    if (Test-Path -LiteralPath $chooser) { . $chooser }
}
catch {
    Write-Output "set-up failed: $_"
    exit 2
}

$script:passed = 0
$script:failed = 0

function TestFile([string] $path) { "Lighthouse.Backend/Lighthouse.Backend.Tests/$path" }

function Term([string] $name) { "FullyQualifiedName~Lighthouse.Backend.Tests.$name" }

function Source([string] $namespace, [string] $body) {
    "using NUnit.Framework;`n`nnamespace Lighthouse.Backend.Tests.$namespace`n{`n$body`n}`n"
}

function ClassWithATest([string] $name, [string] $statement = 'Assert.Pass();') {
    "    public class $name`n    {`n        [Test]`n        public void Works()`n        {`n            $statement`n        }`n    }`n"
}

# Lists are sorted, because their order is no promise. Each line is one fact, so a difference reads by itself.
function Facts($runs, $terms, $reasons, $notRun) {
    $facts = @("runs: $runs")
    $facts += @($terms | Where-Object { $_ } | Sort-Object | ForEach-Object { "term: $_" })
    $facts += @($reasons | Where-Object { $_ } | ForEach-Object { "reason: $($_.Path) = $($_.Kind)" } | Sort-Object)
    $facts += @($notRun | Where-Object { $_ } | ForEach-Object { "not run: $($_.Class)$(if ($_.Live) { ' (live tracker)' })" } | Sort-Object)
    $facts
}

function Report([string] $name, [string[]] $problems) {
    if ($problems.Count -eq 0) {
        $script:passed++
        Write-Output "passed: $name"
        return
    }

    $script:failed++
    Write-Output "failed: $name"
    $problems | ForEach-Object { Write-Output "    $_" }
}

function Answer([System.Collections.IDictionary] $changed, [System.Collections.IDictionary] $sources, [string] $pattern) {
    if (-not (Get-Command Choose-BackendTests -CommandType Function -ErrorAction Ignore)) {
        throw 'nothing chooses tests yet: Choose-BackendTests.ps1 with the function Choose-BackendTests is missing'
    }

    $answers = @(Choose-BackendTests -ChangedFiles ([string[]] @($changed.Keys)) -TestSources $sources -BackendPattern $pattern)
    if ($answers.Count -ne 1) { throw "expected one answer, got $($answers.Count)" }
    $answers[0]
}

# Changed: path -> the reason expected for it. NotRun: class -> whether it talks to a real tracker.
function Case {
    param(
        [string] $Name,
        [System.Collections.IDictionary] $Changed,
        [System.Collections.IDictionary] $Sources = @{},
        [string] $Runs,
        [string[]] $Terms = @(),
        [System.Collections.IDictionary] $NotRun = @{},
        [string] $Pattern = $backendPattern
    )

    $expected = Facts $Runs $Terms `
        @($Changed.Keys | ForEach-Object { [pscustomobject] @{ Path = $_; Kind = $Changed[$_] } }) `
        @($NotRun.Keys | ForEach-Object { [pscustomobject] @{ Class = "Lighthouse.Backend.Tests.$_"; Live = $NotRun[$_] } })
    try {
        $answer = Answer $Changed $Sources $Pattern
        $actual = Facts $answer.Runs $answer.Terms $answer.Reasons $answer.NotRun
        $problems = @(Compare-Object $expected $actual -CaseSensitive | ForEach-Object {
                if ($_.SideIndicator -eq '<=') { "expected, but missing: $($_.InputObject)" } else { "not expected:          $($_.InputObject)" }
            })
    }
    catch {
        $problems = @("$_")
    }

    Report $Name $problems
}

# For a choice whose terms may be written in more than one way: every named class must be found by one of them.
function CaseThatReaches([string] $Name, [System.Collections.IDictionary] $Changed, [System.Collections.IDictionary] $Sources, [string[]] $Classes) {
    try {
        $answer = Answer $Changed $Sources $backendPattern
        $problems = @(if ($answer.Runs -cne 'Chosen') { "expected a Chosen run, got: $($answer.Runs)" })
        $reached = @($answer.Terms | Where-Object { $_ } | ForEach-Object { $_ -replace '^FullyQualifiedName~', '' })
        foreach ($class in $Classes) {
            $test = "Lighthouse.Backend.Tests.$class.Works"
            if (-not ($reached | Where-Object { $test.Contains($_) })) { $problems += "left out silently: $test; terms: $($answer.Terms -join ' | ')" }
        }
    }
    catch {
        $problems = @("$_")
    }

    Report $Name $problems
}

# ---------------------------------------------------------------------------------------------------------------------
# A test class nobody else uses runs alone

$ageTest = TestFile 'Models/AgeTest.cs'
$ageSource = Source 'Models' (ClassWithATest 'AgeTest')

Case 'a test class no other test names runs alone' `
    -Changed @{ $ageTest = 'TestClass' } `
    -Sources @{ $ageTest = $ageSource; (TestFile 'Models/StateTest.cs') = Source 'Models' (ClassWithATest 'StateTest') } `
    -Runs Chosen -Terms (Term 'Models.AgeTest')

Case 'a test class directly in the project folder runs alone' `
    -Changed @{ (TestFile 'ClockTest.cs') = 'TestClass' } `
    -Sources @{ (TestFile 'ClockTest.cs') = "namespace Lighthouse.Backend.Tests`n{`n$(ClassWithATest 'ClockTest')}`n" } `
    -Runs Chosen -Terms (Term 'ClockTest')

Case 'every class of a file with several runs' `
    -Changed @{ $ageTest = 'TestClass' } `
    -Sources @{ $ageTest = Source 'Models' ((ClassWithATest 'AgeTest') + (ClassWithATest 'AgeInDaysTest')) } `
    -Runs Chosen -Terms (Term 'Models.AgeTest'), (Term 'Models.AgeInDaysTest')

Case 'class and namespace come from the text, not from the path' `
    -Changed @{ (TestFile 'Data/Migrated.cs') = 'TestClass' } `
    -Sources @{ (TestFile 'Data/Migrated.cs') = "namespace Lighthouse.Backend.Tests.StoredData;`n`n$(ClassWithATest 'DeliveryKeepsItsIdTest')" } `
    -Runs Chosen -Terms (Term 'StoredData.DeliveryKeepsItsIdTest')

Case 'tests in a nested class run with the class around them, whatever other files call theirs' `
    -Changed @{ $ageTest = 'TestClass' } `
    -Sources @{
        $ageTest = Source 'Models' "    public class AgeTest`n    {`n    $(ClassWithATest 'WhenClosed')    }`n"
        (TestFile 'API/StateTest.cs') = Source 'API' "    public class StateTest`n    {`n    $(ClassWithATest 'WhenClosed')    }`n"
    } `
    -Runs Chosen -Terms (Term 'Models.AgeTest')

Case 'a generic class is found by its name without the type parameter' `
    -Changed @{ (TestFile 'Repository/StoreTest.cs') = 'TestClass' } `
    -Sources @{ (TestFile 'Repository/StoreTest.cs') = Source 'Repository' ("    [TestFixture(typeof(int))]`n" + (ClassWithATest 'StoreTest<TKey>')) } `
    -Runs Chosen -Terms (Term 'Repository.StoreTest')

Case 'a parametrised class is found by its name without the parameters' `
    -Changed @{ (TestFile 'Models/MeasureByLevelTest.cs') = 'TestClass' } `
    -Sources @{ (TestFile 'Models/MeasureByLevelTest.cs') = Source 'Models' ("    [TestFixture(1)]`n    [TestFixture(2)]`n" + (ClassWithATest 'MeasureByLevelTest(int level)')) } `
    -Runs Chosen -Terms (Term 'Models.MeasureByLevelTest')

Case 'a longer name that starts the same is no use' `
    -Changed @{ $ageTest = 'TestClass' } `
    -Sources @{ $ageTest = $ageSource; (TestFile 'API/AgeTestDataTest.cs') = Source 'API' (ClassWithATest 'AgeTestDataTest') } `
    -Runs Chosen -Terms (Term 'Models.AgeTest')

Case 'a name in a comment line is neither a use nor a class' `
    -Changed @{ $ageTest = 'TestClass' } `
    -Sources @{
        $ageTest = Source 'Models' ("    /// The class that counts days.`n" + (ClassWithATest 'AgeTest'))
        (TestFile 'API/StateTest.cs') = Source 'API' ("    /// See <see cref=`"AgeTest`"/>.`n    // AgeTest covers the rest.`n" + (ClassWithATest 'StateTest'))
    } `
    -Runs Chosen -Terms (Term 'Models.AgeTest')

Case 'a name in the architecture rules is no use for a test outside them' `
    -Changed @{ $ageTest = 'TestClass' } `
    -Sources @{ $ageTest = $ageSource; (TestFile 'Architecture/GuardTest.cs') = Source 'Architecture' (ClassWithATest 'GuardTest' 'Allow(typeof(AgeTest));') } `
    -Runs Chosen -Terms (Term 'Models.AgeTest')

# ---------------------------------------------------------------------------------------------------------------------
# A file other tests use runs its folder, or everything

$builder = TestFile 'Acceptance/Reports/ReportBuilder.cs'
$builderSource = Source 'Acceptance.Reports' "    internal class ReportBuilder`n    {`n    }`n"
$usesTheBuilder = 'new ReportBuilder();'

Case 'a helper used beside it and below it runs its folder' `
    -Changed @{ $builder = 'UsedInFolder' } `
    -Sources @{
        $builder = $builderSource
        (TestFile 'Acceptance/Reports/WeeklyTest.cs') = Source 'Acceptance.Reports' (ClassWithATest 'WeeklyTest' $usesTheBuilder)
        (TestFile 'Acceptance/Reports/Bulk/BulkTest.cs') = Source 'Acceptance.Reports.Bulk' (ClassWithATest 'BulkTest' $usesTheBuilder)
    } `
    -Runs Chosen -Terms (Term 'Acceptance.Reports.')

CaseThatReaches 'a folder runs whole, also a class in a namespace of its own' `
    -Changed @{ (TestFile 'Data/Rows.cs') = 'UsedInFolder' } `
    -Sources @{
        (TestFile 'Data/Rows.cs') = Source 'Data' "    internal class Rows`n    {`n    }`n"
        (TestFile 'Data/ContextTest.cs') = Source 'Data' (ClassWithATest 'ContextTest' 'new Rows();')
        (TestFile 'Data/DeliveryTest.cs') = Source 'StoredData' (ClassWithATest 'DeliveryTest' 'new Rows();')
    } `
    -Classes 'Data.ContextTest', 'StoredData.DeliveryTest'

Case 'a helper used in another folder runs the whole fast set, also when that folder starts with the same name' `
    -Changed @{ $builder = 'UsedElsewhere' } `
    -Sources @{ $builder = $builderSource; (TestFile 'Acceptance/ReportsArchive/OldTest.cs') = Source 'Acceptance.ReportsArchive' (ClassWithATest 'OldTest' $usesTheBuilder) } `
    -Runs FastSet

Case 'a file used from the folder above it runs the whole fast set' `
    -Changed @{ (TestFile 'Acceptance/Reports/Bulk/BulkData.cs') = 'UsedElsewhere' } `
    -Sources @{
        (TestFile 'Acceptance/Reports/Bulk/BulkData.cs') = Source 'Acceptance.Reports.Bulk' "    internal class BulkData`n    {`n    }`n"
        (TestFile 'Acceptance/Reports/WeeklyTest.cs') = Source 'Acceptance.Reports' (ClassWithATest 'WeeklyTest' 'new BulkData();')
    } `
    -Runs FastSet

Case 'a helper that reaches another folder only through two base classes runs the whole fast set' `
    -Changed @{ $builder = 'UsedElsewhere' } `
    -Sources @{
        $builder = $builderSource
        (TestFile 'Acceptance/Reports/ReportScenario.cs') = Source 'Acceptance.Reports' "    public abstract class ReportScenario`n    {`n        private readonly ReportBuilder builder = new();`n    }`n"
        (TestFile 'Acceptance/Reports/WeeklyScenario.cs') = Source 'Acceptance.Reports' "    public abstract class WeeklyScenario : ReportScenario`n    {`n    }`n"
        (TestFile 'API/ReportsTest.cs') = Source 'API' (ClassWithATest 'ReportsTest : WeeklyScenario')
    } `
    -Runs FastSet

foreach ($type in 'enum', 'sealed record', 'interface', 'readonly struct') {
    Case "a test file whose $type another folder uses runs the whole fast set" `
        -Changed @{ $ageTest = 'UsedElsewhere' } `
        -Sources @{
            $ageTest = Source 'Models' ((ClassWithATest 'AgeTest') + "`n    public $type AgeSample`n    {`n    }`n")
            (TestFile 'API/StateTest.cs') = Source 'API' (ClassWithATest 'StateTest' 'Check(typeof(AgeSample));')
        } `
        -Runs FastSet
}

Case 'a base class with tests that another folder inherits runs the whole fast set' `
    -Changed @{ (TestFile 'Acceptance/Reports/ReportScenario.cs') = 'UsedElsewhere' } `
    -Sources @{
        (TestFile 'Acceptance/Reports/ReportScenario.cs') = Source 'Acceptance.Reports' (ClassWithATest 'ReportScenario')
        (TestFile 'API/ReportsTest.cs') = Source 'API' "    public class ReportsTest : ReportScenario`n    {`n    }`n"
    } `
    -Runs FastSet

Case 'a base class with tests of its own runs the classes that inherit them' `
    -Changed @{ (TestFile 'Acceptance/Reports/ReportScenario.cs') = 'UsedInFolder' } `
    -Sources @{
        (TestFile 'Acceptance/Reports/ReportScenario.cs') = Source 'Acceptance.Reports' (ClassWithATest 'ReportScenario')
        (TestFile 'Acceptance/Reports/WeeklyTest.cs') = Source 'Acceptance.Reports' "    public class WeeklyTest : ReportScenario`n    {`n    }`n"
    } `
    -Runs Chosen -Terms (Term 'Acceptance.Reports.')

Case 'two changed parts of one class run their folder, named once' `
    -Changed @{ (TestFile 'API/Sync/SyncTest.cs') = 'UsedInFolder'; (TestFile 'API/Sync/SyncTest.Steps.cs') = 'UsedInFolder' } `
    -Sources @{
        (TestFile 'API/Sync/SyncTest.cs') = Source 'API.Sync' ((ClassWithATest 'SyncTest' 'GivenAUnit();') -replace 'public class', 'public partial class')
        (TestFile 'API/Sync/SyncTest.Steps.cs') = Source 'API.Sync' "    public partial class SyncTest`n    {`n        private void GivenAUnit()`n        {`n        }`n    }`n"
    } `
    -Runs Chosen -Terms (Term 'API.Sync.')

Case 'a helper of the architecture rules runs those rules' `
    -Changed @{ (TestFile 'Architecture/Rules.cs') = 'UsedInFolder' } `
    -Sources @{
        (TestFile 'Architecture/Rules.cs') = Source 'Architecture' "    internal static class Rules`n    {`n    }`n"
        (TestFile 'Architecture/GuardTest.cs') = Source 'Architecture' (ClassWithATest 'GuardTest' 'Rules.Check();')
    } `
    -Runs Chosen -Terms (Term 'Architecture.')

foreach ($folder in 'TestHelpers', 'TestDoubles', 'Factories', 'PlacementFixtures') {
    Case "anything in $folder runs the whole fast set" `
        -Changed @{ (TestFile "$folder/ClockTest.cs") = 'SharedHelper' } `
        -Sources @{ (TestFile "$folder/ClockTest.cs") = Source $folder (ClassWithATest 'ClockTest') } `
        -Runs FastSet
}

Case 'a helper directly in the project folder runs the whole fast set' `
    -Changed @{ (TestFile 'Today.cs') = 'SharedHelper' } `
    -Sources @{
        (TestFile 'Today.cs') = "namespace Lighthouse.Backend.Tests`n{`n    internal static class Today`n    {`n    }`n}`n"
        $ageTest = Source 'Models' (ClassWithATest 'AgeTest' 'Today.Pin();')
    } `
    -Runs FastSet

Case 'an extension method runs the whole fast set, because its callers never name its class' `
    -Changed @{ (TestFile 'Acceptance/Reports/DayExtensions.cs') = 'SharedHelper' } `
    -Sources @{
        (TestFile 'Acceptance/Reports/DayExtensions.cs') = Source 'Acceptance.Reports' "    internal static class DayExtensions`n    {`n        public static int InDays(this TimeSpan span) => span.Days;`n    }`n"
        (TestFile 'Acceptance/Reports/WeeklyTest.cs') = Source 'Acceptance.Reports' (ClassWithATest 'WeeklyTest' 'DayExtensions.InDays(age);')
        (TestFile 'API/AgeTest.cs') = Source 'API' (ClassWithATest 'AgeTest' 'age.InDays();')
    } `
    -Runs FastSet

Case 'an extension method beside tests runs the whole fast set too' `
    -Changed @{ $ageTest = 'SharedHelper' } `
    -Sources @{ $ageTest = Source 'Models' ((ClassWithATest 'AgeTest') + "`n    internal static class AgeExtensions`n    {`n        public static int InDays(this TimeSpan span) => span.Days;`n    }`n") } `
    -Runs FastSet

Case 'a file without tests that nobody names runs the whole fast set' `
    -Changed @{ (TestFile 'Acceptance/Reports/ReportsSetUp.cs') = 'SharedHelper' } `
    -Sources @{ (TestFile 'Acceptance/Reports/ReportsSetUp.cs') = Source 'Acceptance.Reports' "    [SetUpFixture]`n    public class ReportsSetUp`n    {`n    }`n" } `
    -Runs FastSet

# ---------------------------------------------------------------------------------------------------------------------
# Files that are no test source

Case 'production code runs the whole fast set' `
    -Changed @{ 'Lighthouse.Backend/Lighthouse.Backend/Modules/Reports/Domain/Report.cs' = 'ProductionCode' } `
    -Runs FastSet

Case 'a data file of the test project runs the whole fast set' `
    -Changed @{ (TestFile 'Services/items.csv') = 'BackendFile' } `
    -Runs FastSet

Case 'a frontend file that counts as backend runs the whole fast set' `
    -Changed @{ 'Lighthouse.Frontend/schema.graphql' = 'BackendFile' } `
    -Runs FastSet

Case 'what counts as backend is decided by the pattern handed in' `
    -Changed @{ 'docs/samples/answer.json' = 'BackendFile' } `
    -Pattern '^docs/samples/' `
    -Runs FastSet

foreach ($path in 'docs/ci-learnings.md', 'ARCHITECTURE.md', 'Lighthouse.Frontend/src/main.tsx', 'Lighthouse.EndToEndTests/tests/smoke.spec.ts') {
    Case "$path runs nothing" -Changed @{ $path = 'NotBackend' } -Runs Nothing
}

Case 'a file nobody can place runs the whole fast set' `
    -Changed @{ 'tools/new-thing/run.sh' = 'Unknown' } `
    -Runs FastSet

Case 'a deleted test file leaves nothing to run' `
    -Changed @{ $ageTest = 'Deleted' } `
    -Sources @{ (TestFile 'Models/StateTest.cs') = Source 'Models' (ClassWithATest 'StateTest') } `
    -Runs Nothing

Case 'a deleted file of a shared folder leaves nothing to run' `
    -Changed @{ (TestFile 'TestHelpers/Gone.cs') = 'Deleted' } `
    -Runs Nothing

Case 'no changed file leaves nothing to run' -Changed @{} -Runs Nothing

# ---------------------------------------------------------------------------------------------------------------------
# Classes outside the fast set are named, never left out silently

$hostedBase = TestFile 'TestHelpers/IntegrationFixture.cs'
$hostedBaseSource = Source 'TestHelpers' "    [Category(`"Integration`")]`n    public abstract class IntegrationFixture;`n"
$hostedTest = TestFile 'API/HostedTest.cs'
$hostedSource = Source 'API' (ClassWithATest 'HostedTest : IntegrationFixture')

Case 'a class on the hosted base class is named as not run' `
    -Changed @{ $hostedTest = 'OutsideFastSet' } `
    -Sources @{ $hostedBase = $hostedBaseSource; $hostedTest = $hostedSource } `
    -Runs Nothing -NotRun @{ 'API.HostedTest' = $false }

Case 'a class that reaches the hosted base class through another one is named as not run' `
    -Changed @{ (TestFile 'Contracts/Reports/ReportsWireTest.cs') = 'OutsideFastSet' } `
    -Sources @{
        $hostedBase = $hostedBaseSource
        (TestFile 'Contracts/WireScenario.cs') = Source 'Contracts' "    public abstract class WireScenario : IntegrationFixture`n    {`n    }`n"
        (TestFile 'Contracts/Reports/ReportsWireTest.cs') = Source 'Contracts.Reports' (ClassWithATest 'ReportsWireTest : WireScenario')
    } `
    -Runs Nothing -NotRun @{ 'Contracts.Reports.ReportsWireTest' = $false }

$markedTest = TestFile 'Services/MarkedTest.cs'
foreach ($category in 'Integration', 'JiraIntegration', 'AdoIntegration', 'LinearIntegration', 'ServiceNowIntegration', 'GithubIntegration') {
    $live = $category -ne 'Integration'
    Case "a class marked $category is named as not run$(if ($live) { ', as a live tracker test' })" `
        -Changed @{ $markedTest = 'OutsideFastSet' } `
        -Sources @{ $markedTest = Source 'Services' ("    [Category(`"$category`")]`n    [NonParallelizable]`n" + (ClassWithATest 'MarkedTest')) } `
        -Runs Nothing -NotRun @{ 'Services.MarkedTest' = $live }
}

Case 'a tracker test on the hosted base class is a live tracker test' `
    -Changed @{ $markedTest = 'OutsideFastSet' } `
    -Sources @{ $hostedBase = $hostedBaseSource; $markedTest = Source 'Services' ("    [Category(`"JiraIntegration`")]`n" + (ClassWithATest 'MarkedTest : IntegrationFixture')) } `
    -Runs Nothing -NotRun @{ 'Services.MarkedTest' = $true }

Case 'a category of any other name keeps a class in the fast set' `
    -Changed @{ $markedTest = 'TestClass' } `
    -Sources @{ $markedTest = Source 'Services' ("    [Category(`"acceptance`")]`n" + (ClassWithATest 'MarkedTest')) } `
    -Runs Chosen -Terms (Term 'Services.MarkedTest')

Case 'of two classes in one file, the fast one runs and the live one is named as not run' `
    -Changed @{ $markedTest = 'TestClass' } `
    -Sources @{ $markedTest = Source 'Services' ("    [Category(`"JiraIntegration`")]`n" + (ClassWithATest 'MarkedTest') + "`n" + (ClassWithATest 'CutoffTest')) } `
    -Runs Chosen -Terms (Term 'Services.CutoffTest') -NotRun @{ 'Services.MarkedTest' = $true }

Case 'a class with one hosted test among fast ones runs, and is not named as not run' `
    -Changed @{ $markedTest = 'TestClass' } `
    -Sources @{ $markedTest = Source 'Services' "    public class MarkedTest`n    {`n        [Test]`n        public void Works() => Assert.Pass();`n`n        [Test]`n        [Category(`"Integration`")]`n        public void Serves() => Assert.Pass();`n    }`n" } `
    -Runs Chosen -Terms (Term 'Services.MarkedTest')

# ---------------------------------------------------------------------------------------------------------------------
# Several changed files add up

$weeklyTest = TestFile 'Acceptance/Reports/WeeklyTest.cs'
$several = @{
    $ageTest = $ageSource
    $hostedBase = $hostedBaseSource
    $hostedTest = $hostedSource
    $builder = $builderSource
    $weeklyTest = Source 'Acceptance.Reports' (ClassWithATest 'WeeklyTest' $usesTheBuilder)
}

Case 'several changed files run what each of them needs' `
    -Changed @{ $ageTest = 'TestClass'; $builder = 'UsedInFolder'; $hostedTest = 'OutsideFastSet'; (TestFile 'Models/GoneTest.cs') = 'Deleted'; 'docs/index.md' = 'NotBackend' } `
    -Sources $several `
    -Runs Chosen -Terms (Term 'Models.AgeTest'), (Term 'Acceptance.Reports.') -NotRun @{ 'API.HostedTest' = $false }

Case 'one file that needs the whole fast set decides for all, and a hosted class is still named as not run' `
    -Changed ([ordered] @{ $ageTest = 'TestClass'; 'Lighthouse.Backend/Lighthouse.Backend/Program.cs' = 'ProductionCode'; $hostedTest = 'OutsideFastSet' }) `
    -Sources $several `
    -Runs FastSet -NotRun @{ 'API.HostedTest' = $false }

# Two classes in each file, so that counting files instead of terms shows.
$fiftyFiles = @{}
$fiftyReasons = @{}
$hundredTerms = foreach ($number in 1..50) {
    $path = TestFile "Models/Pair${number}Test.cs"
    $fiftyFiles[$path] = Source 'Models' ((ClassWithATest "First${number}Test") + (ClassWithATest "Second${number}Test"))
    $fiftyReasons[$path] = 'TestClass'
    Term "Models.First${number}Test"
    Term "Models.Second${number}Test"
}

Case '100 terms keep the choice' -Changed $fiftyReasons -Sources $fiftyFiles -Runs Chosen -Terms $hundredTerms

Case '101 terms run the whole fast set' `
    -Changed ($fiftyReasons + @{ $ageTest = 'TestClass' }) `
    -Sources ($fiftyFiles + @{ $ageTest = $ageSource }) `
    -Runs FastSet

Write-Output ''
Write-Output "passed: $script:passed"
Write-Output "failed: $script:failed"
if ($script:failed -gt 0) { exit 1 }
