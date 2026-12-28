# Acceptance brief: story\-6993\-run\-the\-tests\-of\-what\-changed

## Slices

### S1

##### Covers

P2

```text
A changed test file that no other test file names: in a folder, directly in the project folder, with several classes, with a name and folder unlike its class and namespace, with nested, generic or parametrised classes.
```

```text
Only the classes it declares run, each found by namespace and class name without a dot at the end.
```

```text
A developer who changed one test gets its answer in seconds, and no changed test class is missed.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a test class no other test names runs alone\" to \"a parametrised class is found by its name without the parameters\"

```text
A type without tests that shares the file with a test class gives a further term, or is dropped from the terms. A class whose name starts like the changed one may run too; the design accepts that. Catches, case by case: a dot after the class, which finds no parametrised test; every root file treated as shared; only the first class taken; namespace from the folder; class from the file name; a nested name treated as a use; type parameters or constructor parameters kept in the term.
```

###### Obligations

None.

##### Covers

P2

```text
A changed test class whose name stands elsewhere only inside a longer name, in comment lines, or in the architecture rules.
```

```text
It counts as unused, and only the changed class runs.
```

```text
A mention that is no use does not turn seconds into minutes.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a longer name that starts the same is no use\"\, \"a name in a comment line is neither a use nor a class\"\, \"a name in the architecture rules is no use for a test outside them\"

```text
A name in a comment at the end of a code line, in a block comment without slashes, or in a string counts as a use. That runs more, never less. Catches: names compared as parts of words; comment lines read as code, also as the declaration of a class; the lists of test names in the architecture rules taken as uses.
```

###### Obligations

None.

##### Covers

P2

```text
A changed helper, base class or part of a split class that is used only in its own folder or below, also inside the architecture rules, and a folder that holds a class in a namespace of its own.
```

```text
All tests of that folder and the folders below run, named once.
```

```text
A change to a helper also runs the tests that depend on it.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a helper used beside it and below it runs its folder\"\, \"a folder runs whole\, also a class in a namespace of its own\"\, \"a base class with tests of its own runs the classes that inherit them\"\, \"two changed parts of one class run their folder\, named once\"\, \"a helper of the architecture rules runs those rules\"

```text
A hosted class of the folder that did not change is not named; the design asks that only for changed ones. Catches: a folder below taken as another folder; tests of the folder left out because their namespace differs, as in the folder Data today; a base class with tests run alone; the same term twice; uses inside the architecture rules ignored.
```

###### Obligations

None.

##### Covers

P2

```text
A changed file used in another folder: in one whose name starts the same, in the folder above, only through two base classes, through an enum, record, interface or struct beside its test class, or by a class that inherits its tests.
```

```text
The whole fast set runs, and the file is given as used outside its folder.
```

```text
A change that can break tests elsewhere is never answered by its own folder or class alone.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a helper used in another folder runs the whole fast set\, also when that folder starts with the same name\"\, \"a file used from the folder above it runs the whole fast set\"\, \"a helper that reaches another folder only through two base classes runs the whole fast set\"\, \"a test file whose enum another folder uses runs the whole fast set\" \(and sealed record\, interface\, readonly struct\)\, \"a base class with tests that another folder inherits runs the whole fast set\"

```text
A test uses the file in a way its text does not show, apart from an extension method; or a chain longer than three steps is cut. Catches: folders compared without the closing slash; the folder above taken as inside; the chain cut after two steps; a kind of type or a modifier not recognised; only the first type or only test classes looked up; a file with tests that never runs more than its folder.
```

###### Obligations

None.

##### Covers

P2

```text
A changed file in each of the four shared folders, a helper directly in the project folder, a file without tests that nobody names, and an extension method in a helper and beside tests.
```

```text
The whole fast set runs, and the file is given as a shared helper.
```

```text
A change to something any test may depend on without naming it runs every fast test.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"anything in TestHelpers runs the whole fast set\" \(and TestDoubles\, Factories\, PlacementFixtures\)\, \"a helper directly in the project folder runs the whole fast set\"\, \"an extension method runs the whole fast set\, because its callers never name its class\"\, \"an extension method beside tests runs the whole fast set too\"\, \"a file without tests that nobody names runs the whole fast set\"

```text
An extension member in the newer block form is not seen; the test sources hold none today. Catches: one of the four folders forgotten; a root helper judged by its users; a set-up class for a folder that runs nothing; extension methods looked for only in files with, or only in files without tests, or judged by the name of their class.
```

###### Obligations

None.

##### Covers

P3

```text
Changed production code, a data file of the test project, a frontend file that counts as backend, a docs file that a made-up pattern calls backend, and a file nobody can place.
```

```text
The whole fast set runs, with production code, other backend files and unknown files told apart.
```

```text
A change outside the tests, or one the command does not understand, always runs every fast test.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"production code runs the whole fast set\"\, \"a data file of the test project runs the whole fast set\"\, \"a frontend file that counts as backend runs the whole fast set\"\, \"what counts as backend is decided by the pattern handed in\"\, \"a file nobody can place runs the whole fast set\"

```text
The command hands over another pattern than the one CI uses. Catches: a file kind that runs nothing; a copy of the backend pattern inside the function; the present pattern not working in PowerShell.
```

