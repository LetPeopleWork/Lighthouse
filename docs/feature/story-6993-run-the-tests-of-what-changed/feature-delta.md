# Story 6993: run only the backend tests of what changed

ADO Story #6993, tagged Continuous Improvement, no parent Epic. Size: M. Behaviour-free; no production code.

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | When only tests changed, the command runs the changed test classes. When a shared test helper changed, it runs the whole fast set. This adds to the Story. | 2026-12-27 |
| M2 | `Scripts/test-selection/dev-test.ps1` and `dev-test.sh` are removed. `path-classifier.sh` stays, because CI uses it. | 2026-12-27 |
| M3 | One repository variable on GitHub switches all test-time tracking in CI off and on. It stays on for now. This is a slice of this Story, although it is about CI and not about choosing tests. | 2026-12-27 |
| M4 | The command does not choose tests by module. A changed production file runs the whole fast set. Choosing by module would save 1 to 1.5 minutes on one change in ten. If the modules become assemblies of their own later, that brings the separation of their tests, with the acceptance tests most likely in an assembly of their own. This replaces that part of the Story. | 2026-12-27 |
| M5 | A test helper used only inside its own folder runs that folder. A helper used outside its folder runs the whole fast set. This makes M1 exact. | 2026-12-27 |
| M6 | A filter that matches no test fails, for every `dotnet test` run of the project. | 2026-12-27 |
| M7 | The design and its slices are approved. | 2026-12-27 |
| M8 | Rigor: S1 `thorough`, S2 and S3 `standard`. | 2026-12-28 |
| M9 | The backend tests in CI are not split by what they need. After Story 6995 the backend job takes 13.6 min, while the path SBOM, Package App, SQLite end-to-end tests takes 15.5 min (one run, 52362056883), so a split would not shorten a green run. | 2026-12-28 |
| M10 | New slice S4: Package App builds only what it ships. It no longer compiles the test project and no longer publishes `osx-arm64`, which it never uploads. Its short design needs approval before it is built. | 2026-12-28 |
| M11 | The design of S4 is approved, for Package App and the macOS job, with rigor `thorough`. | 2026-12-28 |
| M12 | Less test work, because CI still runs every test. The PowerShell check keeps one case per rule, about 15. S4 gets one small check and the comparison of the published files. Tests get no review of their own: one review per slice, after it is built, covers its tests as well. | 2026-12-28 |
| M13 | The documents name only the rule of `-Changed` (the changed classes or their folder, the whole fast set when that is not enough, nothing when no backend file changed) and point to `-WhatIf`. They list no cases, because such a list becomes wrong when the rules change. | 2026-12-29 |

## DISCUSS (2026-12-27)

### Who and why

A developer or agent gets an answer while working, without running the tests of modules they did not touch.

### What is true today

The last 999 backend commits, as a stand-in for working changes:

| Changed | Commits | Share |
|---|---|---|
| Only tests | 538 | 54 % |
| Production code outside the modules (API 188, Models 107, Services 82, ...) | 311 | 31 % |
| Production code in modules only | 141 | 14 % |
| Platform, with or without modules | 9 | 1 % |

- About 190 of the commits with only tests change a helper used outside its folder, or a data file. DESIGN measured this by who uses
  the changed file; the first count looked only at the folder `TestHelpers` and gave 30.
- 130 of the 141 module commits touch one module; 14 of them touch `Contracts`.
- Acceptance folders are named after features, not modules, and most name several modules. A folder name does not say
  which module a scenario belongs to.
- In CI the architecture rules are 3,075 tests and 313 s of the 1,339 s summed time of the tests without a category.
- `Scripts/test-selection/dev-test.ps1` and `.sh` already choose tests from a diff, but by tracker connector, and they
  can select live tracker tests. The path patterns in the PowerShell version have drifted from `path-classifier.sh`.
- `ARCHITECTURE.md` says that choosing tests by module is the work of ADO #6302. That Story is closed and was about slow CI.

### Promises

The handoff numbers them anew: the two dropped promises are gone, the switch is P8, "outside the fast set" is P9 and Package App is P10.

