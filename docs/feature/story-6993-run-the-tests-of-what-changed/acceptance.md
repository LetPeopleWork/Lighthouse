# Acceptance brief: story\-6993\-run\-the\-tests\-of\-what\-changed

## Slices

### S1

##### Covers

P2

```text
A changed test file that no other test uses: one class; two classes, one with parameters, in a namespace unlike the folder; a class named only in a comment line and in the architecture rules.
```

```text
Only the classes it declares run, found by namespace and class name without a dot at the end.
```

```text
A developer who changed one test gets its answer in seconds.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a test class nobody uses runs alone\"\, \"every class of a file runs\, by the namespace in the text and without a dot at the end\"\, \"a comment line and a name in the architecture rules are no use\"

```text
A nested or generic class is named wrongly, or a longer name that starts the same counts as a use. Catches: a namespace taken from the folder; only the first class run; a dot that hides a class with parameters; mentions read as uses.
```

###### Obligations

None.

##### Covers

P2

```text
A changed part of a split class whose other part is in the same folder.
```

```text
All tests of that folder run.
```

```text
A change to a helper also runs the tests that depend on it.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

case \"a file used only in its folder\, here by the other part of its class\, runs the folder\"

```text
A class of the folder with a namespace of its own, or a user in a folder below, is judged wrongly. Catches: the changed part run alone; a folder term that ends without a dot.
```

###### Obligations

None.

##### Covers

P2

```text
A changed helper that another folder reaches only through a base class.
```

```text
The whole fast set runs, and the file is given as used outside its folder.
```

```text
A change that can break tests elsewhere is never answered by its own folder alone.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

case \"a file used outside its folder\, here only through a base class\, runs the whole fast set\"

```text
A chain of more than two steps is cut, or a use of an enum or record is missed. Catches: only direct uses followed.
```

###### Obligations

None.

##### Covers

P2

```text
Changed files in the four shared folders, a helper directly in the project folder, a file with an extension method, and a file without tests that nobody names.
```

```text
The whole fast set runs, and each file is given as a shared helper.
```

```text
A change to something any test may depend on without naming it runs every fast test.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a shared folder and a helper directly in the project folder run the whole fast set\"\, \"an extension method runs the whole fast set\, because its callers do not name its class\"\, \"a file without tests that nobody names runs the whole fast set\"

```text
An extension member in the newer block form is not seen; the test sources hold none today. Catches: a shared folder forgotten; an extension method judged by the name of its class; a set-up class that runs nothing.
```

###### Obligations

None.

##### Covers

P3

```text
Changed production code, a data file of the test project, a frontend file that counts as backend, and a file nobody can place.
```

```text
The whole fast set runs, with production code, other backend files and unknown files told apart.
```

```text
A change outside the tests, or one the command does not understand, runs every fast test.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"production code runs the whole fast set\"\, \"a backend file that is not C\#\, inside or outside the backend folder\, runs the whole fast set\"\, \"a file nobody can place runs the whole fast set\"

```text
The function holds a copy of the backend pattern instead of using the one it is given. Catches: a kind of file that runs nothing.
```

###### Obligations

None.

##### Covers

P2

P5

```text
Changed docs, a text file at the top of the repository, frontend and end-to-end files, and two deleted test files, one of them shared.
```

```text
Nothing runs, and each file has its reason.
```

```text
The developer reads that no test ran and why.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"docs\, frontend and end\-to\-end files run nothing\"\, \"a deleted test file\, also a shared one\, runs nothing\"

```text
An empty change is answered wrongly; the examination ask nothing-to-run shows a change without a test. Catches: such a file that runs everything or has no reason.
```

###### Obligations

None.

##### Covers

P9

```text
A changed hosted class that reaches the hosted base class through another one, and a changed tracker class on the hosted base class.
```

```text
Nothing runs, and both are named as not run, the tracker test as live.
```

