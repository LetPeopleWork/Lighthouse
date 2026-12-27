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

## DISCUSS (2026-12-27)

### Who and why

A developer or agent gets an answer while working, without running the tests of modules they did not touch.

### What is true today

The last 999 backend commits, as a stand-in for working changes:

| Changed | Commits | Share |
|---|---|---|
| Only tests, no shared helper | 508 | 51 % |
| Only tests, a shared helper among them | 30 | 3 % |
| Production code outside the modules (API 188, Models 107, Services 82, ...) | 311 | 31 % |
| Production code in modules only | 141 | 14 % |
| Platform, with or without modules | 9 | 1 % |

- 130 of the 141 module commits touch one module; 14 of them touch `Contracts`.
- Acceptance folders are named after features, not modules, and most name several modules. A folder name does not say
  which module a scenario belongs to.
- In CI the architecture rules are 3,075 tests and 313 s of the 1,339 s summed time of the tests without a category.
- `Scripts/test-selection/dev-test.ps1` and `.sh` already choose tests from a diff, but by tracker connector, and they
  can select live tracker tests. The path patterns in the PowerShell version have drifted from `path-classifier.sh`.
- `ARCHITECTURE.md` says that choosing tests by module is the work of ADO #6302. That Story is closed and was about slow CI.

### Promises

| # | Promise | Status |
|---|---|---|
| P1 | Takes the uncommitted changes, or the changes since a given commit. | Confirmed (Story) |
| P2 | A changed module runs its unit tests, its acceptance scenarios and the architecture rules that concern it. | Dropped (M4) |
| P3 | Changed `Contracts` also run the tests of the modules that use them. | Dropped (M4) |
| P4 | A changed production file runs the whole fast set, inside a module or outside. | Confirmed (Story, M4) |
| P5 | Only tests changed: the changed test classes run; a shared helper runs the whole fast set (M1). | Confirmed |
| P6 | It prints which tests it chose, and why. | Confirmed (Story, M4) |
| P7 | It reaches no real tracker and starts no web host and no container. | Confirmed (Story) |
| P8 | A changed test that is outside the fast set is named as not run, never left out silently. | Proposed |
| P9 | A file the command cannot place, or a choice that matches no test, never looks like a pass. | Proposed |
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
| S1 | A change in modules runs those modules' tests, anything unplaced runs the whole fast set, and the choice is printed | – |
| S2 | Changed `Contracts` add the modules that use them; changed test classes run themselves | S1 |
| S3 | The proof: what the command would have missed, its time against the whole fast set, and `CLAUDE.md` names it | S2 |
| S4 | One variable switches the test-time tracking in CI off and on (M3) | – |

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

1. `Test-Fast.ps1 -Changed` asks a small Python script what to run. The script only chooses. The fast filter stays in
   `Test-Fast.ps1` and is always added to the choice.
2. Changed test files run their classes. This is where nearly all the gain is, so it is the first slice.
3. A changed module runs its own unit tests, **all** acceptance scenarios and **all** architecture rules. There is no
   list that says which scenario belongs to which module. The numbers below show that such a list saves little and misses much.
4. Changed `Contracts` run the whole fast set. There is no list of consumers.
5. Everything the script cannot place runs the whole fast set.

### Before and after

```text
BEFORE                                  AFTER
edit                                    edit
 |                                       |
 v                                       v
Test-Fast.ps1                           Test-Fast.ps1 -Changed
 |                                       |-- choose_backend_tests.py --> git: which files changed?
 v                                       |        |
fast filter                              |        +-- test files only ----> their classes or their folder
 |                                       |        +-- module, no Contracts -> its unit tests
 v                                       |        |                          + all Acceptance + all Architecture
17,986 tests, always                     |        +-- anything else -------> whole fast set
                                         v
                                        (choice) & fast filter --> dotnet test
```

Without `-Changed`, `Test-Fast.ps1` works as today.

### 1. The command

`Test-Fast.ps1 -Changed [-Since <commit>]`