| # | Promise | Status |
|---|---|---|
| P1 | Takes the uncommitted changes, or the changes since a given commit. | Confirmed (Story) |
| P2 | A changed module runs its unit tests, its acceptance scenarios and the architecture rules that concern it. | Dropped (M4) |
| P3 | Changed `Contracts` also run the tests of the modules that use them. | Dropped (M4) |
| P4 | A changed production file runs the whole fast set, inside a module or outside. | Confirmed (Story, M4) |
| P5 | Only tests changed: the changed test classes run; a shared helper runs the whole fast set (M1). | Confirmed |
| P6 | It prints which tests it chose, and why. | Confirmed (Story, M4) |
| P7 | It reaches no real tracker and starts no web host and no container. | Confirmed (Story) |
| P8 | A changed test that is outside the fast set is named as not run, never left out silently. | Confirmed (M7) |
| P9 | A file the command cannot place, or a choice that matches no test, never looks like a pass. | Confirmed (M7) |
| P10 | One repository variable set to `off` skips all test-time tracking in CI, and the tests still run. Unset, everything works as today (M3). | Confirmed |

What P10 covers: in the backend and the frontend job, the steps that extract, upload and check the timings; the job
"Test-time budget script"; and the frontend's limit per test (`LIGHTHOUSE_TIME_BUDGET`, which already knows `off`).
Proposed name: `LIGHTHOUSE_TEST_TIMINGS`. `docs/ci-learnings.md` and ADR-237 get a line about it, and so do the places that
read the timings files (`CLAUDE.md`, `/afk`, `/clean-ci`): while it is off, there are no new ones.

Cost today, from CI runs 52131958339 and 52127462143: 14 to 17 s in the backend job, 1 to 2 s in the frontend job, and a job of
its own of 51 to 61 s that runs beside the others. The switch saves runner time, but hardly shortens a run.

### Proposals

| # | Proposal | Status |
|---|---|---|
| Q1 | A switch on the script people already use: `Test-Fast.ps1 -Changed`, and `-Since <commit>`. It mirrors `pnpm test:fast --changed` and keeps one filter. | Proposed |
| Q2 | The proof adds deliberate breaks, at least one per module: run the whole fast set and compare what failed with what the command chooses. Of 15 failed backend CI jobs since 2026-12-04, only 6 logged failing tests, and at least 3 of those were outside the fast set. | Proposed |
| Q3 | Remove the two `dev-test` scripts. | Confirmed (M2) |
| Q4 | Correct the sentence about #6302 in `ARCHITECTURE.md`. | Proposed |

### Slices (proposed; DESIGN settles them)

| Slice | What it delivers | Depends on |
|---|---|---|
| S1 | Changed tests run on their own, everything else runs the whole fast set, the choice is printed, a run without a match fails, and the two `dev-test` scripts are gone | – |
| S2 | Real run times and a small proof; `CLAUDE.md`, the test-writing skill and `ARCHITECTURE.md` say what is true | S1 |
| S3 | One variable switches the test-time tracking in CI off and on (M3) | – |

### Questions for DESIGN

- How does the command know which acceptance scenarios belong to a module: a list, or the compiled references?
- Which architecture rules may be left out for a module, and what does leaving them out save?
- A module's behaviour can change while its `Contracts` stay the same, and break another module's scenario. How much of
  that does the choice miss?

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | N/A, because no action, page or data is added. |
| Lighthouse-Clients CLI / MCP | N/A, because no API route or DTO changes. |
| Website marketing surface | N/A, because users see nothing. |
| Context map | N/A for the map: no context, term, event or UI surface. The command reads the contexts of ADR-270 as they are. |

## DESIGN (2026-12-27)

How sure each statement is: **measured** (I ran it), **read** (from code, a log or a workflow file), **estimate** or
**assumed**. Seconds are the summed test times of CI run 52131958339 unless "wall" is written: the fast set has 17,986
tests and 1,339 s. On the maintainer's machine the last whole runs took 4 min 16 s to 5 min 56 s wall (read from logs).

### The answer in short

1. `Test-Fast.ps1 -Changed` runs only the changed tests when only tests changed.
2. In every other case it runs the whole fast set, as today.
3. It prints what it chose and why. A run that matches no test fails.

```text
BEFORE                         AFTER
edit                           edit
 |                              |
 v                              v
Test-Fast.ps1                  Test-Fast.ps1 -Changed --> git: which files changed?
 |                              |
 v                              +-- only test files --> their classes, or their folder
fast filter                     +-- anything else ----> whole fast set
 |                              |
 v                              v
17,986 tests, always           (choice) & fast filter --> dotnet test
```

