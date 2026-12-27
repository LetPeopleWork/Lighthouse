# Story 6993: run only the backend tests of what changed

ADO Story #6993, tagged Continuous Improvement, no parent Epic. Size: M. Behaviour-free; no production code.

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | When only tests changed, the command runs the changed test classes. When a shared test helper changed, it runs the whole fast set. This adds to the Story. | 2026-12-27 |
| M2 | `Scripts/test-selection/dev-test.ps1` and `dev-test.sh` are removed. `path-classifier.sh` stays, because CI uses it. | 2026-12-27 |
| M3 | One repository variable on GitHub switches all test-time tracking in CI off and on. It stays on for now. This is a slice of this Story, although it is about CI and not about choosing tests. | 2026-12-27 |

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
| P2 | A changed module runs its unit tests, its acceptance scenarios and the architecture rules that concern it. | Confirmed (Story) |
| P3 | Changed `Contracts` also run the tests of the modules that use them. | Confirmed (Story) |
| P4 | A changed production file that belongs to no module runs the whole fast set. | Confirmed (Story) |
| P5 | Only tests changed: the changed test classes run; a shared helper runs the whole fast set (M1). | Confirmed |
| P6 | It prints which modules and tests it chose, and why. | Confirmed (Story) |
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