| Case | What happens |
|---|---|
| `-Changed` | Compares the working tree with `HEAD`: staged, unstaged and untracked files. Ignored files are not seen. |
| `-Changed -Since <commit>` | Compares the working tree with the point where the current branch left that commit (`git merge-base`). So work already pushed by others does not count when the commit is `origin/main`. |
| Merge commits | Nothing special. Files that came in by a merge after that point count as changed, which can only run more. |
| Renamed file | Read as one deleted and one added file. Both places count. |
| Deleted production file | Counts like a changed one. The path is enough to place it. |
| Deleted test file | Nothing is left to run, and it is printed. If another test used it, the build fails. |
| Nothing changed, or only files no backend test needs (docs, frontend) | Prints "No test ran" and ends with exit code 2. |
| Unknown commit, or no common history | Prints the commit and stops with exit code 2, before the build. |
| `-Since` without `-Changed` | PowerShell refuses it. |
| `-Changed` with `-NoBuild` | Refused. The last build does not hold the edit, so a green answer would be about old code. |

Exit code 0 always means: tests ran and passed.

`python3 Scripts/test-selection/choose_backend_tests.py [--since <commit>]` prints the choice and runs nothing. It needs no
build. This is how one looks first and decides whether the run needs the heavy-run lock.

### 2. From a file to its tests

#### Unit tests

The path says it. `Lighthouse.Backend/Lighthouse.Backend/Modules/<X>/...` runs the namespace
`Lighthouse.Backend.Tests.Modules.<X>.`, and the classes that lie directly in the tests' `Modules` folder, because they
span modules. The placement rules in `Architecture` keep unit tests in that namespace (read). If `Modules/<X>` has no
test folder, the whole fast set runs, so a new module is noticed.

#### Acceptance scenarios

I read the references of all 160 fast acceptance classes from a copy of the compiled test assembly (measured). They take 682 s.

| Way | What it says | What it misses or costs |
|---|---|---|
| A checked list, folder to modules | 28 of 31 folders name more than one module. `OneStructure` alone is 275 s and names all ten. | A module change would still run 282 to 582 s of the 682 s. The list must be kept right by hand, and one wrong line is a silent miss. |
| Modules named in the source or in the class itself | 43 of the 160 classes (120 s) name no module, because a base class or helper does it for them. | Misses those 43 unless they always run. |
| Compiled references, followed through the test helpers | `ServicePortHarness` registers classes of four modules, so nearly every scenario really uses most modules. | For eight of ten modules at least 514 s of the 682 s remain. Only `Promises` (84 s) and `Reports` (116 s) gain much. Needs the build first, and a program that reads assemblies (about 9 s here). |
| **Run all of them (chosen)** | No list, no reader. | Costs up to 682 s. Misses no scenario. A new acceptance folder runs from its first day. |

The compiled references say the same as the scenarios themselves: they are tests of the whole application, not of a
module. So "its acceptance scenarios" (P2) means all of them.

### 3. Architecture rules

All of them run for a module change.

| Choice | Summed | Judgement |
|---|---|---|
| **All rules (chosen)** | 313 s; 1 min 21 s to 1 min 28 s wall when run alone (read from logs) | No list. Most rules read the whole assembly, so a change in one module can break another module's boundary rule. |
| Leave out the rules about the layout, membership and test placement of other modules | Saves 97 to 110 s, by class name | Shared loading of the assembly stays, so the wall time falls by less than 20 s (estimate). Needs a list of 66 classes. Rejected. |
| Leave out all rules | Saves 313 s | Breaks P2. It is a choice for the maintainer, see the questions at the end. |

A change to tests only does not run the architecture rules (M1).

### 4. Contracts

Changed `Contracts`, domain events included, run the whole fast set. This keeps P3, because every consumer is in it.

- Finding consumers one step far would add the unit tests of nearly all modules anyway (60 s for all ten together), and
  `API`, `Services` and `Platform` use the `Contracts` too.
- Following consumers from module to module ends at everything.
- 14 of the 141 module commits touched `Contracts`, so a consumer list would serve about 1 % of the commits.

`ARCHITECTURE.md` already says that a change under `Contracts` runs everything (read).

### 5. Changed test files

The script looks at the types a changed file declares at its outermost level, and at which other test files name them.
Reading all 1,924 test files takes well under a second (measured).