```text
A changed test that this command cannot run is named, so nobody believes it passed.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

case \"a class outside the fast set is named as not run\"

```text
Another of the five tracker categories is not known, or one hosted test hides the fast tests of its class. The fixed filter still keeps every such test from running. Catches: only a direct base class seen; a tracker test not marked live.
```

###### Obligations

None.

##### Covers

P2

P3

P4

P9

```text
Several changed files together; the same with production code in the middle; and 101 changed classes.
```

```text
What they need adds up, one file that needs everything decides for all, and more than 100 classes run the whole fast set. Each file keeps its reason, and a tracker class stays named as not run.
```

```text
A larger change is answered as completely as each of its files alone.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"several files add up\"\, \"one file that needs the whole fast set decides for all\"\, \"more than 100 terms run the whole fast set\"

```text
The limit is lower than 100. Catches: the first or last file deciding alone; no limit; a class outside the fast set forgotten when everything runs.
```

###### Obligations

None.

##### Covers

P9

P5

```text
The text with which the fast script joins the chosen tests to its fixed filter, and the fixed filter.
```

```text
The choice stands in brackets and is joined with "and" to the fixed filter, which leaves out hosted and tracker tests.
```

```text
Whatever was changed, the command cannot reach a real tracker, a web host or a container.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs

ChosenTestsStayInsideTheFastFilter\, TheFastScriptLeavesOutIntegrationAndEveryConnector

```text
The script holds two bracket groups joined with "or", or starts the tests with another filter than the joined one; the slice review reads that. Catches: a choice joined without brackets or with "or".
```

###### Obligations


##### Covers

P5

```text
The settings every test run of the project uses.
```

```text
They turn a run that matches no test into a failure.
```

```text
A wrong filter shows as a failure and never as a pass, on a developer machine and in CI.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs

ARunThatMatchesNoTestFails

```text
The test tool ignores the setting, or a run is started without the settings file. A real run without a match is shown by the declared examination command. Catches: the line missing, commented out, set to false or in another section.
```

###### Obligations


##### Covers

P6

```text
The places that hold the selection text of CI.
```

```text
The workflow and its own check are the only two, both with the same text.
```

