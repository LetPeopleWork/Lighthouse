# Story 7042: GraphQL tests build the schema once

ADO Story #7042, tagged Continuous Improvement, no parent Epic. Size: S to M. Test code only.

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | No production code changes (P7). | 2027-01-02 |
| M2 | The methods a test class calls on the base class keep their names and arguments (P8). | 2027-01-02 |
| M3 | `TheSchemaLighthouseBuilds` shares the schema too if it fits the same solution; otherwise it stays as it is. This is the answer to Q4. | 2027-01-02 |
| M4 | The Story goes on after the measurement, with one slice. | 2027-01-02 |
| M5 | The design and its one slice are approved. | 2027-01-02 |
| M6 | Rigor for S1: `standard` (crafter and acceptance designer `sonnet`, reviewers and examiner `haiku`). | 2027-01-02 |

## DISCUSS (2027-01-02)

### The request, as written in ADO

> **Why.** The backend tests that ask the GraphQL schema in process (base class `GraphQlAtThePortTest`) build the whole schema
> again for every single test case: all types, fields and access rules of every module. On 2027-01-01, CI listed 10 test classes
> over the budget of 34 s. Six of them are of this kind, for example `LevelsOverGraphQlTest` with 40 cases (48 s) and
> `BacktestAndRealityCheckOverGraphQlTest` (67 s). Each field added to the schema can make all of these tests slower, and more of
> the app is moving to GraphQL.
>
> **What.**
> 1. **Measure first.** A case took about 350 ms locally. Find out how much of that is building the schema, and how much is the
>    services and the database. If the schema is only a small part, write down the numbers and close this Story.
> 2. Build the schema once per test class, or once per run, and share it between the cases. Each case keeps a database and
>    services of its own.
> 3. A test that puts a stand-in in place of a service, or adds to the schema, still gets what it asks for, with a schema of its
>    own where it needs one.
>
> **Done when.**
> - The time per case is written down before and after, split into schema, services and database.
> - The tests stay independent: nothing carries over from one case to the next, in any order.
> - No test was removed or weakened to save time.
> - The GraphQL classes that were over the budget are compared with the numbers above, from a CI run.
>
> **Not part of this.** The other four classes over the budget are slow for other reasons: `AccessModuleBoundariesArchUnitTest`,
> `KernelCatalogueArchUnitTest`, `RenameLevelTest` and `TestWebApplicationFactoryTest`.

### Who and why

A developer waits less for the GraphQL tests, locally and in CI, and a new field no longer slows down every one of them.

### Measured: the schema is the largest part

Commit `58b0fb4398`, five classes, 167 cases, 156 of which ask the schema. Debug build, other work on the machine, so the times are
rough; the shares matter. The one-off build of the database template (8 s, in the first case of the first run) is left out.