### Why not by module (M4)

I read which modules the 160 fast acceptance classes use, from a copy of the compiled tests (measured). Nearly every scenario
uses most modules, and most architecture rules read the whole assembly. So both would stay in for a module change, and they
are 74 % of the summed time. The saving would be about 25 % on 10 % of the commits. This question opens again if the
modules become assemblies of their own.

### 1. The command

`Test-Fast.ps1 -Changed [-Since <commit>] [-WhatIf]`

| Case | What happens |
|---|---|
| `-Changed` | Compares the working tree with `HEAD`: staged, unstaged and untracked files. Ignored files are not seen. |
| `-Changed -Since <commit>` | Compares the working tree with the point where the branch left that commit (`git merge-base`). Files that came in by a merge after that point count too, which can only run more. |
| `-WhatIf` | Prints the choice and runs nothing. PowerShell brings this switch. It shows whether the run needs the heavy-run lock. |
| Renamed file | One deleted and one added file |
| Deleted test file | Nothing is left to run, and it is printed. If another test used it, the build fails. |
| Nothing changed, or only files no backend test needs | Prints "No test ran", exit code 2 |
| Unknown commit, or no common history | Prints the commit, exit code 2, before the build |
| `-Changed` with `-NoBuild` | Refused: the last build does not hold the edit, so a green answer would be about old code. |

Exit code 0 means that tests ran and none failed; a chosen test marked `[Explicit]` is skipped. With `-WhatIf` it only means that the
choice was printed.

### 2. From a file to its tests

| Changed file | Runs |
|---|---|
| Any file in `Lighthouse.Backend/` that is not a `.cs` file of the test project: production code, migrations, project and lock files, csv, json | Whole fast set |
| Outside `Lighthouse.Backend/`, but backend for CI: the GraphQL schema, the frontend's samples, `Dockerfile`, `Scripts/test-timings/` | Whole fast set. The pattern is read from `BACKEND_REGEX` in `path-classifier.sh`, so there is no second copy that can drift. |
| Docs, frontend, end-to-end tests | No test, and it is printed |
| Test file with tests, whose types no other test file names | Each class it declares |
| Test file used only inside its own folder or below | All tests of that folder (M5) |
| Test file used outside its folder | Whole fast set (M5) |
| `TestHelpers`, `TestDoubles`, `Factories`, `PlacementFixtures`, a file without tests directly in the project folder, a file with an extension method | Whole fast set |

Several changed files add up. One file that needs the whole set decides for all.

**"Used" follows the names in the text:** which files name an outermost type of the changed file, which files name a type of
those files, and so on. The chain is needed: a scenario can use a helper through a base class and never name it. Comment lines do not
count. Names in `Architecture` do not count for files outside it, because the guards there list many test classes by name.

- **Partial classes:** the other part has the same name, so the folder or the whole set runs.
- **Base classes:** the class that inherits names the base.
- **Several classes in one file, or a file named differently:** class and namespace come from the text, not from the path.
- **Nested, generic and parametrised classes:** the term is `FullyQualifiedName~<namespace>.<class>` without a dot at the end.
  With the dot, `NamedMeasureByLevelTest(Leaf)` is not found: 0 tests instead of 28 (measured). Without it, a class whose name
  starts the same way may run too. A folder term ends with a dot.
- **Outside the fast set (P8):** the text shows it, by the base class `IntegrationFixture` or a category attribute. This agreed
  with the categories in the CI timings, apart from names my probe cut wrongly (measured). Such a class is printed as not run.

### 3. The filter, and a run without a match (M6)