| The changed test file | Runs |
|---|---|
| Has tests, and no other test file names its types | Each class it declares |
| Its types are named only by files in its own folder or below (a base class, a fixture of one feature) | All tests of that folder |
| Its types are named by files elsewhere | **Shared helper**: the whole fast set |
| Lies in `TestHelpers`, `TestDoubles`, `Factories`, `PlacementFixtures`, or directly in the project folder without tests | **Shared helper**: the whole fast set |
| Is not a `.cs` file (csv, json, zip, project file) | The whole fast set; `stryker*` files are ignored |

- **Several classes in one file:** each one becomes a term. 296 of the 1,590 files with tests hold more than one.
- **File name differs from the class:** does not matter, because the class comes from the text. 87 files differ.
- **Namespace differs from the folder** (19 files): the namespace comes from the text too.
- **Nested, generic and parametrised classes:** the term is `FullyQualifiedName~<namespace>.<class>` without a dot at the
  end. With the dot, `NamedMeasureByLevelTest(Leaf)` is not found: 0 tests instead of 28 (measured). Without it, a class whose name
  starts the same way may run too, which only runs more.
- **Base classes:** the class that inherits names the base, so the folder or the whole set runs.
- **Names in `Architecture`** do not make a file shared. The guards there list many test classes by name.
- **Extension methods** can be used without naming their class. A file that declares one counts as a shared helper.

Outside the fast set (P8): the script follows the base classes in the text up to `IntegrationFixture` and reads the category
attributes. This agreed with the categories in the CI timings for all but a few of 1,608 names; those were nested classes and test names my
probe cut wrongly (measured). Such a class is printed as not run. If nothing else changed, no test runs: exit code 2.

### 6. All other files

| File | Runs |
|---|---|
| Production code outside `Modules`: `API`, `Models`, `Services`, `Data`, `Program.cs`, `Platform`, ... | Whole fast set |
| Migrations, project files, `packages.lock.json`, `Directory.Build.props`, `.editorconfig`, `openapi/v1.json`, scripts in `Lighthouse.Backend/` | Whole fast set |
| A file of any type inside a module, such as the licence's public key | Like code of that module |
| Outside `Lighthouse.Backend/`, but backend for CI: the GraphQL schema, the frontend's samples, `Dockerfile`, `Scripts/test-timings/` | Whole fast set |
| Everything else: docs, frontend, end-to-end tests | No test, and it is printed |

The last two rows read `BACKEND_REGEX` from `path-classifier.sh`. So CI and this command cannot disagree about what is
backend. A copy of those patterns is what drifted in `dev-test.ps1`. `Platform` gets no path of its own: only 9 of 999 commits
would use it.

### 7. The filter

- `Test-Fast.ps1` always passes `(<choice>)&<fast filter>`. The script never prints a category, so no choice can reach a real
  tracker, a web host or a container (P7).
- **No match:** `dotnet test` ends with exit code 0 when the filter matches nothing (measured). `TreatNoTestsAsError` in the
  run settings file turns that into exit code 1 (measured with a file of its own). It goes into `lighthouse.runsettings`, one
  line. It then holds for every `dotnet test` run of this project, so a mistyped filter fails there too. It cannot be passed
  after the double dash, because arguments there replace the cap on test workers (read in the project file).
- **Length:** Windows allows about 32,000 characters for a command (assumed). More than 100 terms run the whole fast set. The
  largest tests-only commit of the sample touched 14 test files. On Linux 88,000 characters worked (measured).
- **Names that start the same:** a module or folder term ends with a dot, so `Reports.` cannot match `ReportsArchive.`.

### 8. What it prints

```text
Changed since HEAD: 2 files
  Modules/FlowMetrics/Domain/PercentileCalculator.cs     module FlowMetrics
  Modules/FlowMetrics/Domain/PercentileCalculatorTest.cs test class, used by no other test
Runs: unit tests of FlowMetrics, all acceptance scenarios, all architecture rules
Not run: unit tests of the other modules, API, Platform, Services, Models. Test-Fast.ps1 without -Changed runs them.

Changed since HEAD: 1 file
  Acceptance/TimeInState/NamedMeasureByLevelTest.cs      test class, used by no other test
Runs: NamedMeasureByLevelTest
Not run: the architecture rules, also those that check tests.

Changed since origin/main: 1 file
  Modules/WorkItems/Contracts/IFeatureWorkReader.cs      Contracts of WorkItems, used by other modules
Runs: the whole fast set

Changed since HEAD: 1 file
  TestHelpers/ServicePortHarness.cs                      shared test helper
Runs: the whole fast set

Changed since HEAD: 1 file
  Health/NewCheck.cs                                     belongs to no module
Runs: the whole fast set

Changed since HEAD: 1 file
  Contracts/Reports/ReportsWireContractTest.cs           outside the fast set, NOT RUN
No test ran. Run it by name: dotnet test --filter "FullyQualifiedName~ReportsWireContractTest"

Changed since HEAD: 1 file
  docs/ci-learnings.md                                   no backend test needs it
No test ran.

Unknown commit 'abc123'. No test ran. Check it with: git log --oneline
```

