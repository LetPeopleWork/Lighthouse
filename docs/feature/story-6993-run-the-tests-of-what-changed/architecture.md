# Architecture brief: story\-6993\-run\-the\-tests\-of\-what\-changed

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
One owner per fact. The fast filter stays one literal in Test-Fast.ps1. What counts as backend stays BACKEND_REGEX in path-classifier.sh; the command reads it from there and holds no copy.
```
Governed slices: S1

#### D2

```text
The PowerShell scripts, shell scripts and workflow files keep their script form; no classes are introduced for them. The project's object-oriented paradigm applies to the C# tests that change.
```
Governed slices: S1, S2, S3

#### D3

```text
No model checking and no generated properties. The choice has no state, no order of steps and nothing that runs at the same time. Each rule is a closed row, shown by one made-up case.
```
Governed slices: S1

#### D4

```text
Each slice has an oracle file of its own. No later slice edits an earlier slice's oracle or support.
```
Governed slices: S1, S2, S3

#### D5

```text
The final examination uses five commands: changed-tests-show (new, S1), feature-proof with this feature's name (existing, its data comes with S2), ci-test-timings-switch-show (new, S3), package-targets-show (new, S4) and test-selection-show (existing, shows that the CI path rules still answer as before).
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
No production code changes. New tests start no web host and no container.
```
Governed slices: S1, S2, S3

#### K2

```text
The command never reaches a real tracker, a web host or a container: every dotnet test it starts carries the whole fast filter, whatever was chosen.
```
Governed slices: S1

#### K3

```text
Not chosen by module: a changed production file runs the whole fast set, inside a module or outside.
```
Governed slices: S1

#### K4

```text
More than 100 filter terms run the whole fast set. 100 terms or fewer keep the choice.
```
Governed slices: S1

#### K5

```text
Each check script prints one line per case with its name and passed or failed, then the totals, and ends with a code other than 0 when a case failed. A missing file or an error in the set-up is printed as set-up failed, apart from a failed case.
```
Governed slices: S1, S2

#### K6

```text
Code and scripts carry no story, decision or slice ids in comments.
```
Governed slices: S1, S2, S3

#### K7

```text
Examine commands run in a bare environment: they set HOME and the path to their tools themselves, change nothing in the checkout, and need well under five minutes.
```
Governed slices: S1, S3

#### K8

```text
Prose in CLAUDE.md, ARCHITECTURE.md, the skills, the commands and docs is checked by review. No test pins its wording.
```
Governed slices: S1, S2, S3

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
For a developer or agent: Lighthouse.Backend/Test-Fast.ps1 -Changed [-Since <commit>] [-WhatIf]. For CI: the repository variable LIGHTHOUSE_TEST_TIMINGS, read by the workflows.
```

#### Driven ports

```text
git, asked by Test-Fast.ps1 which files changed
```

```text
dotnet test, started by Test-Fast.ps1 with the joined filter
```

```text
Test-Fast.ps1 calls Choose-BackendTests.ps1 and never the other way round. The choice knows neither git nor dotnet. The workflows know the variable; the scripts in Scripts/test-timings do not.
```

#### Failures

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Scripts\/test\-selection\/Choose\-BackendTests\.ps1

Create

```text
The choice: changed files and texts of test files in, the choice and its reasons out
```

Lighthouse\.Backend\/Test\-Fast\.ps1

Extend