- `Test-Fast.ps1` always passes `(<choice>)&<fast filter>`, so no choice can reach a real tracker, a web host or a container (P7).
- More than 100 terms run the whole set, because Windows limits the length of a command (assumed).
- Today `dotnet test` ends with exit code 0 when nothing matches (measured). One line in `lighthouse.runsettings`,
  `TreatNoTestsAsError`, makes that exit code 1. It works together with arguments after the double dash (measured with a settings
  file of its own, not yet with the project's).

| Who else is affected by that line | Effect |
|---|---|
| Stryker | None. It writes its own run settings, and its program does not mention the project's settings file or this option (read in version 5.2.0). |
| Live trackers in `ci_backend.yml` | None. The filter always starts with the part that selects all regular tests, so it is never empty (read). A tracker category that matches nothing beside it stays unnoticed, as today. |
| A filtered run from an IDE | None in normal use: an IDE runs tests it has found, so the run is not empty. Visual Studio reads the project's settings file; Rider and VS Code may not (assumed). |

### 4. What it prints

```text
Changed since HEAD: 1 file
  Acceptance/TimeInState/NamedMeasureByLevelTest.cs      test class, used by no other test
Runs: NamedMeasureByLevelTest
Not run: the architecture rules, also those that check tests.

Changed since HEAD: 1 file
  <folder>/<base class>.cs                               used only in this folder
Runs: all tests in <folder>
Not run: the architecture rules, also those that check tests.

Changed since HEAD: 1 file
  TestHelpers/ServicePortHarness.cs                      shared test helper
Runs: the whole fast set

Changed since origin/main: 2 files
  Modules/FlowMetrics/Domain/PercentileCalculator.cs     production code
  Modules/FlowMetrics/Domain/PercentileCalculatorTest.cs test class
Runs: the whole fast set

Changed since HEAD: 1 file
  Contracts/Reports/ReportsWireContractTest.cs           outside the fast set, NOT RUN
No test ran. Run it by name: dotnet test --filter "FullyQualifiedName~ReportsWireContractTest"

Changed since HEAD: 1 file
  docs/ci-learnings.md                                   not counted as backend
No test ran.
```

For a live tracker test the last hint is "live tracker test, run it on purpose".

### 5. Where the choice lives and how it is tested

PowerShell alone, no Python: what is left is a few path checks and a search for names, and PowerShell reads all 1,924 test files in
half a second (measured). Python would add a second program, a data format between the two and a tool every developer needs, only
to get a test runner that a small check script replaces.

| Piece | New or changed | What it does |
|---|---|---|
| `Scripts/test-selection/Choose-BackendTests.ps1` | New | One function without side effects: changed files and the texts of the test files in, the choice and its reasons out |
| `Scripts/test-selection/test-choose-backend-tests.ps1` | New | Checks the function with made-up files, in the style of `test-path-classifier.sh`: no git, no `dotnet`. One case per row of section 2, plus partial class, base class and the chain of names. |
| `Lighthouse.Backend/Test-Fast.ps1` | Changed | The new switches, the questions to git, the joined filter, the printing |
| `lighthouse.runsettings` | Changed | One line (M6) |
| `TestSelectionClauseTest` | Changed | Loses the `dev-test` rows. Gains two checks of text: the choice is joined to the fast filter with `&`, in brackets; the run settings hold the line of M6. |
| `ci_changes.yml`, `ci.yml` | Changed | One step runs the new checks with `pwsh`, which the Linux runner has (assumed). `Scripts/test-selection/**` joins the paths that start CI; today a push that changes only that folder starts nothing (read). |

**Model checking:** none was done. The choice has no state, no order of steps and nothing that runs at the same time.

### 6. What a tests-only choice can still miss, and the proof

| Possible miss | Answer |
|---|---|
| A test uses the changed file and the text does not show it | I compared the rule with the compiled test assembly, for all test files the rule does not send to the whole set: 0 misses. A first version without the chain of names missed 4 files (measured). 77 uses could not be matched to a source file. |
| Rules in `Architecture` that read or name tests, such as "no web host in a fast test" | Not run, and printed. They run at the end of the slice. |
| Two test classes that disturb each other | Seen only in a run of both. The whole set finds it, as today. |
| A data file that git ignores, such as the generated licence | Not seen as changed. |
| Data files in git | None: they run the whole set. |

The proof in S2 is small: one deliberate break each in a base class, in one part of a partial class, in a helper used outside its
folder and in a csv file. Each is run once through the command and must turn a test red that is not in the changed file. They need two
runs of the whole set, under the heavy-run lock.

### 7. Removing the two scripts (M2)

| Place | Change |
|---|---|
| `Scripts/test-selection/dev-test.ps1`, `dev-test.sh` | Deleted |
| `TestSelectionClauseTest.EveryPlaceHoldsTheSameText` | Two rows and the comment go. The count of modes is then 1 everywhere, so the parameter goes too. |
| `TrackerIntegrationModuleBoundariesArchUnitTest.LiveSuiteSelection_...` | The row for `dev-test.ps1` goes. |
| `path-classifier.sh`, `test-path-classifier.sh` | The first comment no longer names `dev-test.sh`. |
| `docs/ci-learnings.md`, "A new real-API test suite is path-scoped" | The words "and mirror it in `dev-test.{sh,ps1}`" go. |
| `ARCHITECTURE.md`, "What the contracts buy CI" (S2) | Says that nothing chooses by module, why, and that #6302 did not build it. |

Old feature and evolution documents keep their text. ADR-289 stays as it is.

### 8. The switch for test-time tracking in CI (M3, P10)

A repository variable `LIGHTHOUSE_TEST_TIMINGS`. The value `off` skips. Unset, or any other value, is on, so a typing error keeps
the checks running.

| Workflow | Change |
|---|---|
| `ci_backend.yml` | Extract and upload the timings: `if: always() && vars.LIGHTHOUSE_TEST_TIMINGS != 'off'`. Check the budget: `if: vars.LIGHTHOUSE_TEST_TIMINGS != 'off'`, which still skips it when the tests failed. |
| `ci_frontend.yml` | The same three steps, and `LIGHTHOUSE_TIME_BUDGET: ${{ vars.LIGHTHOUSE_TEST_TIMINGS == 'off' && 'off' \|\| vars.LIGHTHOUSE_TIME_BUDGET }}` |
| `ci_checks.yml` | The job "Test-time budget script" gets the condition added, with its present condition in brackets. |

- **What stays on:** the tests, the test results of a failed run, and the check of the budget file in the pre-push hook.
- **Does the skipped job block anything?** No (read). The three packaging jobs that need `checks` ask only that no needed job
  failed, and a skipped job is not a failure. The job is not among the required checks of `main`.
- **Check before a push:** `actionlint` on the three files; all three are clean today (measured). One new test,
  `.github/scripts/test-timings-switch.test.mjs`, fails when a step or job that runs a script of `Scripts/test-timings` or uploads its
  file lacks the switch. It also catches a step added later.
- **Not provable before a push:** how GitHub evaluates the condition. The first run with the variable set to `off` shows it.
- **Documents:** `docs/ci-learnings.md` and ADR-237 say what the switch does. `CLAUDE.md`, `/afk` and `/clean-ci` say that no new
  timings appear while it is off, and to use the last run that has them.
- **When to switch it off:** after the proof of Story 6995, which needs the timings.

### 9. Package App builds only what it ships (M10, M11)

The action `build-backend` always builds the whole solution, test project included, and with `publish: true` it publishes for Windows, Linux
and macOS. Package App ships only Windows and Linux, the macOS job only macOS.

| Piece | Change |
|---|---|
| `.github/actions/build-backend/action.yml` | The switch `publish` becomes a list of targets, for example `win-x64 linux-x64`. An empty list builds the whole solution, as Verify Backend and Sonar need. An unknown target fails. |
| A solution filter (`.slnf`), new | Names the app and the two migration projects. They are built before the publish, because the app takes their finished DLLs from `Lighthouse.Backend/Migrations`. |
| `.github/actions/package-app/action.yml`, `ci_package-macos-standalone.yml` | Each names its own targets. |
| `ci_backend.yml`, `ci_sonar_gates.yml` | No longer pass `publish: 'false'`, which would now be an unknown target. They still build the whole solution. |
| A check in `.github/scripts`, new | Fails when a job publishes a target it does not use, or uses one it does not publish. |

- **Measured** in CI run 52362056883: in Package App the test project takes 70 s of the build and the unused `osx-arm64` output 17 s. The path SBOM,
  Package App, SQLite end-to-end tests then goes from 15.5 to about 14 min (estimate). The gain in the macOS job is not measured.
- **Proof before the push:** publish all three targets the old and the new way on one machine, and compare the list of files and their contents.
- **Only CI can show** that the macOS package works.
- **What is given up:** a test project that does not compile no longer stops Package App. Verify Backend finds it, and the standalone packages wait
  for that job.

### Slices

| Slice | What it delivers | Fails first | Risk | Size |
|---|---|---|---|---|
| S1 | Changed tests run on their own, everything else runs the whole fast set, the choice is printed, a run without a match fails. The two `dev-test` scripts are gone. | The new checks of the function; the two text checks; a filter without a match ends with 0 today | A helper is not seen as shared. Doubt runs everything, and section 6 checked the rule. | 1 day |
| S2 | The four breaks and real run times. `CLAUDE.md` and the test-writing skill name the command, `ARCHITECTURE.md` is right. | A break the command does not find | Small | Half a day |
| S3 | One variable switches the test-time tracking in CI off and on | The new workflow test | Hardly any; the default is as today | Half a day |
| S4 | Package App and the macOS job build and publish only what they ship | The new check of the workflows | The shipped app changes unnoticed. The comparison of the published files shows it. | Half a day |

S2 follows S1. S3 and S4 depend on none. `CLAUDE.md` says in S2: use `-Changed` while working, and `-WhatIf` first, because a run of the
whole set or of `Architecture` takes the heavy-run lock and a run of a few classes does not.

### What it saves

The 999 commits of DISCUSS, judged with today's sources (measured). A commit is larger than an edit, so the share in real work
may be higher.

| Path | Commits | Share | Summed time |
|---|---|---|---|
| Tests only, less than the whole set | 312 | 31 % | Median 0.7 s; 288 of them at most 20 s |
| Whole fast set, or no fast test | 687 | 69 % | 1,339 s |

Real run times through `Test-Fast.ps1 -Changed`, recorded in `evidence/s2-breaks.json`. The machine was busy with other work (load 13 to 32 on
12 cores), so these are on the slow side.

| Run | Tests | Until the tests start (choosing and build) | Test run |
|---|---|---|---|
| Break in a base class, one folder | 8 | 48 s | 14 s |
| Break in one part of a partial class, one folder | 111 | 39 s | 4 s |
| One changed test class, no break | 28 | 40 s | 9 s |
| Break in a helper used elsewhere, whole fast set | 18,320 | 43 s | 5 min 4 s |
| Break in a csv file, whole fast set | 18,320 | 32 s | 4 min 51 s |

A tests-only run took 43 to 62 s from start to end, most of it the build. The last whole runs before this Story took 4 min 16 s to 5 min 56 s
(DESIGN). The estimate of 4 s for one class was without the build and did not hold on a busy machine.

### Patterns and alternatives

| Pattern or alternative | Decision |
|---|---|
| Function without side effects, thin shell around it | Chosen: testable without git and `dotnet` |
| Safe default: unknown means everything | Chosen: a new kind of file cannot be missed silently |
| One owner per fact | Chosen: the fast filter stays in `Test-Fast.ps1`, "what is backend" in `path-classifier.sh` |
| Find the users in the compiled tests instead of the text | Rejected: needs the build first and a program that reads assemblies; the text gave the same answer |
| Record which test runs which code | Rejected: exact, but needs a full run with coverage and is stale after each commit |
| A script of its own beside `Test-Fast.ps1` | Rejected: a second place for the fast filter |

**ADR:** not needed. This is a local command that is easy to change or remove, and no production boundary moves. ADR-237 gets a
line for the switch.

### DESIGN checklist

| Item | Answer |
|---|---|
| UI sketches, loading and failure looks | N/A, because no screen changes. |
| Slow tests in the area | Backend: no test class that starts a host covers this subject, so nothing moves down. `TrackerIntegrationModuleBoundariesArchUnitTest` (16 s, mostly the shared loading of the assembly) loses one row. Frontend: none; the limit per test already knows `off`. |
| New tests | No web host, no container, no slow test. |
| Context map | N/A, as in DISCUSS. |
| New external calls, production code | None |

## DEVOPS (2026-12-27)

| Question | Answer |
|---|---|
| Usage-data event | N/A, because users see nothing. |
| Production, deployment, migration of data | None |
| CI change 1 | The checks of the choice run in `ci_changes.yml`, and `Scripts/test-selection/**` starts CI. |
| CI change 2 | The variable `LIGHTHOUSE_TEST_TIMINGS`. The maintainer sets it in the GitHub repository settings. Unset means on. |
| CI change 3 | A `dotnet test` run that matches no test fails. |
| Risk | A job that matched no test without anyone noticing turns red. That is wanted. |
| Undo | Revert the commits, or remove the variable. |
| What to watch | The first CI run after S1, and the first run with the switch set to `off`. |