A name that another folder also holds is printed with its longer path. The line to run a live tracker test is not printed;
it says "live tracker test, run it on purpose".

### 9. Where the choice lives and how it is tested

| Piece | New or changed | What it does |
|---|---|---|
| `Scripts/test-selection/choose_backend_tests.py` | New | One function without side effects: changed files and the texts of the test files in, the choice and its reasons out. A thin part around it asks git and prints JSON or text. |
| `Scripts/test-selection/tests/test_choose_backend_tests.py` | New | `unittest`, no git, no `dotnet`. |
| `Lighthouse.Backend/Test-Fast.ps1` | Changed | The two switches, the call to Python (`python3`, then `python`, as in `summarise.ps1`), the combined filter |
| `TestSelectionClauseTest` | Changed | Loses the `dev-test` rows. Gains one test: the script joins the choice to the fast filter with `&`, in brackets. |
| `.github/workflows/ci_changes.yml` | Changed | One step runs the new Python tests beside the tests of the path classifier. |
| `.github/workflows/ci.yml` | Changed | `Scripts/test-selection/**` joins the paths that start CI. Today a push that changes only that folder starts nothing (read). |

Python, because this repository already tests its Python scripts with `unittest` in CI, and has no way to test PowerShell: Pester
is not used and not installed. `Test-Fast.ps1` works without Python as long as `-Changed` is not used.

Tests: a table with one row per kind of file from sections 2, 5 and 6, and one rule over every pair of kinds: a second changed
file never makes the choice smaller. The rule replaces rows for combinations. The git part is checked by hand once per slice.

**Model checking:** none was done. The choice has no state, no order of steps and nothing that runs at the same time. The pair rule
covers its finite set of kinds completely.

### 10. What the choice misses

| Miss | How large | Answer |
|---|---|---|
| A module behaves differently behind unchanged `Contracts`, and a test outside its folder notices | Other modules' unit tests, `API`, `Services`, `Platform` do not run. Fast tests elsewhere that name the inside of a module: 38 tests (`Reports`) to 835 tests (`Access`), at most 17 s per module (measured). All acceptance scenarios do run, and they use the real parts. | Printed as "Not run". Slice 3 measures it. |
| Eight places where one module reaches past another's `Contracts`, and more in `API` (up to 34 types for `OrganisationSetup`) | As above | As above |
| A tests-only change that breaks a rule about tests, such as a new web host in a fast test | The guards in `Architecture` | Printed. They run at the end of the slice. |
| A type used only by name in a string, or a file read from disk by a test, such as `docs/settings/usagedata.md` | Small | CI does not see it either for a push of docs only. |
| Everything outside the fast set | 2,621 tests | Named for changed tests. Otherwise unchanged: the full gates run them. |

The full gates stay what "done" means.

#### The proof with deliberate breaks

One break per module, ten in all, each in the inside of a module and with its `Contracts` unchanged. Four of them use places where
others reach in: `PercentileCalculator` (FlowMetrics), `RuleEvaluator` (WorkItems), `WeeklyRecurrence` (OrganisationSetup) and
`CurrentUserProfileService` (Access).

Cheap way, per break, in a worktree of its own:

1. Run what the choice **leaves out**. It is about 335 s summed, so about 70 s wall (estimate).
2. All green: the choice misses nothing for this break. Done.
3. Something red: run the chosen tests too. All green means a **miss**.

Every run takes the heavy-run lock for itself and gives it back, so other sessions get their turn. Ten breaks need about 25
to 40 minutes of machine time (estimate) instead of ten whole runs. Rule set now, before the result: if two or more breaks are missed
and the same area catches them, that area joins every module's choice. A single miss goes into the table above.

