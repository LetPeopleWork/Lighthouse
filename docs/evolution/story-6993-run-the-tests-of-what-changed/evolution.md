# Story 6993: run the tests of what changed

ADO Story 6993. Delivered 2026-12-29 in four slices on the nwdes route. Only tooling and CI; no production code changed.

## What was delivered

- **`Test-Fast.ps1 -Changed` runs the tests of what changed.** Changed test classes run on their own; a helper used only in its folder runs that
  folder. Production code, a helper used elsewhere and anything the command does not know run the whole fast set. It prints what it chose and why.
  `-WhatIf` prints only, and `-Since <commit>` covers a whole branch.
- **A `dotnet test` run whose filter matches nothing fails**, everywhere in the project. Before, it ended with 0.
- **The repository variable `LIGHTHOUSE_TEST_TIMINGS`**, set to `off`, makes CI skip all tracking of test times. The tests still run. Unset means on.
- **Packaging builds and publishes only what it ships.** Package App asks for Windows and Linux, the macOS job for macOS, and neither compiles the
  test project any more.
- `dev-test.ps1` and `dev-test.sh` are gone; nobody used them.

## Numbers

| What | Before | After |
|---|---|---|
| One changed test class or folder, on this machine | 5 to 6 min, the whole fast set | 43 to 62 s, most of it the build |
| Whole fast set, when it is needed | the same | about 5 min and the build |
| Build and publish in Package App, on this machine | 70 s | 31 s |
| Build and publish in the macOS job, on this machine | 70 s | 23 s |
| Published files | Windows 23, Linux 18, macOS 19 | the same files with the same content |
| Full backend run before the push | | 20,695 passed, 8 min 53 s |

The machine was busy with other work. The old way ran first in the comparison, so part of its extra time may be a cold compiler.
CI times are not measured yet: the first run after the push shows them.

## Found on the way

- Four deliberate breaks, one each in a base class, a part of a partial class, a helper used elsewhere and a csv file, were all found.
- The first check of the choice passed while the choice ran too few tests. The review found it; the check was made stricter and then cut to one case
  per rule (M12).
- The packaging check did not notice a missing build step, which would have shipped an app without its database migrations. It does now.
- The documents listed which files run what, and the list was wrong twice. They name only the rule now and point to `-WhatIf` (M13).
- The first examination met 12 of 13 expectations. The thirteenth needs a real broken run, which the examine command cut off after 60 seconds; it
  may take ten minutes now. The second examination accepted all 13.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M13 hold; the whole-candidate review checked them. M1 is made exact by M5. |
| Docs prose | N/A for users. For developers: `CLAUDE.md`, the test-writing skill, `ARCHITECTURE.md`, `ci-learnings.md`, ADR-237, `/afk`, `/clean-ci` and the README of the CI actions are updated. |
| Screenshots | N/A, because no screen changes. |
| Demo data | N/A, because no feature is added. |
| Website assets | N/A, because no asset changes. |
| Clients (CLI, MCP) | N/A, because no route and no DTO changes. |
| Context map, `ARCHITECTURE.md` | ADR-270 N/A, because no context, term or edge changes. `ARCHITECTURE.md` now says that nothing chooses tests by module, and why. |
| Usage-data event | N/A, because users see nothing. |
| Expensive tests in the area | None: no test class that starts a host covers this subject. |
| Mutation | N/A, because no production C# or TypeScript changed. Deliberate breaks took its place. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- A change of only a document or a frontend file runs no backend test, as designed. A few fast rules read such files, for example
  `docs/settings/usagedata.md`; the full run finds a mistake there.
- The command that shows the switch reads the workflow conditions with a small reader of its own, beside the one in the test.
- No test in CI fails if `Test-Fast.ps1` stops calling the choice; only the examine command shows it.
- The printed "run it by name" command works from the repository root.
- The macOS package and GitHub's own reading of the switch are seen only in a real CI run.
- Nothing was run on Windows.