```text
The switches, the questions to git, the joined filter, the printing, the exit codes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/lighthouse\.runsettings

Extend

```text
TreatNoTestsAsError under RunConfiguration
```

Scripts\/test\-selection\/dev\-test\.ps1

Extend

```text
Deleted
```

Scripts\/test\-selection\/dev\-test\.sh

Extend

```text
Deleted
```

Scripts\/test\-selection\/path\-classifier\.sh

Extend

```text
The first comment no longer names dev-test.sh; the patterns stay as they are
```

Scripts\/test\-selection\/test\-path\-classifier\.sh

Extend

```text
The first comment no longer names dev-test.sh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
LiveSuiteSelection loses its row for dev-test.ps1
```

\.github\/workflows\/ci\_changes\.yml

Extend

```text
One step runs the checks of the choice with pwsh, beside the test of the path classifier
```

\.github\/workflows\/ci\.yml

Extend

```text
Scripts/test-selection/** joins the paths that start CI
```

docs\/ci\-learnings\.md

Extend

```text
The rule on a new real-API suite no longer asks to mirror it in dev-test
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
Writes the command changed-tests-show
```

\.nwave\/examine\.json

Extend

```text
Declares changed-tests-show
```

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

#### Verification

```text
pwsh -NoProfile -File Scripts/test-selection/test-choose-backend-tests.ps1
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~Architecture.TestSelectionClauseTest|FullyQualifiedName~LiveSuiteSelection_NoLongerKnowsTheOldConnectorFolders)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
bash Scripts/test-selection/test-path-classifier.sh
Scripts/examine/examine-feature changed-tests-show Lighthouse.Backend/Lighthouse.Backend.Tests/Architecture/TestSelectionClauseTest.cs
Scripts/examine/examine-feature changed-tests-show no-match
Scripts/examine/examine-feature changed-tests-show old-scripts
actionlint .github/workflows/ci.yml .github/workflows/ci_changes.yml
Scripts/examine/examine-feature changed-tests-show mixed
Scripts/examine/examine-feature changed-tests-show since
Scripts/examine/examine-feature changed-tests-show no-build
Scripts/examine/examine-feature changed-tests-show since-without-changed
Scripts/examine/examine-feature changed-tests-show nothing-to-run
Scripts/examine/examine-feature changed-tests-show failing-test
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs

None.

None.

#### Public oracle

```text
Give Choose-BackendTests made-up changed files and made-up texts of test files, one case per rule: a test class nobody else names, several classes in one file, a file named differently from its class, a nested, a generic and a parametrised class, a file used only in its folder, a file used outside it, a partial class, a base class, a use that only a chain of names shows, a name in a comment only, a name in Architecture only, each shared folder, a file with an extension method, a deleted file, production code, a data file, a file outside the backend that counts as backend, docs, frontend and end-to-end files, a file nobody can place, a class outside the fast set, several files together, 100 and 101 terms, and no file.
```

```text
Each case answers with what the approved rule says: the terms of the changed classes, the term of the folder, the whole fast set, or nothing to run, and for each changed file its reason. Beside it, the text checks pass: Test-Fast.ps1 joins the choice in brackets and with & to the fast filter, the run settings turn a run without a match into a failure, and the places that hold the CI clause are the workflow and test-build-filter.sh alone.
```

```text
A helper used in another folder, directly or through a base class, runs only its own folder; an unknown file runs nothing; a chosen class is joined without brackets or with |, so it can leave the fast filter; or the settings line is missing, so a run without a match ends with 0.
```

##### Promises

P1

P2

P3

P4

P5

P6

P9

#### Prefactoring

None.

#### Records

##### Decisions

```text
Choose-BackendTests.ps1 holds one function, Choose-BackendTests, without side effects. In: the changed paths relative to the repository root, the texts of the current test files by path, and the backend pattern. Out: one object with the reason per changed file, what runs (nothing, chosen terms, or the whole fast set), the filter terms, and the classes that are not run. A changed test path without a text is a deleted file.
```

```text
What a changed file runs. A file in Lighthouse.Backend that is no .cs file of the test project: whole fast set. A file elsewhere that matches BACKEND_REGEX: whole fast set. TestHelpers, TestDoubles, Factories, PlacementFixtures, a file without tests directly in the project folder, a file with an extension method: whole fast set. A test file used outside its folder: whole fast set. A test file used only in its folder or below: all tests of that folder. A file with tests that no other test file names: each class it declares. A deleted test file: nothing, printed. Docs, frontend and end-to-end files: nothing, printed. Any other file: whole fast set. Several files add up, and one that needs the whole set decides for all.
```

```text
Used means named in the text, along a chain: files that name an outermost type of the changed file, files that name a type of those files, and so on. Comment lines do not count. Names in Architecture do not count for files outside Architecture. Class and namespace come from the text, not from the path.
```

```text
A class term is FullyQualifiedName~<namespace>.<class> without a dot at the end, because a parametrised class is not found with it. A folder term ends with a dot.
```

```text
A changed class outside the fast set shows itself in the text by the base class IntegrationFixture or a category attribute. It is printed as NOT RUN with the command to run it by name; a live tracker test is printed as live tracker test, run it on purpose.
```

```text
-Changed compares the working tree with HEAD: staged, unstaged and untracked files, not ignored ones. With -Since <commit> it compares with git merge-base of that commit and HEAD. A renamed file is one deleted and one added file. The texts come from the test project's source files, never from bin or obj.
```

```text
Exit codes of -Changed. 0: tests ran and passed. 2: nothing changed, or no changed file has a test to run, with the words No test ran; an unknown commit or no common history, named before the build; -Changed with -NoBuild; -Since without -Changed. Otherwise the code of a failed dotnet test, never 0. With -WhatIf, 0 means only that the choice was printed, also when it is empty. Code 2 must not go through Write-Error, which ends the script with 1.
```

```text
The choice is printed before the build: the number of changed files and what they are compared with, one line per file with its reason, Runs, and Not run. When a choice leaves the architecture rules out, the line says: Not run: the architecture rules, also those that check tests. Without -Changed the script behaves as today.
```

```text
TestSelectionClauseTest: EveryPlaceHoldsTheSameText loses its two dev-test rows, its comment and the parameter for the count of modes, which is 1 everywhere. Two text checks join: the joined filter, and the line in the run settings.
```

```text
Examine command changed-tests-show makes a throwaway copy of the committed state (git clone --shared into a temporary folder, about one second), changes the named files there, runs the copy's Test-Fast.ps1 -Changed -WhatIf, prints its output and exit code, and removes the copy. It can also stage the change, delete a file, add a new one, change nothing, commit the change and ask with -Since, and pass an unknown commit. changed-tests-show no-match runs dotnet test on the project with a filter that matches nothing, prints the message and exit code, and succeeds only when that run failed for that reason. changed-tests-show old-scripts lists each file outside docs/feature and docs/evolution that names dev-test.sh or dev-test.ps1, and succeeds only when there is none.
```

```text
changed-tests-show has two asks about which changes count, both in the throwaway copy and with -WhatIf. mixed: one test file changed and staged, one changed and not staged, one new and untracked, in one call; it succeeds only when the output names all three. since: a made-up history in which the other side changed a production file after the branch left it, and the branch committed a change to a test file and holds one more change that is not committed; it asks with -Since for the other side's latest commit, and succeeds only when the output names the two changes of the branch and not the file the other side changed.
```

```text
changed-tests-show has four asks about the exit code, in the throwaway copy and without -WhatIf, because -WhatIf runs nothing in any case. Each puts a stand-in for dotnet first on the path, which notes every call and says in its output that it is a stand-in, so an ask takes seconds. Each prints the output, the exit code and whether dotnet was started. no-build asks -Changed -NoBuild, and since-without-changed asks -Since alone; both have a changed test file, and succeed only when the code is 2 and dotnet was never started, printed as: no test ran. nothing-to-run changes only a file under docs, and succeeds only when the command says No test ran, the code is 2 and dotnet was never started. failing-test changes a test file and lets the stand-in end as dotnet test does when a test fails, with code 1; it succeeds only when dotnet was started with the joined filter and the command's code is not 0. A failing test in a real run is seen in S2: each deliberate break runs the real command and must end with a failure.
```

##### Constraints

None.

##### Reuse

Test\-Fast\.ps1

Lighthouse\.Backend\/Test\-Fast\.ps1\:36

Extend

```text
The script people use already owns the fast filter. A script beside it would be a second place for that filter.
```

BACKEND\_REGEX

Scripts\/test\-selection\/path\-classifier\.sh\:10

Reuse

```text
It already says what counts as backend for CI. A copy could drift, as the one in dev-test.ps1 did.
```

Choose\-BackendTests

Scripts\/test\-selection\/Choose\-BackendTests\.ps1

CreateNew

```text
Nothing maps a changed test file to its tests. dev-test chose by tracker connector, could select live tests, and is removed.
```

TestSelectionClauseTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs\:12

Extend

```text
It already pins how the selection strings read, the fast filter included.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y1

Stressor

```text
A test uses the changed file and the text does not show it
```

```text
Doubt runs more, never less: used outside the folder, an extension method, a shared folder or a file nobody can place runs the whole fast set
```

```text
More tests run than needed
```

```text
A pass is shown while a test that uses the changed file was silently left out
```

```text
The architecture rules are not run for a choice outside Architecture; this is printed, and they run at the end of the slice
```

Choose\-BackendTests

###### Y2

Bypass

```text
dotnet test is started by hand or in CI with a filter that matches nothing
```

```text
The project's run settings make that run fail
```

```text
A CI job that matched no test without anyone noticing turns red
```

```text
Exit code 0 without a test
```

```text
A tracker category that matches nothing beside other tests stays unnoticed, as today; an IDE that ignores the settings file
```

lighthouse\.runsettings

##### Architectural tests

###### T1

```text
Whatever is chosen stays inside the fast filter, and a run without a match fails, for every dotnet test run of the project
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~Architecture.TestSelectionClauseTest|FullyQualifiedName~LiveSuiteSelection_NoLongerKnowsTheOldConnectorFolders)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S2

#### Targets

docs\/feature\/story\-6993\-run\-the\-tests\-of\-what\-changed\/evidence\/s2\_breaks\.py

Create

```text
Applies a named break, runs the command, records and prints the result, puts the file back
```

docs\/feature\/story\-6993\-run\-the\-tests\-of\-what\-changed\/evidence\/s2\-breaks\.json

Create

```text
The recorded runs, written by s2_breaks.py and never by hand
```

CLAUDE\.md

Extend

```text
Names -Changed for the work inside a slice, -WhatIf first, and when the run needs the heavy-run lock
```

\.claude\/skills\/test\-writing\/SKILL\.md

Extend

```text
The fast cycle names the command
```

ARCHITECTURE\.md

Extend

```text
What the contracts buy CI: nothing chooses tests by module, why, and that #6302 did not build it
```

docs\/feature\/story\-6993\-run\-the\-tests\-of\-what\-changed\/feature\-delta\.md

Extend

```text
Real run times replace the estimate
```

docs\/feature\/story\-6993\-run\-the\-tests\-of\-what\-changed\/evidence\/s2\-check\-the\-breaks\.ps1

#### Verification

```text
pwsh -NoProfile -File docs/feature/story-6993-run-the-tests-of-what-changed/evidence/s2-check-the-breaks.ps1
Scripts/examine/examine-feature feature-proof story-6993-run-the-tests-of-what-changed breaks 2
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the recorded runs of the four deliberate breaks, one each in a base class, in one part of a partial class, in a helper used outside its folder and in a csv file, and ask today's Choose-BackendTests again for each changed file with the real test sources
```

```text
All four kinds are recorded once. Each run was made through Test-Fast.ps1 -Changed, ended with a failure, and names at least one red test that is declared in a file other than the changed one. The choice made today for the changed file is the recorded one and contains that red test. The seconds of each run are recorded.
```

```text
A break is not recorded; the only red test sits in the changed file itself; or the choice is too narrow to contain the red test
```

##### Promises

P7

#### Prefactoring

None.

#### Records

##### Decisions

```text
Before the slice the oracle fails because no break is recorded. It runs no dotnet test itself, so it stays a matter of seconds; the real runs are made by s2_breaks.py. A choice rule that later becomes too narrow for one of the four breaks turns it red.
```

```text
s2_breaks.py keeps the form the existing examine command feature-proof reads: a list whose rows start with an id and a description in double quotes, ids as arguments. For each break it refuses when the tree holds other changes that would widen the choice, changes the file, runs Test-Fast.ps1 -Changed, prints the choice, the red tests and the seconds, writes the record, and puts the file back also after an error.
```

```text
The breaks in the helper used outside its folder and in the csv file run the whole fast set, so these two go through .claude/scripts/heavy-run.sh. The breaks in the base class and in the partial class are chosen so that they run a folder; an examiner can repeat them live with feature-proof break 2.
```

```text
The record also holds the seconds of one run of a single class and of one run of the whole fast set, each from start to end.
```

```text
The documents say: use -Changed while working and -WhatIf first, because a run of the whole set or of Architecture takes the heavy-run lock and a run of a few classes does not. -Changed is no gate.
```

##### Constraints

None.

##### Reuse

feature\-proof

Scripts\/examine\/build\-examine\-commands\:2052

Reuse

```text
It already lists and repeats the deliberate breaks of a feature from its evidence folder
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y3

Bypass

```text
The record is written by hand instead of by a run
```

```text
The oracle asks today's choice again and finds the red test in the sources
```

```text
The seconds are taken as recorded
```

```text
A break that turns nothing red is recorded as found
```

```text
The reviewer repeats at least one break with feature-proof
```

Reviewer of the slice

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

\.github\/workflows\/ci\_backend\.yml

Extend

```text
Condition on the three steps for the timings
```

\.github\/workflows\/ci\_frontend\.yml

Extend

```text
Condition on the three steps for the timings, and the limit per test
```

\.github\/workflows\/ci\_checks\.yml

Extend

```text
Condition on the job Test-time budget script
```

Scripts\/examine\/ci\-test\-timings\-switch\-show\.mjs

Create

```text
Reads the three workflows and shows what runs for a value of the variable
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
Writes the command ci-test-timings-switch-show
```

\.nwave\/examine\.json

Extend

```text
Declares ci-test-timings-switch-show
```

docs\/ci\-learnings\.md

Extend

```text
What the switch does
```

docs\/product\/architecture\/adr\-237\-test\-time\-budget\-guard\.md

Extend

```text
A line on what the switch does; the decision itself stays
```

CLAUDE\.md

Extend

```text
No new timings while the switch is off; use the last run that has them
```

\.claude\/commands\/afk\.md

Extend

```text
The same line where it reads the timings file
```

\.claude\/commands\/clean\-ci\.md

Extend

```text
The same line where it reads the timings file
```

\.github\/scripts\/test\-timings\-switch\.test\.mjs

#### Verification

```text
node --test .github/scripts/test-timings-switch.test.mjs
bash -c 'node --test .github/scripts/*.test.mjs'
actionlint .github/workflows/ci_backend.yml .github/workflows/ci_frontend.yml .github/workflows/ci_checks.yml
Scripts/examine/examine-feature ci-test-timings-switch-show off
Scripts/examine/examine-feature ci-test-timings-switch-show unset
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read every workflow and action file of the repository, and find each step and job that runs a script of Scripts/test-timings or uploads a test-timings file; then do the same on made-up workflow texts with one such step or job without the switch
```

```text
Each one found is skipped when LIGHTHOUSE_TEST_TIMINGS is off, by a condition of its own or of its job, and keeps its present condition otherwise. The limit per frontend test is off when the switch is off and follows LIGHTHOUSE_TIME_BUDGET otherwise. No step that runs tests or uploads the results of a failed run depends on the switch. A made-up step or job without the switch is named by file and step.
```

```text
One of the six steps or the job lacks the condition, the condition is turned round, a step added later lacks it, a test step carries it, or the search finds nothing and still passes
```

##### Promises

P8

#### Prefactoring

None.

#### Records

##### Decisions

```text
Extract and upload the timings, backend and frontend: if: always() && vars.LIGHTHOUSE_TEST_TIMINGS != 'off'. Check the budget: if: vars.LIGHTHOUSE_TEST_TIMINGS != 'off', which still skips it when the tests failed. The job Test-time budget script: its present condition in brackets, joined with && to the same test.
```

```text
The frontend's limit per test: LIGHTHOUSE_TIME_BUDGET is ${{ vars.LIGHTHOUSE_TEST_TIMINGS == 'off' && 'off' || vars.LIGHTHOUSE_TIME_BUDGET }}. The frontend already knows the value off.
```

```text
Unset or any other value is on, so a typing error keeps the checks running. The maintainer sets the variable in the GitHub settings; nothing in the repository sets it. What stays on: the tests, the upload of the test results of a failed run, and the check of the budget file in the pre-push hook.
```

```text
The skipped job blocks nothing: the packaging jobs ask only that no needed job failed.
```

```text
Examine command ci-test-timings-switch-show <value|unset> reads the three workflows as they are, fills the value into their conditions, and prints one line per job and step: its name and runs or skipped, and what the limit per frontend test becomes. It assumes a green push that changed backend and frontend, says so, and says that GitHub itself is asked only by a real run.
```

```text
The switch is compared without regard to case, as GitHub compares strings: OFF and Off switch the tracking off too. ci-test-timings-switch-show compares the same way.
```

##### Constraints

None.

##### Reuse

checkScannedYamlFiles

\.github\/scripts\/scanned\-yaml\-files\.mjs\:17

Reuse

```text
It already lists and reads every workflow and action file, and fails when a folder is missing
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y4

Stressor

```text
GitHub reads the condition differently from the local check
```

```text
actionlint accepts the expression, and unset stays as today
```

```text
The first run with the variable set to off is watched
```

```text
The tests are skipped
```

```text
Only a real run with the switch off proves it; the maintainer sets the variable after the slice is on main
```

Maintainer

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

\.github\/actions\/build\-backend\/action\.yml

Extend

```text
publish becomes a list of targets; restore, build, publish and the removal of the development settings follow it
```

Lighthouse\.Backend\/Lighthouse\.Shipped\.slnf

Create

```text
Names the app and the two migration projects
```

\.github\/actions\/package\-app\/action\.yml

Extend

```text
Asks for win-x64 linux-x64
```

\.github\/workflows\/ci\_package\-macos\-standalone\.yml

Extend

```text
Asks for osx-arm64
```

\.github\/workflows\/ci\_backend\.yml

Extend

```text
No longer passes publish: 'false', which would be an unknown target
```

\.github\/workflows\/ci\_sonar\_gates\.yml

Extend

```text
No longer passes publish: 'false', which would be an unknown target
```

\.github\/actions\/README\.md

Extend

```text
Says what publish takes and what an empty list builds
```

docs\/feature\/story\-6993\-run\-the\-tests\-of\-what\-changed\/evidence\/s4\_compare\_published\_files\.py

Create

```text
Publishes the old and the new way in throwaway copies and compares the files
```

docs\/feature\/story\-6993\-run\-the\-tests\-of\-what\-changed\/evidence\/s4\-published\-files\.json

Create

```text
The recorded result, written by the script and never by hand
```

Scripts\/examine\/package\-targets\-show\.mjs

Create

```text
Shows what each caller asks for and uses, and the recorded comparison
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
Writes the command package-targets-show
```

\.nwave\/examine\.json

Extend

```text
Declares package-targets-show
```

\.github\/scripts\/package\-targets\.test\.mjs

#### Verification

```text
node --test .github/scripts/package-targets.test.mjs
bash -c 'node --test .github/scripts/*.test.mjs'
actionlint .github/workflows/ci_backend.yml .github/workflows/ci_sonar_gates.yml .github/workflows/ci_package-macos-standalone.yml .github/workflows/ci_packageapp.yml
dotnet build -c Release Lighthouse.Backend/Lighthouse.Shipped.slnf
Scripts/examine/examine-feature package-targets-show
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read every workflow and action of the repository and the solution filter: which targets each caller of build-backend asks for, which artifacts/publish/<target> folders the same file uses afterwards, and which restore, build and publish commands build-backend gives to dotnet for that request. Ask build-backend also for nothing and for an unknown target. Then judge made-up callers: one that publishes a target it does not use, and one that uses a target it does not publish.
```

```text
Package App asks for win-x64 and linux-x64, the macOS job for osx-arm64, and each uses exactly what it asks for. Both restore and build the filter, which names the app and the two migration projects and no test project, and build it before they publish. Verify Backend and Sonar ask for nothing, and restore and build the whole solution and publish nothing. An unknown target fails before the build. Each target keeps its present publish options and loses appsettings.Development.json. Each made-up caller is named by file and target.
```

```text
Package App publishes osx-arm64 or the macOS job win-x64; one of the two builds the test project; Verify Backend or Sonar builds only the filter; the filter lacks a migration project; a target is misspelt and nothing is published without a failure; or the search finds no caller and still passes
```

##### Promises

P10

#### Prefactoring

None.

#### Records

##### Decisions

```text
The input keeps the name publish and holds targets separated by spaces: win-x64, linux-x64, osx-arm64. Empty is the default. Every other word fails before the restore and names the word and the known targets; so the old values true and false fail too, and every caller changes in the same commit.
```

```text
Empty list: restore and build ./Lighthouse.Backend, the whole solution, and publish nothing. With targets: restore and build the solution filter, then publish each target with the options it has today: a single file for win-x64, a single file with the native libraries inside for linux-x64, and today's options for osx-arm64.
```

```text
Lighthouse.Shipped.slnf lies beside Lighthouse.sln. dotnet restore and build of the folder still take the whole solution when a filter lies there. It names Lighthouse.Backend, Lighthouse.Migrations.Sqlite and Lighthouse.Migrations.Postgres. The app takes the two migration DLLs from Lighthouse.Backend/Migrations, where the build of the migration projects copies them and git ignores them; so on a new checkout the filter must be built before the publish.
```

```text
The oracle reads the files as they are and has no helper file that does not exist yet, so on today's files it fails for the behaviour: Package App also publishes osx-arm64, the macOS job also win-x64 and linux-x64, and both build the test project.
```

```text
The comparison takes the restore, build and publish commands out of build-backend/action.yml and never holds a copy of them. Old and new use the same commit; for the old way only build-backend/action.yml and the callers' request come from the commit before the slice. Each publish starts in a new copy without build output, and all copies lie one after the other at the same path, so neither the path nor the commit id causes a difference. The new way runs as two copies, win-x64 linux-x64 and osx-arm64, because the two jobs share nothing. The frontend's files are the same in all copies or left out of all, and the record says which.
```

```text
The comparison records for each target the number of files, the files only in the old and only in the new output, and each file whose content differs with both sizes and checksums. It ends with a failure when anything differs. Single-file bundles may differ for harmless reasons such as a path or a build id. The script ignores nothing by itself: a difference stays in the record, together with what differs inside the bundle and why it is harmless, and the reviewer judges it.
```

```text
The comparison is not among the verification commands: it builds and publishes several times and takes long. It runs once before the slice is reviewed, and again when build-backend or the filter changes after that.
```

```text
Examine command package-targets-show prints for each caller of build-backend what it asks for, what it uses and whether it builds the filter or the whole solution, then the projects in the filter, then the recorded comparison per target with every difference. It builds nothing. feature-proof does not fit: its actions show removed tests, id tables and deliberate breaks. The command says that only a real CI run shows that the macOS package works.
```

```text
Given up: a test project that does not compile no longer stops Package App. Verify Backend finds it, and the standalone packages wait for that job.
```

##### Constraints

```text
No production code and no project file changes. The published files stay the same. The publish output stays in artifacts/publish/<target> at the repository root.
```

```text
Code and scripts carry no story, decision or slice ids in comments. The examine command runs in a bare environment, sets HOME and the path to its tools itself, and changes nothing in the checkout.
```

##### Reuse

build\-backend

\.github\/actions\/build\-backend\/action\.yml\:1

Extend

```text
It already owns how the backend is built and published for all four callers. A second action would hold the publish options twice.
```

checkScannedYamlFiles

\.github\/scripts\/scanned\-yaml\-files\.mjs\:17

Reuse

```text
It already lists and reads every workflow and action file, and fails when a folder is missing
```

Lighthouse\.Shipped\.slnf

Lighthouse\.Backend\/Lighthouse\.Shipped\.slnf

CreateNew

```text
The repository has no solution filter. Building the app project alone leaves out the migration projects, which nothing in it refers to.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
The CI jobs Package App, Package macOS Standalone, Verify Backend and the Sonar analysis, each of which calls the composite action .github/actions/build-backend
```

###### Driven ports

```text
dotnet restore, build and publish, started by build-backend
```

```text
Each caller names the targets it ships. build-backend knows how a target is published and never who asks for it.
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y5

Stressor

```text
The shipped app changes unnoticed
```

```text
The same files with the same content for all three targets
```

```text
A difference inside a single-file bundle that is recorded and explained
```

```text
A file is missing or added, or a difference is left out of the record
```

```text
The comparison runs on Linux; only CI shows that the macOS job builds and that its package works
```

Host of the Story

###### Y6

Bypass

```text
Migration DLLs of an earlier build lie in Lighthouse.Backend/Migrations
```

```text
The comparison starts each publish in a new copy without them
```

```text
A developer's own checkout holds them
```

```text
The proof passes only because old DLLs were there
```

```text
None in CI on GitHub's machines; the self-hosted Mac checks out anew, which removes ignored files
```

s4\_compare\_published\_files\.py

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
