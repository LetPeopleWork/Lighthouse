# Story 7042: the GraphQL tests build the schema once

ADO Story 7042. Delivered 2027-01-02 in one slice on the nwdes route. Only test code and the test-writing guide change.

## What was delivered

- **One built schema for the whole test run.** Each request brings the services of its own case, so a case keeps its own database,
  stand-ins and log. A case that adds to the schema still gets a schema of its own.
- **A check on what the schema is handed.** It fails when the product hands the schema any service besides the log.
- **A paragraph in the test-writing guide** on how a test uses the shared schema.

## Numbers

| What | Before | After |
|---|---|---|
| The 52 GraphQL classes, 674 tests, 4 workers, this machine | 1 min 46 s | 38 s |
| Median case of five classes, 1 worker | 314 ms | 64 ms |
| Share of the schema in a case, 1 worker | 67 % | 6 % |
| Full backend run | not measured | 9 min 53 s, 21,463 passed |

After a rebase onto Story 6966 (14 commits), 899 GraphQL and schema tests passed, its new ones included.

Less other work ran on the machine during the last run of the 52 classes, so part of that gain is not from the change.

In CI, summed seconds per class, budget 34 s (run 53201434614 before, run 53275120020 after):

| Class | Before | After |
|---|---|---|
| `BacktestAndRealityCheckOverGraphQlTest` | 67.2 s | 28.8 s |
| `LevelsOverGraphQlTest` | 48.3 s | 11.4 s |
| `BlackoutCalendarOverGraphQlTest` | 43.8 s | 2.6 s |
| `MetricsReportsOverGraphQlTest` | 38.5 s | 4.5 s |
| `WordsSwitchesAndFreshnessOverGraphQlTest` | 37.6 s | 7.3 s |
| `ChangingAMetricsReportOverGraphQlTest` | 36.1 s | 3.1 s |
| All classes on the base class | 801 s, 673 tests | 219 s, 722 tests |
| All backend tests | 3,078 s | 2,433 s |
| CI step "Test Backend" | 15 min 7 s | 12 min 45 s |

All six are within the budget. Runs differ by themselves, and Story 6966 added tests in between, so the last two rows are not only due to this Story.

## The examination

It closed as **indeterminate**: three expectations met, none unmet, three not examined. nwdes has no waiver for "not examined", so its record
stays that way. The maintainer accepted it on 2027-01-02 on this evidence instead of having a new examine command built:

| Not examined | Evidence |
|---|---|
| E2, results do not depend on the order of cases or on classes run in parallel | The 52 classes and the full backend suite pass with classes in parallel. A deliberately changed order was never run. |
| E5, no test is removed or weakened | No test name is gone, 6 are new, no production file differs. One existing test file changed, and no assertion line was removed from it. |
| E6, a check fails when the schema is handed another service | `IServiceScopeFactory` was handed to the schema as well: the check failed and named both services. The change was undone. |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M6 hold: no production change, the methods of the base class keep names and arguments, the schema reader is shared too, one slice, the approved design, rigor `standard`. The acceptance of the examination is recorded above. |
| Docs prose | N/A for users, because they see nothing. For developers: the backend half of the test-writing skill. |
| Screenshots | N/A, because no screen changes. |
| Demo data | N/A, because no feature is added. |
| Website assets | N/A, because no asset changes. |
| Clients (CLI, MCP) | N/A, because the clients are being retired and no route or DTO changes. |
| Context map, `ARCHITECTURE.md` | N/A, because no context, term or edge changes. |
| Usage-data event | N/A, because there is nothing new to use. |
| Expensive tests in the area | They are the subject. No host test is touched. |
| Mutation | N/A, because no production code changed. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- `BacktestAndRealityCheckOverGraphQlTest` stays the slowest class (22 s on this machine). What the rest of its time goes into was not measured.
- No test runs the cases in a deliberately changed order.
