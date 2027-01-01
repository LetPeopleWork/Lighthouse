# Mutation testing — 6966 part A, slice S2 (blackout days and recurring rules over GraphQL)

Run 2027-01-01 against `af8220e06`, changes since `fc48523e5`. Gate is 80 % kill rate on each module, on both stacks.

| module | score, first run | score, after the kill round | tested | killed | survived or uncovered | timeout |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, Organisation set-up | 97.50 % | **97.50 %** | 40 | 39 | 1 | 0 |
| Backend, the two controllers and their shared answer in `API/` | 66.67 % | **66.67 %** | 3 | 2 | 1 | 0 |
| Backend, both together | 95.35 % | **95.35 %** | 43 | 41 | 2 | 0 |
| Frontend, `src/modules/organisation` | 83.05 % | **100 %** | 59 | 59 | 0 | 0 |
| Frontend, the changed lines in `src/modules/flow-metrics` | 100 % | **100 %** | 3 | 3 | 0 | 0 |
| Frontend, the changed lines of `BlackoutSettings.tsx` | 0 % | **0 %** | 2 | 0 | 2 | 0 |
| Frontend, all together | 81.25 % | **96.88 %** | 64 | 62 | 2 | 0 |

The three backend mutants in `API/` and the two on the settings page are too few for a score of their own: what is left
there is one message nothing can reach and two dependency lists no test can tell apart (see below).

Configs: `stryker.6966-A-S2.backend.json`, `stryker.6966-A-S2.frontend.json`, `vitest.stryker.6966-A-S2.mutation.ts`.

## Backend

`BlackoutCalendarOverGraphQlTest` sits under `Tests/Acceptance/` and is in the filter: it runs the schema in process and
starts no host.

### Accepted survivors
- `CalendarWriteAnswers` line 16 and `ChangeBlackoutCalendarFields` line 58, the message of `_ => throw ...`:
  `CalendarWriteOutcome` has a private constructor, so no value reaches the arm.

### Not tested, because they do not compile
- Ten removed blocks in the two services, which return a refusal or build the entry. Without the block a variable is
  used before it is set, so the compiler catches the defect.

## Frontend

### Closed by this pass
- `blackoutCalendarOperations.ts`: four weekdays as they are sent, five as they are read, and a rule that lost its end
  date on reading. `blackoutCalendarOperations.test.ts` sends and reads the whole week and a rule that ends.

### Accepted survivors
- `BlackoutSettings.tsx` lines 109 and 114, the dependency list of the two reads: the API in the context never changes
  while the page is open.

### Learned
- The first start failed before any mutant: with the backend run beside it, one test of the metrics tab was too slow
  ("loading" instead of "ready"). Alone it passed. Run the two stacks one after the other when whole pages are in the list.
- The kill round measured the whole changed file again and took under 5 minutes, against 16 for the first run: a small
  logic test kills the weekday mutants at once, where before every page test ran for each of them.