```text
The selection text of CI has no forgotten third copy to keep in step.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs

EveryPlaceHoldsTheSameText

```text
The two old scripts still exist or something still names them; that is shown by the declared examination command for old scripts. Catches: one of the two remaining places drifting from the other.
```

###### Obligations

None.

##### Covers

P1

```text
Staged, unstaged and untracked changes in one call, and changes since the branch left another commit whose side changed a file too.
```

```text
The command takes the uncommitted changes, or those since the branch left the named commit.
```

```text
The developer does not have to list the changed files.
```

##### Disposition

NotTested

```text
The oracle hands changed files to the function and asks no git, as the design decides. The design gives the questions to git to the asks mixed and since of the examination command changed-tests-show, a production target of this slice. No ask names an unknown commit; the slice review covers that refusal.
```

nw\-user\-examiner

##### Covers

P4

P5

```text
The command asked to print its choice only; asked for the changed tests while skipping the build; given a starting commit without asking for the changed tests; and a change that leaves no test to run.
```

```text
The choice and its reasons are printed before the build, and printing only runs nothing. The two refusals and the empty choice end with code 2.
```

```text
The developer sees what will run and why, and never takes a refused or empty run for a pass.
```

##### Disposition

NotTested

```text
Printing and exit codes live in the fast script, outside the function the oracle calls. The design gives them to the examination command changed-tests-show: its form with paths for the printing, its asks no-build, since-without-changed and nothing-to-run for the codes, and no-match for a real run without a test. The code of a real run with a failing test is seen in the next slice, as the design says.
```

nw\-user\-examiner

##### Covers

P6

```text
A search for the two old scripts and their names.
```

```text
Neither script exists, and nothing outside the old feature and evolution documents names them.
```

```text
Nobody starts an old script that can reach a real tracker.
```

##### Disposition

NotTested

```text
The design gives this to the ask old-scripts of the examination command changed-tests-show, which is a production target of this slice. A test that pins missing file names would say where things live today.
```

nw\-user\-examiner

### S3

##### Covers

P8

```text
Read every workflow and action of the repository and take each step or job that runs a test-timing script or uploads a timings file, with the switch off, on, unset or another value
```

```text
Off in any letter case skips it; any other value leaves its present condition: making and uploading timings also after failed tests, the budget check only after passed tests, the script job only for a backend or frontend change. A condition that names something the check cannot read is reported with its file, step and name
```

```text
Setting the variable to off stops all tracking of test times, and nothing else changes
```

##### Disposition

Tested

\.github\/scripts\/test\-timings\-switch\.test\.mjs

each tracking step and job is skipped when the timing switch is off and otherwise runs as before

```text
GitHub evaluates a condition differently from the reading done by the check
```

###### Obligations

None.

##### Covers

P8

```text
Fill the switch and the frontend limit variable into the limit per frontend test
```

```text
With the switch off the limit is off; otherwise it is what the limit variable says, unset included
```

```text
With the tracking off no frontend test fails for being slow
```

##### Disposition

Tested

\.github\/scripts\/test\-timings\-switch\.test\.mjs

the limit per frontend test is off with the timing switch and otherwise follows its own variable

None.

###### Obligations

None.

##### Covers

P8

```text
Read each step that runs tests, each upload of the results of a run and each job that calls another workflow
```

```text
None of them depends on the switch
```

```text
With the tracking off all tests still run and a failed run keeps its results
```

##### Disposition

Tested

\.github\/scripts\/test\-timings\-switch\.test\.mjs

no test step\, no upload of test results and no calling job depends on the timing switch

```text
A step that runs tests through a command the check does not know as a test command depends on the switch
```

###### Obligations

None.

##### Covers

P8

```text
Apply the same rules to made-up workflow texts holding steps and jobs that break them next to ones that keep them
```

```text
Exactly the breaking ones are named by file and step or job
```

```text
A tracking step added later without the switch is reported with its place
```

##### Disposition

Tested

\.github\/scripts\/test\-timings\-switch\.test\.mjs

a made\-up step or job that breaks the switch is named by file and step

None.

###### Obligations

None.

##### Covers

P8

```text
Set the repository variable to off on GitHub and push
```

```text
GitHub skips the tracking steps and the script job and runs all tests
```

```text
A real run shows no timings and all tests
```

##### Disposition

NotTested

```text
Only a real CI run shows how GitHub evaluates the conditions; no local port observes it
```

maintainer

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A developer who asks what to test after changing files, without having committed, gets a choice that accounts for staged, unstaged and new untracked files alike; none of these changes is silently left out.
```

```text
May not show the three states being told apart if the shown copy puts every change in the same state; renamed and deleted files may not be exercised.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
With -Since <commit>, the choice accounts for what changed since the developer's branch left that commit, including work already committed on the branch, and not for what only the other side gained afterwards.
```

```text
The declared commands may not offer -Since at all, and a history where the other side moved on may never be set up; then only the uncommitted case is seen.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
When the only change is in test classes, the command chooses just the changed test classes, not the whole fast set.
```

```text
Sees only the sample files tried; does not show that the run executes every test of those classes, nor that no unchanged test depends on the changed one.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
When a changed shared test file is used only inside its own folder, the command chooses that folder's tests; when it is used outside its folder, it chooses the whole fast set.
```

```text
Judged from a few sample files; an indirect or unusual use from another folder that the command fails to notice would not be seen.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
When any production file, or any backend file that is not a C# test file, has changed, the command chooses the whole fast set, also when changed tests are part of the same change.
```

```text
Only a few kinds of file are tried; a backend file kind that the command wrongly counts as not backend would not be seen.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
Before any test runs, the developer can read which tests were chosen and why; with -WhatIf the same choice is printed and no test is executed.
```

```text
A preview shows the -WhatIf output only; that the choice is printed before the tests of a real run, and matches what then runs, is seen only where a real run is shown.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
When a run executes no test, the command ends with exit code 2 and does not look like a pass; a plain dotnet test run of the project with a filter that matches nothing also fails.
```