### 11. Removing the two scripts (M2)

| Place | Change |
|---|---|
| `Scripts/test-selection/dev-test.ps1`, `dev-test.sh` | Deleted |
| `TestSelectionClauseTest.EveryPlaceHoldsTheSameText` | Two rows and the comment go. The count of modes is then 1 everywhere, so the parameter goes too. |
| `TrackerIntegrationModuleBoundariesArchUnitTest.LiveSuiteSelection_...` | The row for `dev-test.ps1` goes. |
| `path-classifier.sh`, `test-path-classifier.sh` | The first comment names `dev-test.sh`; it names CI and the new script instead. |
| `docs/ci-learnings.md`, "A new real-API test suite is path-scoped" | The words "and mirror it in `dev-test.{sh,ps1}`" go. |
| `ARCHITECTURE.md`, "What the contracts buy CI" | Rewritten: the local command exists, what it runs, that #6302 did not build it, and that CI still runs everything. |

Old feature and evolution documents keep their text; they are history. ADR-289 stays as it is: its trigger is about CI,
and CI still does not choose by module.

### 12. The switch for test-time tracking in CI (M3, P10)

A repository variable `LIGHTHOUSE_TEST_TIMINGS`. The value `off` skips. Unset, or any other value, is on, so a typing error keeps
the checks running.

| Workflow | Change |
|---|---|
| `ci_backend.yml` | Extract and upload the timings: `if: always() && vars.LIGHTHOUSE_TEST_TIMINGS != 'off'`. Check the budget: `if: vars.LIGHTHOUSE_TEST_TIMINGS != 'off'`, which still skips it when the tests failed. |
| `ci_frontend.yml` | The same three steps, and `LIGHTHOUSE_TIME_BUDGET: ${{ vars.LIGHTHOUSE_TEST_TIMINGS == 'off' && 'off' \|\| vars.LIGHTHOUSE_TIME_BUDGET }}` |
| `ci_checks.yml` | The job "Test-time budget script" gets the condition added, with its present condition in brackets. |

- **What stays on:** the tests, the test results of a failed run, and the check of the budget file in the pre-push hook. The hook
  keeps the file right while the switch is off.
- **Does the skipped job block anything?** No (read). The three packaging jobs that need `checks` ask only that no needed job
  failed. A skipped job is not a failure, also when all jobs of `checks` are skipped. The job is not among the required checks of `main`.
- **Check before a push:** `actionlint` on the three files; all three are clean today (measured). One new test,
  `.github/scripts/test-timings-switch.test.mjs`, fails when a step or job that runs a script of `Scripts/test-timings` or uploads its
  file lacks the switch. It fails before the change, runs on every push, and also catches a step added later.
- **Not provable before a push:** how GitHub evaluates the condition. The first run with the variable set to `off` shows it.
- **Documents:** `docs/ci-learnings.md` and ADR-237 say what the switch does. `CLAUDE.md` (slow tests at the start of a feature), `/afk` and
  `/clean-ci` read the timings files: they say that no new ones appear while it is off, and to use the last run that has them.
- **When to switch it off:** after the proof of Story 6995, which needs the timings.

`LIGHTHOUSE_BUDGET_WARN_ONLY` is `true` today (measured), so the budget checks only warn at present.

### Slices

| Slice | What it delivers | Fails first | Risk | Size |
|---|---|---|---|---|
| S1 | `-Changed` and `-Since`: changed test files run their classes or folder, everything else runs the whole fast set, the choice is printed, no match is never a pass. The two `dev-test` scripts are gone. | The table rows for test files and for unplaced files; the test that the filter is joined; a filter without a match ends with 1 | A helper not seen as shared runs too little. The rule asks who names it, and doubt runs everything. | 1 day |
| S2 | A changed module runs its unit tests, all acceptance scenarios and all architecture rules; `Contracts` run everything | The table rows for modules; the pair rule | Small: one path and two fixed terms | Half a day |
| S3 | The proof: ten breaks, the time of three real runs per path, `CLAUDE.md` and the test-writing skill name the command, `ARCHITECTURE.md` is right | A break whose chosen tests stay green | The proof shows the module path is not worth it. Then it goes, and S1 stays. | Half a day to 1 day |
| S4 | One variable switches the test-time tracking in CI off and on | The new workflow test | Hardly any; the default is as today | Half a day |