###### Obligations

None.

##### Covers

P2

P5

```text
Changed docs, a text file at the top of the repository, frontend and end-to-end files, a deleted test file, a deleted file of a shared folder, and no changed file at all.
```

```text
Nothing runs, and each file has its reason: not counted as backend, or deleted.
```

```text
The developer reads that no test ran and why, instead of waiting for tests the change cannot affect.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"docs\/ci\-learnings\.md runs nothing\" \(and ARCHITECTURE\.md\, one frontend and one end\-to\-end file\)\, \"a deleted test file leaves nothing to run\"\, \"a deleted file of a shared folder leaves nothing to run\"\, \"no changed file leaves nothing to run\"

```text
Another file at the top of the repository, such as the licence, is taken as docs. Catches: one of the areas taken as unknown; a deleted file, also one of a shared folder, or an empty change that runs everything.
```

###### Obligations

None.

##### Covers

P9

```text
A changed class on the hosted base class, directly or through another class; a class marked with the hosted category or one of the five tracker categories; a tracker class on the hosted base class; a class with any other category; a file with one fast and one live class; a class with one hosted test among fast ones.
```

```text
Classes outside the fast set are named as not run, a tracker test as live. Every fast class still runs and is not named as not run.
```

```text
A changed test that this command cannot run is named, so nobody believes it passed, and nobody starts a live test by accident.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"a class on the hosted base class is named as not run\" to \"a class with one hosted test among fast ones runs\, and is not named as not run\"

```text
The single hosted test inside a fast class is not named, and a changed hosted class in a file that others use is not checked. Catches: only a direct base class seen; one of the six categories forgotten; a tracker test not marked live, also when its base class says hosted; every category taken as outside; one marked class or test hiding the fast ones beside it, or naming their class as not run.
```

###### Obligations

None.

##### Covers

P2

P4

P9

```text
Several changed files together: ones that need a class, a folder, nothing and a hosted class; then the same with production code in the middle; then 100 and 101 chosen classes.
```

```text
What they need adds up. One file that needs everything decides for all, wherever it stands. 100 classes keep the choice, 101 run the whole fast set. Each changed file has its reason, and a hosted class stays named as not run.
```

```text
A larger change is answered as completely as each of its files alone, and the reason for every file can be read.
```

##### Disposition

Tested

Scripts\/test\-selection\/test\-choose\-backend\-tests\.ps1

cases \"several changed files run what each of them needs\"\, \"one file that needs the whole fast set decides for all\, and a hosted class is still named as not run\"\, \"100 terms keep the choice\"\, \"101 terms run the whole fast set\"

```text
The answer does not say that the number of classes was the cause of a whole run, because the design declares no such field. Catches: the first or the last file deciding alone; files counted instead of classes; a limit one too low or too high; hosted classes forgotten when everything runs.
```

###### Obligations

None.

##### Covers

P9

P5

```text
Every filter the fast script hands to the test run, and its fixed filter.
```

```text
Each is the fixed filter itself, or the choice in one pair of brackets joined to it with "and". At least one carries a choice. The fixed filter leaves out hosted and tracker tests.
```

```text
Whatever was changed, the command cannot reach a real tracker, a web host or a container.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestSelectionClauseTest\.cs

ChosenTestsStayInsideTheFastFilter\, TheFastScriptLeavesOutIntegrationAndEveryConnector

```text
The script starts a test run without any filter, or hides the option for it in another variable. The examination asks mixed and failing-test show the filter really used. Catches: brackets missing; joined with "or"; two bracket groups; a further term behind the fixed filter or added later; a second run with the bare choice; a joined filter that is built and never used.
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
Staged, unstaged and untracked changes in one call; changes since the branch left another commit, whose side changed a file too; a renamed file and an unknown starting point.
```

```text
The command takes the uncommitted changes, or those since the branch left the named commit, and refuses an unknown commit before the build.
```

```text
The developer does not have to list the changed files.
```

##### Disposition

NotTested

```text
The oracle hands changed files to the function and asks no git, as the design decides. The questions to git live in the fast script, and the design gives them to the examination command changed-tests-show: its asks mixed and since, and its form with an unknown commit, each in a throwaway copy. That command is a production target of this slice.
```

nw\-user\-examiner

##### Covers

P4

P5

```text
The command asked to print its choice only; refused together with skipping the build; given a starting commit without asking for the changed tests; a change that leaves no test to run; and a chosen test that fails.
```

```text
The choice and its reasons are printed before the build. Printing only runs nothing. The two refusals and the empty choice end with code 2 and start no test run. A failed test never ends with code 0.
```

```text
The developer sees what will run and why, and never takes a refused, empty or failed run for a pass.
```

##### Disposition

NotTested

```text
Printing and exit codes live in the fast script, outside the function the oracle calls. The design gives them to the examination command changed-tests-show: its form with a file for the printing, its asks no-build, since-without-changed, nothing-to-run and failing-test for the exit codes, and no-match for a real run without a test.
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
Off in any letter case skips it; any other value leaves its present condition: making and uploading timings also after failed tests, the budget check only after passed tests, the script job only for a backend or frontend change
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

None.