| Part of a case | 1 worker, sum | Share | 4 workers, sum | Share |
|---|---|---|---|---|
| **Schema** (getting the executor) | 39.9 s | **67 %** | 64.1 s | **62 %** |
| Services (registering, building the container) | 0.7 s | 1 % | 1.1 s | 1 % |
| Database copy and harness | 0.1 s | under 1 % | 0.2 s | under 1 % |
| Seeding and granting rights (database and product code) | 5.3 s | 9 % | 16.8 s | 16 % |
| Running the query and writing the answer | 7.8 s | 13 % | 11.6 s | 11 % |
| The rest (a class's own steps and checks) | 6.1 s | 10 % | 9.1 s | 9 % |
| All | 59.9 s | | 102.9 s | |

The median case takes 314 ms with one worker, 230 ms of it for the schema.

Raw numbers and the timing code are in `measure/`. To repeat: `git apply measure/time-per-case.patch`, build, set `PROBE_OUT` to a
file, run the same five classes, undo the patch. Never commit the patch applied.

### Baseline in CI (run 53201434614, 2027-01-01)

- 52 classes with 673 cases use the base class, directly or through a parent. They take 801 s of the 3,078 s of summed backend
  test time, about a quarter.
- Six are over the budget of 34 s:

| Class | Cases | Time |
|---|---|---|
| `BacktestAndRealityCheckOverGraphQlTest` | 45 | 67.2 s |
| `LevelsOverGraphQlTest` | 40 | 48.3 s |
| `BlackoutCalendarOverGraphQlTest` | 44 | 43.8 s |
| `MetricsReportsOverGraphQlTest` | 28 | 38.5 s |
| `WordsSwitchesAndFreshnessOverGraphQlTest` | 37 | 37.6 s |
| `ChangingAMetricsReportOverGraphQlTest` | 27 | 36.1 s |

Estimate, not a promise: if CI has the same shares, sharing one schema saves at most about 500 s of summed time.
`BacktestAndRealityCheckOverGraphQlTest` may stay over the budget, as the schema is only about half of its time.

### Promises

| # | Promise | Status |
|---|---|---|
| P1 | Cases that ask for the same schema share one, instead of each building it. | Confirmed (Story) |
| P2 | Each case has a database and services of its own. Nothing carries over, in any order and with classes running in parallel. | Confirmed (Story) |
| P3 | A case that puts a stand-in in place of a service gets that stand-in, and no other case does. | Confirmed (Story) |
| P4 | A case that adds to the schema gets its addition, and no other case sees it. | Confirmed (Story) |
| P5 | The same tests, by name, run before and after, and all are green. None is removed or weakened. | Confirmed (Story) |
| P6 | The time per case and the six classes above are compared before and after, the classes from a CI run. | Confirmed (Story) |
| P7 | No production code changes. | Confirmed (M1) |
| P8 | The methods a test class calls on the base class keep their names and arguments, because Story 6966 adds classes at the same time. | Confirmed (M2) |

### Slices (one slice agreed, M4; DESIGN settles its content)

| Slice | What a developer sees | Depends on | Size |
|---|---|---|---|
| S1 | The GraphQL tests share one schema, with P2 to P4 each proven by a test that can fail | – | S to M |

One slice is enough: sharing without the proof of independence would not be safe to ship.

### Questions for DESIGN

| # | Question | Owner |
|---|---|---|
| Q1 | Once per run or once per class? Per run saves most, if nothing in the schema is tied to a case. | Architect |
| Q2 | What does the built schema keep from the container it was built in (access rules, error handling, logging, caches)? Each such thing could carry over or miss a stand-in. `ErrorsLogged` is one to check. | Architect |
| Q3 | Do any stand-ins act while the schema is built, rather than while a query runs? Those cases need a schema of their own. | Architect |
| Q4 | `TheSchemaLighthouseBuilds` also builds the schema, for tests that only read it. Share it too? Answered by M3: yes, if it fits the same solution. | Maintainer |

### Working beside Story 6966

Story 6966 goes first for heavy runs and pushes. It adds test classes on this base class, so "after" is measured on the same five
classes as "before".

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | N/A, because no action, page or data is added. The tests of access rules must keep proving the same (P5). |
| Lighthouse-Clients CLI / MCP | N/A, because no API route or DTO changes. |
| Website marketing surface | N/A, because users see nothing. |
| Context map | N/A, because only test code changes: no context, term, event or UI surface. |

## DESIGN (2027-01-02)

How sure each claim is: **ran** = tried on this machine today with a throwaway prototype, next to other work, so times are rough.
**read** = from the code. **assumed** = not checked.

### The answer in short

The schema is built **once per run** and every case asks it with its own services. Only a case that adds to the schema builds one
of its own.

```
BEFORE                                      AFTER
each case                                   once per run
  services + schema (230 ms) + database       TheSchemaLighthouseBuilds: schema, built at the first question
                                            each case
                                              services + database, handed over with each request
                                            a case that adds to the schema
                                              services + schema of its own + database, as before
```

### What a built schema keeps (Q2)

| What | Whose it is when the schema is shared | How sure |
|---|---|---|
| Access checks (`UnitAccessCheck`) | The case's: they ask the services of the request | read, ran |
| Arguments of fields, data loaders, the clock of the time limit | The case's, for the same reason | read, ran |
| The log that `UnexpectedGraphQlErrors` writes to | **The schema's.** `ILoggerFactory` is the only service the schema is handed (`AddApplicationService` in `GraphQlApi.cs`) | read |
| Which arguments count as services | **Decided while the schema is built**, by what is registered then | read |
| Parsed queries | Shared. They hold no data of a case | assumed; all cases green |

So two things need care: the log, and a complete set of registrations.

### Decisions

| # | Decision | Why |
|---|---|---|
| D1 | One schema per run, not per class (Q1). | Nothing in it belongs to a class. Per class would still build about 50. |
| D2 | `TheSchemaLighthouseBuilds` owns the shared schema, in a file of its own. Without an addition it hands out the shared one, with an addition a new one. This includes its readers (M3). | One place says what is registered. `CommittedGraphQlSchemaTest` then proves that the schema all cases use is the committed one. |
| D3 | The shared schema gets a log that passes each line on to the case that is asking. `WhenAsked` names that case in an `AsyncLocal` before it runs the query. | Classes run in parallel, so a plain static field would mix their logs. |
| D4 | A case builds a schema of its own exactly when it passes `moreSchema`. Stand-ins for services never need one (Q3). | No stand-in acts while the schema is built. |
| D5 | The case's container keeps its GraphQL registrations. | It needs the data loaders, and some tests build a container from the same registrations. Registering costs 3 ms. |
| D6 | A rule fails when the schema is handed any service other than `ILoggerFactory`. | Such a service would silently come from the shared container, and a stand-in for it would be ignored. |

Rejected:
- **One schema per class:** saves less and needs the same care for the log.
- **One container for everything, reset between cases:** breaks P2.
- **Fewer fields in a test's schema:** the tests would no longer ask the schema Lighthouse has.
- **A cache of schemas with additions, by addition:** only a handful of cases add something.

### One difference to know

Today a case that forgets to register a service gets a schema in which that argument is not a service. With the shared schema it gets
an error that the service is missing, when it asks. That is how the product behaves, and no case depends on the old way (ran).

### What the prototype showed (ran)

All classes on the base class, 674 cases, 4 workers, the same tests by name, all green both times:

| | Today | Shared |
|---|---|---|
| Summed time | 420 s | 264 s |
| Time of the run | 1 min 46 s | 1 min 7 s |
| `BlackoutCalendarOverGraphQlTest` | 22.5 s | 2.1 s |
| `LevelsOverGraphQlTest` | 25.6 s | 13.9 s |
| `WordsSwitchesAndFreshnessOverGraphQlTest` | 20.2 s | 10.6 s |
| `MetricsReportsOverGraphQlTest` | 17.0 s | 4.2 s |
| `ChangingAMetricsReportOverGraphQlTest` | 16.4 s | 2.9 s |
| `BacktestAndRealityCheckOverGraphQlTest` | 32.5 s | 42.6 s |
| The same Backtest class alone, 1 worker, twice | 26.4 and 26.8 s | 16.4 and 16.6 s |

The Backtest class calculates a lot. In the shared run it was slower only while other classes ran beside it, so its time in CI is open.
The saving is about 37 % of the summed time, less than the 62 % share of the schema.

### Slice

| Slice | What a developer sees | Size |
|---|---|---|
| S1 | The GraphQL tests share one schema, and tests prove that cases stay apart | S |

Order of commits: first move `TheSchemaLighthouseBuilds` to its own file with nothing else changed, then the sharing with its tests.

Files: `Acceptance/GraphQl/GraphQlAtThePortTest.cs` (changed), `Acceptance/GraphQl/TheSchemaLighthouseBuilds.cs` (new), one new test
class and the rule of D6. No production file (M1). The base class keeps its methods (M2).

### What proves it

| Promise | Proof | It fails when |
|---|---|---|
| P1 | Two requests of different cases are answered by the same schema object | the schema is built per case again |
| P2 | Two scenarios alive at the same time are asked in turn; each answers from its own database | services come from the shared container |
| P2, log | An unexpected error in one of them is in its log only | the log is one static field, or is not passed on |
| P3 | A stand-in in one of them is not seen by the other | as for the database |
| P4 | A field added by one case is refused as unknown in the other | the addition reaches the shared schema |
| D6 | The rule over the product's code | someone hands the schema another service |
| P5 | The list of test names before and after, and the full backend run | a test is gone |
| P6 | `measure/` locally; the six classes from a CI run after the push | – |

A row that an existing test already proves is not added. `UnitReportsOverGraphQlTest` already covers that an error reaches the log.

### What does not apply

| Topic | Answer |
|---|---|
| ADR, context map, `ARCHITECTURE.md` | N/A, because only test code changes. |
| Loading and failure looks, UI sketch | N/A, because users see nothing. |
| Formal model | N/A: the shared object does not change after it is built, so there are no states to explore. |
| Expensive tests in the area | This Story is about them. No host test is touched. |
| Maintainer decisions | M1 to M4 are followed. |

## DEVOPS (2027-01-02)

| Topic | Answer |
|---|---|
| Platform risk | None: no deployment, configuration, pipeline or dependency changes. |
| Usage-data event | N/A, because users see nothing and no product code changes. |
| What to watch | The six classes in the `test-timings-backend` artifact of the first CI run after the push (P6). |

## DELIVER: measured after the change (2027-01-02)

The five classes of the first measurement, 167 cases, commit `cf1f8a2fae`, same machine and method. `measure/time-per-case.patch` now
fits the code after the change; the version for the code before is in the history of that file.

| Part of a case | 1 worker, before | after | 4 workers, before | after |
|---|---|---|---|---|
| **Schema** | 39.9 s | **1.3 s** | 64.1 s | **3.9 s** |
| Services | 0.7 s | 0.6 s | 1.1 s | 0.9 s |
| Database copy and harness | 0.1 s | 0.1 s | 0.2 s | 0.2 s |
| Seeding and granting rights | 5.3 s | 6.6 s | 16.8 s | 16.2 s |
| Running the query and writing the answer | 7.8 s | 7.8 s | 11.6 s | 11.9 s |
| All | 59.9 s | 22.5 s | 102.9 s | 42.4 s |
| Median case | 314 ms | 64 ms | 536 ms | 126 ms |

What is left for the schema is the one build, the cases that wait for it, and the cases that add to the schema.

All classes on the base class, 4 workers, the same 674 tests by name, all green before and after:

| | Before | After |
|---|---|---|
| Time of the run | 1 min 46 s | 38 s |
| Summed time | 420 s | 152 s |
| `BacktestAndRealityCheckOverGraphQlTest` | 32.5 s | 22.0 s |
| `LevelsOverGraphQlTest` | 25.6 s | 6.8 s |
| `BlackoutCalendarOverGraphQlTest` | 22.5 s | 1.7 s |
| `WordsSwitchesAndFreshnessOverGraphQlTest` | 20.2 s | 4.5 s |
| `MetricsReportsOverGraphQlTest` | 17.0 s | 2.9 s |
| `ChangingAMetricsReportOverGraphQlTest` | 16.4 s | 1.9 s |

Less other work ran on the machine during the last run, so part of this gain is not from the change. The split per case shows what is:
only the schema's time went away. The comparison from CI is in the
evolution record: all six classes are within their budget.