S1 to S3 follow each other. S4 depends on none. The order differs from DISCUSS: changed tests come first, because they bring the gain.
P1 to P10 are all covered.

`CLAUDE.md` gets two sentences in S3: use `-Changed` while working; and look at the choice first, because a run of modules or
of the whole set takes the heavy-run lock, and a run of a few classes does not.

### 13. Is it worth it?

The same 999 commits, with today's sources as the measure. A commit is larger than an edit, so the share in real work may be higher.

| Path | Commits | Share | Summed time | Against the whole set |
|---|---|---|---|---|
| Tests only, less than the whole set | 382 | 38 % | Median 1.3 s, mean 57 s | Seconds instead of 4 to 6 minutes for most of them. 65 of the 382 run the whole `Architecture` folder, about 1.5 minutes. |
| One or more modules, less than the whole set | 101 | 10 % | About 1,005 s | About 25 % less: 1 to 1.5 minutes saved (estimate from the summed time) |
| Whole fast set, or no fast test | 516 | 52 % | 1,339 s | Nothing saved |

- Per 1,000 changes this is about 26 hours of waiting saved by the tests-only path, and about 2 hours by the module path (estimate).
- A single class takes 4 s from start to end without the build (measured). The build comes on top in every path.
- So the command chooses less in about half of the cases, and the tests-only path brings more than 90 % of the gain.
- The module path is weak because scenarios and rules are 74 % of the summed time and both stay in.
- 26 of the 141 module commits also changed a shared helper, and 14 changed `Contracts`; they run everything.

### Patterns

| Pattern | Decision |
|---|---|
| Pure function with a thin shell around it | Chosen: the choice can be tested without git and `dotnet` |
| Safe default (unknown means everything) | Chosen: a new kind of file cannot be missed silently |
| One owner per fact | Chosen: the fast filter stays in `Test-Fast.ps1`, "what is backend" in `path-classifier.sh` |
| A strategy class per kind of file | Rejected: one ordered table of rules is shorter |
| Dependency graph from compiled code | Rejected: it needs a build, and it answers "nearly everything" |

### Alternatives

| Alternative | Why not |
|---|---|
| Record which tests touch which code (coverage per test) | The only exact answer to section 10. It needs a full run with coverage, goes stale with each commit, and must be stored. |
| A separate `Test-Changed.ps1` | A second place that holds the fast filter |
| Choose with test categories per module | Every test class would need one, and nobody checks that it is right |
| The choice in PowerShell | No way to test it here |
| Only S1, without a module path | A fair choice, see the first question |

**ADR:** not needed. This is a local command that is easy to change or remove, no production boundary moves, and CI works as before.
`ARCHITECTURE.md` and this file hold the reasons. ADR-237 gets its line for the switch.

### DESIGN checklist

| Item | Answer |
|---|---|
| UI sketches, loading and failure looks | N/A, because no screen changes. |
| Slow tests in the area | Backend: no test class that starts a host covers this subject, so nothing moves down. `TestSelectionClauseTest` reads text files only. `TrackerIntegrationModuleBoundariesArchUnitTest` (16 s, mostly the shared loading of the assembly) loses one row. Frontend: none; the limit per test already knows `off`. |
| New tests | No web host, no container, no new slow test. |
| Context map | N/A, as in DISCUSS. |
| New external calls | None |
| Production code | None |

### Questions for the maintainer

| # | Question | Recommendation |
|---|---|---|
| D1 | The module path saves about 25 % on 10 % of the changes. Keep it, leave the architecture rules out of it (about half the time then), or drop it? | Keep it with the rules, as P2 says. It is half a day. S3 decides with real runs whether it stays. |
| D2 | A changed module runs all acceptance scenarios, not "its" own. Is that how P2 is meant? | Yes |
| D3 | `Contracts` run the whole fast set, instead of finding the consumers. Good? | Yes |
| D4 | A helper used only inside one feature's folder runs that folder, not the whole set. M1 says "a shared helper runs the whole fast set". Without this, more tests-only changes run everything. | Yes: "shared" means used outside its folder. |
| D5 | A filter that matches no test fails for every `dotnet test` run of the project, not only for this command. | Yes: it has hidden empty runs before. |