```text
Shows the staged no-match case, not every road to zero tests (for example nothing changed, or every match excluded), and not dotnet test on every platform or in CI.
```

None.

None.

None.

#### E8

##### Promises

P9

```text
Whatever changed, the tests the command chooses start no web host and no container and reach no real tracker; a changed test that is outside the fast set is named to the developer as not run.
```

```text
A finite set of choices cannot prove that no chosen test anywhere reaches a tracker or starts a host or container; that global claim belongs to candidate review.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
The two unused developer test scripts, the PowerShell one and the shell one, are gone, and nothing in the project still refers to them.
```

```text
The search covers only what the command looks at; references outside the repository, such as personal aliases or external pipelines, are not seen.
```

None.

None.

None.

#### E10

##### Promises

P7

```text
A developer can see that the command catches deliberate breaks: with a break in place the tests it chooses fail, and without the break they are not failing.
```

```text
Two chosen breaks do not show that every defect is found; a break reached only by tests outside the chosen set is not tried.
```

None.

None.

None.

#### E11

##### Promises

P7

```text
The real run times of the command are recorded, and the project instructions, the test-writing guidance and the architecture overview describe the command as it behaves and no longer describe what was removed.
```

```text
The declared commands may show neither the recorded times nor the three documents; times hold for one machine at one moment, and a public capture cannot prove they were measured.
```

None.

None.

None.

#### E12

##### Promises

P8

```text
When the repository's switch for test-time tracking is set to off, CI does no test-time tracking and the tests still run; when the switch is unset or has any other value, tracking stays fully on.
```

```text
A local display cannot show how GitHub evaluates the switch, or that a real workflow run skips every tracking step and still runs the tests; spellings such as OFF may not be tried.
```

None.

None.

None.

#### E13

##### Promises

P10

```text
The app packaging in CI, for macOS as well, builds and publishes only what it ships, and the set of published files is the same as before the change.
```

```text
Shows what would be built and published, not a real GitHub run: a working macOS package, unchanged file contents and saved CI time are not seen.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
O-mixed: changed-tests-show mixed (commit 6de939870, throwaway copy): one staged, one unstaged, one untracked test file; Test-Fast.ps1 -Changed -WhatIf lists 'Changed since HEAD: 3 files', all three named, runs their three classes; exit 0.
```

### E2

met

#### Observations

```text
since: branch commit changes StalenessThresholdPersistenceTest, other side later changes LighthouseAppContextUtcTest; -Changed -Since other-side -WhatIf lists 1 file and runs only the branch's class.
```

### E3

met

#### Observations

```text
classes: previews: Cache/CacheTest.cs runs only CacheTest; CacheTest + AdditionalFieldDefinitionTest runs exactly those two; reason 'test class, used by no other test'; output says architecture rules not run.
```

### E4

met

#### Observations

```text
shared: previews: BlackoutForecastShiftTestBase.cs and ConcurrencyTokenTestHelpers.cs 'used only in this folder', runs all fast tests in API/Integration. Seven helpers together: RunChartDataGenerator, OpenApiDocumentServices, OldKeyScenario, ForecastsAskedFor, QueueThatRunsAtOnce 'used outside its folder', TheCallersRights and ForecastAsShown 'used only in this folder'; runs the whole fast set. A new empty BrandNewThingTest.cs is 'shared test helper', whole fast set.
```

### E5

met

#### Observations

```text
prod: previews choosing the whole fast set with a reason per file: CacheTest.cs + Program.cs (production code); Directory.Build.props, Lighthouse.Frontend/schema.graphql, Connectors/Csv/adodata.csv, a new Lighthouse.Backend/notes-unplaced.xyz ('backend file that is not C#'). README.md alone: 'not counted as backend', No test ran.
```

### E6

met

#### Observations

```text
whatif: every -WhatIf preview prints 'Changed since', a reason per file, 'Runs:' and a 'What if:' line naming the dotnet test filter and target; no test output follows; exit 0.
```

```text
zero: real run with only docs/ci-learnings.md changed: per-file reason then 'No test ran.', exit 2. -Changed -NoBuild and -Since without -Changed: refused, message says why and what to do, exit 2, nothing built. Plain dotnet test with filter FullyQualifiedName~NoTestHasThisName: 'No test matches the given testcase filter', exit code 1.
```

### E7

met

#### Observations

```text
zero: real run with only docs/ci-learnings.md changed: per-file reason then 'No test ran.', exit 2. -Changed -NoBuild and -Since without -Changed: refused, message says why and what to do, exit 2, nothing built. Plain dotnet test with filter FullyQualifiedName~NoTestHasThisName: 'No test matches the given testcase filter', exit code 1.
```

### E8

met

#### Observations

```text
excluded: previews: ApiKeySignInWireContractTest, ReportNotesTextBoundOnPostgresTest, DeliveriesControllerIntegrationTest named 'outside the fast set, NOT RUN' with a command to run by name; JiraWriteBackTest, AzureDevOpsWriteBackTest, JiraWorkTrackingConnectorTest named 'live tracker test, run it on purpose' (the connector file's fast class JiraHistoryCutoffTest is chosen). Every chosen filter carries TestCategory!=Integration and the five live-connector exclusions. Get-Help of Test-Fast.ps1 describes -Changed, -WhatIf, exit codes.
```

```text
classes: previews: Cache/CacheTest.cs runs only CacheTest; CacheTest + AdditionalFieldDefinitionTest runs exactly those two; reason 'test class, used by no other test'; output says architecture rules not run.
```

### E9

met

#### Observations

```text
old: changed-tests-show old-scripts: no file outside docs/feature and docs/evolution names dev-test.sh or dev-test.ps1; both files are gone.
```

### E10

unmet

#### Observations

```text
break: my one live break, feature-proof story-6993-run-the-tests-of-what-changed break 2 BaseClass: ProbeTimedOut, ended at the declared 60 s timeout before any result. breaks 2 lists five breaks. I saw no break run and no matching unbroken run, only the recorded results. git status of the checkout empty afterwards.
```

```text
docs: changed-tests-show documents shows recorded runs from the feature's s2-breaks.json (BaseClass 7 failed of 8, PartialClass 38 of 111, Helper 2 of 18320, Csv 1 of 18320, Plain 28 passed; each with exit code, seconds to start, test seconds, load) and excerpts of CLAUDE.md, test-writing SKILL.md and ARCHITECTURE.md describing -Changed: changed classes or folder, whole fast set, no test when no backend file changed.
```

observation_gap

#### Waiver

None.

### E11

met

#### Observations

```text
docs: changed-tests-show documents shows recorded runs from the feature's s2-breaks.json (BaseClass 7 failed of 8, PartialClass 38 of 111, Helper 2 of 18320, Csv 1 of 18320, Plain 28 passed; each with exit code, seconds to start, test seconds, load) and excerpts of CLAUDE.md, test-writing SKILL.md and ARCHITECTURE.md describing -Changed: changed classes or folder, whole fast set, no test when no backend file changed.
```

### E12

met

#### Observations

```text
ci: ci-test-timings-switch-show for off and OFF: every timings extract/upload step, Check test-time budget and the Test-time budget script job skipped, frontend per-test limit off; Build Backend, Test Backend, Build Frontend still run. For empty, on, false: all tracking runs, limit on. Local evaluation assuming a green push, not a GitHub run.
```

### E13

met

#### Observations

```text
pack: package-targets-show: package-app asks and uses win-x64 linux-x64, macOS job asks and uses osx-arm64, both build Lighthouse.Shipped.slnf (Backend + two Migrations projects, no test project); ci_backend and ci_sonar_gates build the whole backend folder. It also shows a recorded old/new publish comparison (2026-12-28, Linux): linux-x64 18/18, osx-arm64 19/19, win-x64 23/23 files, no difference in names or content; wwwroot not built.
```
