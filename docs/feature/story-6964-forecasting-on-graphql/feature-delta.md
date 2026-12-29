# Feature Delta: story-6964-forecasting-on-graphql

**ADO**: Story #6964 *Forecasting moves to GraphQL*, under Epic #6959. Builds on #6963 (Flow metrics), which is in DELIVER.

**Read first**: ADR-301 (rules for every module), `docs/feature/epic-6959-graphql-foundation-and-reports/feature-delta.md` (G1 to G10) and
`docs/feature/story-6962-work-items-on-graphql/feature-delta.md`, which takes the forecasts shown on items.

## Wave: DISCUSS / Request (verbatim)

Maintainer, 2026-12-27:

> pls run the waves before deliver (we do deliver another day), for stories 6962 and 6964. keep commits local, we will push tomorrow.

> onte that the lfow metrics to graphql is already adding a tiny endpoint for forecasts right now (see parallel session in worktree)

Story #6964:

> Forecasts of items, units and Deliveries, and manual forecasts. The module's frontend code lives in its own folder and uses the generated
> types; its hand-written API models and REST service go away. Its queries and mutations, with its own schema types and real enums, live in
> the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated.

## Wave: DISCUSS / What the code shows (2026-12-27)

Read on the branch of #6963 at `dc25e11db`, whose second slice is not merged yet.

- **Four calculations and two changes.** Manual forecast, new item forecast, backtest and reality check are `POST` but change nothing. The two
  changes ask for a new forecast: of one upper unit, and of every upper unit a leaf unit works for.
- **The calculations are written in the controllers**, blackout days, percentiles and the "or less" reading of new items included.
- **All four exist for a leaf unit only.** They need its throughput.
- **One view holds the state of three forecasts** (`TeamForecastView.tsx`, 481 lines). It waits for typing to stop and drops late answers.
- **The backtest refuses four kinds of date ranges with a sentence** that the user reads in the error message.
- **Dates travel as points in time.** The manual and the new item forecast send the picked day with the browser's time of day, in UTC. The backtest
  sends plain days.
- **The forecast part of the schema exists since #6963** (`Modules/Forecasting/Adapters/GraphQl`), with the forecasts on `FlowItem`.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| D1 | **The forecasts of Deliveries move with #6961.** Their screens move once, as a whole | Confirmed (maintainer, 2026-12-27) |
| D2 | **The forecasts shown on items move with the lists in #6962** | Confirmed (maintainer, 2026-12-27) |
| D3 | So this Story covers the Forecast tab of a leaf unit and asking for a new forecast. #6962 and #6964 can be delivered in any order | Follows from D1 and D2 |
| D4 | Nothing changes for the user, except that a forecast counts to exactly the day picked (E4) | Confirmed (G5 of the Epic; the exception by the maintainer, 2026-12-27) |
| D5 | The list of fields for the forecast filter (`forecast-filter/schema`) is a setting and moves with #6966 | Confirmed (maintainer, 2026-12-27) |
| D6 | One nwdes feature with three slices | Confirmed (maintainer, 2026-12-27) |

## Wave: DISCUSS / Promises

| # | Promise |
|---|---|
| P1 | Manual forecast, new item forecast, backtest and reality check give the same results as before for the same input, apart from E4 |
| P2 | Someone who may not read a unit gets "not allowed" and no numbers, whether or not it exists; someone who may gets "not found" for a number that does not exist |
| P3 | On a level without its own throughput these forecasts answer "not available" (null) |
| P4 | A backtest with dates that do not fit says why, in the same words as today |
| P5 | A late answer to an earlier input never replaces the newer one |
| P6 | A failed forecast shows the same message as today, and the last result stays |
| P7 | With too little data the forecast says so, as today |
| P8 | Someone with write access to a unit can ask for a new forecast. For a leaf unit that means every unit it works for, and the answer says how many |
| P9 | Asking again always leads to a new forecast, even when nothing changed |
| P10 | An operator finds each reality check in the log, as today |
| P11 | The REST addresses answer as before and are marked deprecated |
| P12 | Without write access the answer is "not allowed", for a missing unit "not found", and in both cases no forecast is asked for and nothing is forgotten |

**Exploration judgment:** skipped. No behaviour is new.

## Wave: DISCUSS / Not in this Story

Forecasts on items (#6962) and of Deliveries (#6961); forecast inputs and SLE risk (#6963, slice B3); the settings of a forecast (#6966);
forecasts of new kinds or for other levels; removing REST (#6969).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. The unit read guard on the four calculations, the unit write guard on asking for a new forecast, as today |
| Lighthouse-Clients CLI / MCP | None. The clients go away; REST stays until #6969 |
| Website marketing surface | N/A, because users see no change |
| Context map (ADR-270) | Forecasting. No new concept, term, event or edge |
| UI surface (ADR-271) | N/A, because the Forecast tab stays on the unit's page |
| Improvement backlog | Checked 2026-12-27. #6780 (process behaviour chart for Delivery forecasts) is a feature idea, not a step before this. No open improvement item touches this code |

## Wave: DESIGN / Decisions (accepted by the maintainer, 2026-12-27)

| # | Decision | Why |
|---|---|---|
| E1 | **The four calculations are fields on `Unit`**, each with its own input, and null on a level that does not have them | They change nothing, so they are queries. Same form as SLE risk in #6963 |
| E2 | **The calculations move into `Application` first**, behaviour-free, one class each: `ManualForecasts`, `NewItemForecasts`, `Backtests`; the reality check gets its filter status and log line there. REST and GraphQL both use them | ADR-301 |
| E3 | **One mutation, `updateForecasts(unit)`**, for every level. It answers how many forecasts were asked for: one for an upper unit, one per unit worked for on a leaf unit | One operation for all levels (G3, G4). The two REST calls do the same thing |
| E4 | **Days travel as days (`LocalDate`)**, everywhere | The user picks a day. Today the time of day and the time zone of the browser go along, so in some time zones and at some hours a forecast counts one day more or less. The result can therefore differ by one day from before, and is then the right one |
| E5 | The four refusals of a backtest are reasons in the answer, as an enum. The frontend holds the four sentences | ADR-301 rule 7. The user can cause them by picking dates |
| E6 | The filter choice becomes an enum: `AS_CONFIGURED`, `ON`, `OFF` | Today it is a yes, a no or nothing |
| E7 | **The state of each forecast moves into a hook of its own**: input, waiting for typing to stop, late answers, result | One file holds three of them today; the rules can then be tested without a screen. The reality check has no waiting and no late answers: its button is blocked while it runs, and it keeps that rule |
| E8 | Every run asks the server again; no result is kept. A failed run keeps the last result and shows the message | As today (P5, P6). A forecast is a simulation, so two runs may differ slightly |
| E9 | The fields are marked safe to compress, `updateForecasts` is not. Each calculation gets a high cost, so one request cannot ask for many | No secret in the answers. Each one runs a simulation |
| E10 | **The hook keeps the input with its result.** The headings ("When will 12 Work Items be done?") read it from there | A failed run keeps the last result, so the current input must not label it. The days are read as days of the calendar, because `new Date("2027-01-10")` shows the day before west of UTC |

### Schema (shape, not every field)

```graphql
type Unit {
  manualForecast(remainingItems: Int, targetDate: LocalDate, filter: ForecastFilterChoice! = AS_CONFIGURED): ManualForecast
  newItemForecast(historyFrom: LocalDate!, historyTo: LocalDate!, targetDate: LocalDate!, itemTypes: [String!]!): NewItemForecast
  backtest(input: BacktestInput!): BacktestPayload          # backtest or refusal { reason }
  realityCheck(filter: ForecastFilterChoice! = AS_CONFIGURED): RealityCheck
}
type ManualForecast {
  dates: [ForecastDate!]!  itemCounts: [ItemCountForecast!]!  likelihood: Float
  filterApplied: Boolean!  excludedSummary: String  hasSufficientData: Boolean!
}
type Mutation { updateForecasts(unit: UnitKey!): UpdateForecastsPayload! }   # requested: Int!
```

`ForecastDate` is the type #6963 added. The readings of the reality check (`Determination`, `CellOutcome`, `LevelReading`,
`SufficiencyReason`, `CurrentSettingStanding`, `NotTestedReason`) become enums of the schema. In the backtest a level without it answers null
before its dates are checked.

## Wave: DESIGN / Reuse

| Piece | Choice | Why |
|---|---|---|
| `IForecastService`, `IForecastThroughput`, `IForecastRealityCheckService`, `IUnitThroughput`, `IBlackoutPeriodService`, `IForecastUpdater`, the fingerprint store | REUSE | The calculation itself does not change |
| Code in `ForecastController` and `ForecastRealityCheckController` | EXTEND (move, E2) | Logic in HTTP code |
| `ForecastDate`, `ForecastingModule.AddForecastingToSchema` | REUSE | From #6963 |
| `[UnitRead]`, `[UnitWrite]`, `[SafeToCompress]`, `[ReplacedByGraphQl]`, `UnitKey`, `askGraphQl`, `ServicePortHarness` | REUSE | From #6960, #6970 and #6963 |
| `ManualForecaster`, `NewItemForecaster`, `BacktestForecaster`, `RealityCheck*`, `realityCheckCopy.ts`, `realityCheckGrading.ts` | REUSE (move into the frontend module) | They take plain data |
| `useDebouncedRevisionRun` and the late-answer rule in `TeamForecastView` | EXTEND | Becomes one hook the three use (E7) |
| `ManualForecasts`, `NewItemForecasts`, `Backtests`, `ForecastRequests` | CREATE_NEW | Nothing answers these outside HTTP |
| `ForecastService.ts`, the REST schemas in `models/Forecasts`, `refreshForecastsForPortfolio`, `updateForecastsForTeamPortfolios` | REPLACE | By the reads and generated types. The view models Deliveries and items show stay until #6961 |

## Wave: DESIGN / Boundaries

```text
     Forecast tab ─► src/modules/forecasting ─► Unit.manualForecast · newItemForecast · backtest · realityCheck
     quick settings ─► src/modules/forecasting ─► Mutation.updateForecasts
                                                   │
        Modules/Forecasting/Adapters/GraphQl ──────┤◄── ForecastController (REST, deprecated)
                                                   ▼
        Modules/Forecasting/Application   ManualForecasts · NewItemForecasts · Backtests · reality check · ForecastRequests
                 │ Contracts only                        │
                 ├─► Flow metrics        throughput      └─► update queue (as today)
                 ├─► Organisation set-up units, blackout days
                 └─► Work Items          which units a leaf unit works for
```

- **Contexts:** no new edge.
- **Kernel classes:** checked. The `RealityCheck*` records and their enums in `Models/Forecast` are still held by REST and move with #6978.
- **Frontend:** `src/modules/forecasting` with `reads/`, `manual/`, `new-items/`, `backtest/`, `reality-check/` and one public entry.
- **External calls:** none.

## Wave: DESIGN / Looks

No new screen and no changed look, so no sketch to approve.

| View | Data on its way | Could not be loaded |
|---|---|---|
| Manual, new item forecast and backtest | As today: the last result stays until the new one is there | As today: the message at the edge of the screen; the last result stays |
| Reality check | As today | As today: the message in its place |

Keeping the last result without a sign that a new one is coming goes against the rule for new views. It is today's look and stays under D4.

## Wave: DESIGN / Slices

Every slice starts with behaviour-free commits that move the calculation it needs (E2).

| Slice | Delivers | Promises | Rigor (accepted, 2026-12-27) |
|---|---|---|---|
| **S1** (skeleton) | Manual forecast and new item forecast. Brings the frontend folder, the shared hook and days as days (E4) | P1, P2, P3, P5, P6, P7 | `thorough` |
| **S2** | Backtest and reality check | P1, P4, P10 | `standard` |
| **S3** | Asking for a new forecast on any level. The old frontend service goes; REST is marked deprecated | P8, P9, P11, P12 | `standard` |

### Where every REST address goes

| REST | GraphQL | Slice |
|---|---|---|
| `POST forecast/manual/{id}` | `unit.manualForecast` | S1 |
| `POST forecast/itemprediction/{id}` | `unit.newItemForecast` | S1 |
| `POST forecast/backtest/{teamId}` | `unit.backtest` | S2 |
| `POST forecast/reality-check/{teamId}` | `unit.realityCheck` | S2 |
| `POST forecast/update/{id}`, `POST forecast/update-portfolios-for-team/{teamId}` | `updateForecasts` | S3 |

## Wave: DESIGN / Tests

- Oracles drive the schema in process with the real access rules, no web host. One row per promise, on a leaf unit and on an upper unit.
- **Same results (P1):** the draws of the simulation are fixed through `IDrawStreamFactory`, the throughput is uneven and the range holds a blackout
  day. Then swapped percentiles or a lost "or less" reading of new items makes the comparison with REST fail.
- **Days (E4):** a frontend test in the project that runs west of UTC, and one late in the evening, send the picked day.
- **Asking for a forecast (P12):** a refused request leaves the queue and the stored fingerprints as they were.
- **Backtest:** one row per reason, at the border of each rule.
- **Frontend:** the hook's rules in `.test.ts` (waiting, late answer, failed run, the label of a kept result); one component test per forecaster.
- **Formal model:** not used. The late-answer rule exists and stays one counter.
- **E2E:** no spec waits for these addresses. `perf/helpers/rounds.ts` starts a forecast over REST and keeps doing so until #6969.

### Slow tests in the area (CI run 52131958339)

"Host" means: on the list of tests that still start a web host.

| Slice | Test class or file | Tests | Time | Plan |
|---|---|---|---|---|
| S1 | `RecurringBlackoutRules`: `IntervalRule`, `ByDateForecast`, `DownstreamParity`, `WeekendsForever` (host) | 8 | 2.4 s | Service port, on `ManualForecasts` |
| S1 | `BlackoutForecastShift`: `ItemPrediction`, `TeamForecast`; `InstanceDayForecastWindowIntegrationTest`, `ForecastControllerCalendarDayAnchorTest` (host) | 13 | 1.6 s | Service port or unit level |
| S2 | `ForecastRealityCheck.Slice01OneSentenceAboutYourSamplingWindowTest` | 51 | 27.0 s | Read first; the grading rules to unit level |
| S2 | `ForecastRealityCheck.Slice06AnOperatorSeesEveryRealityCheckTest` (host) | 10 | 9.3 s | Service port; the log line is written in `Application` |
| S2 | `Contracts.Forecasting.RealityCheckWireContractTest` | 28 | 18.5 s | Wire contract of REST; stays until #6969, rows about rules move |
| S3 | `SkipUnchangedForecasts.UnchangedRoundsSkipAtThePortTest` (already at the service port since Story #6380; its host class of 9 rows and 25.6 s is gone) | | | Only its helper changes: it asks `ForecastRequests` |
| S3 | `ForecastControllerAuthorizationTests` (host) | 2 | 0.6 s | Covered by the guard rows of S3; delete if so |
| stay | The other `SkipUnchangedForecasts` classes, `DependencyAwareForecasting`, the container tests | | | Their subject is the forecast run, not an answer |
| S2 | `TeamForecastView.realityCheck.*.test.tsx` (six files) | 124 | 31.3 s | Copy and grading onto their functions; keep a few for the wiring |

## Wave: DESIGN / Risks

1. **#6963 is not finished.** Its slice B3 moves the forecast inputs and the throughput charts that the Forecast tab shows, in the same files. DELIVER of
   this Story starts after #6963 is merged, with a check of the names in this file.
2. **A result differs by one day after the update** (E4). It is wanted, and the release notes may need a line; the maintainer decides.
3. **A wide question starts many simulations.** The cost (E9) limits it; S1 asks for its two at once and for more than allowed,
   S2 for all four.

## Wave: DEVOPS (2026-12-27)

- **Platform risk:** none. Same process, port and database; no migration, no new secret, no new pipeline stage.
- **Rollback:** the previous release. REST stays, so an old browser tab keeps working during an update.
- **OpenAPI contract (ADR-297):** six addresses become deprecated in `openapi/v1.json`; that is no breaking change.
- **Usage data:** N/A for new events, because users get nothing new to use. `TeamManualForecastRun` and the event of the reality check come from the
  browser after a result arrived; S1 and S2 keep them, with a test.

## Wave: DESIGN / Review (2026-12-27)

An independent review took two rounds, together with #6962. All its findings on this Story are worked in above, and the second round approved it. The
review read the code; nothing was built or run.

## Before DELIVER

1. Done: the maintainer accepted the design and the rigor per slice on 2026-12-27.
2. #6963 is merged as a whole, because its slice B3 works in the same files, and the names in this file are checked against the merged code.
3. The maintainer says so. The Story stays in `Next` until then.

## Wave: DELIVER / Start (2026-12-29)

The maintainer said to start. #6963 is closed and merged (`03ffa25e8`). One nwdes feature, `story-6964-forecasting-on-graphql`, in the worktree without
a lane; its S1 to S3 are the slices above, with the rigor accepted there.

**Check against the merged code.** Every type and helper of the reuse table is there under its name. No sketch is due, because no look changes.
Two points for the design record, both inside the accepted decisions:

- `ForecastDate.expectedDate` of the schema (#6963) is a point in time. E4 says days travel as days, everywhere.
- REST takes points in time and must answer as before (P11), while the calculations in `Application` take days (E2, E4).

**Decisions for the run (maintainer, 2026-12-29).** They bind every later step.

| # | Decision |
|---|---|
| V1 | AFK mode. Each slice ends with refactor, review and its own mutation run, and is pushed on its own with CI watched |
| V2 | When `origin/main` moved before a push: merge it if possible, rebase if not. Both stacks are built again before the push. A conflict that is not trivial is a stop |
| V3 | The heavy runs of Epic #6299, which runs in the main checkout, go first |

### Design record (2026-12-29)

`architecture.md` of this folder. No accepted decision failed in the code.

| # | Choice (engineering, open to revision) | Why |
|---|---|---|
| X1 | `ForecastDate.expectedDate` of the schema becomes a `LocalDate` in S1. REST and the record in `Application` keep their type | E4. One production reader, `flowItemFields.ts`; the value was always midnight UTC of a day |
| X2 | The new item forecast over REST passes `from` = day of the start and `to` = `from` + whole days between start and end | The only input where a plain conversion to days changes a REST answer: a range with times of day. The manual forecast already reads only the day, the backtest takes days |
| X3 | Order of refusals over GraphQL: access, existence, level (null), dates. REST keeps its order | ADR-301 rule 6 and the schema section above |
| X4 | Each calculation costs 200 of the 1000 a request may cost: all four together pass, a fifth is refused | E9 |
| X5 | A history of new items whose start is after its end is an invalid request over GraphQL. REST behaves as today | A wrong question, not a crash |
| X6 | Clearing an input counts as the newer input. Until now a late answer could appear under an empty field | P5 |
| X7 | `TeamForecastView.tsx` stays in `pages` and only puts the pieces of the module together | Six test files stand in for it |
| X8 | No limit on how far away a target date may be. GraphQL ends a request after 30 seconds (documentation, not measured), REST had no limit | As today for any date a reader would pick; recorded as a risk |

**For the release notes, at /release:** a forecast counts to the day picked, and Feature lists that read over GraphQL show the right day west of UTC.

**More decisions of the maintainer (2026-12-29)**

| # | Decision |
|---|---|
| V4 | P6 is narrowed: a failed forecast shows the same message as before, except for the technical text of an unexpected server error. That one may be the text GraphQL gives, as in the charts and reports already moved |
| V5 | No review windows between the slices. The summary of each slice is still posted |
| V6 | After S3: finalize, push, close the Story once CI is green, then hold. No new Story starts |
| V7 | The frontend of the module moves into `src/modules/forecasting`, and on both stacks the slow tests in the area become fast ones where that is possible. Each slice summary names what moved and what did not, with the reason |

**Design review, round 1 (2026-12-29): rejected** with three gaps in the lists of files, none in the approach. X2, X4 and the order of refusals held when
the reviewer tried to refute them. One note is taken as a rule for the tests: REST and GraphQL ask the same class, so comparing the two cannot
see a calculation that broke on the way. The oracles therefore hold written-out figures, taken from REST before the move.

**Design review, round 2 (2026-12-29): accepted**, no open finding. Expectation E8 still carries the wording of P6 from before V4: the dispatch of the
last examination names the narrowed promise.

### S1: what its tests settled (2026-12-29)

| # | Choice | Why |
|---|---|---|
| X9 | The hooks are `useManualForecast(unit, hasForecastFilter)` and `useNewItemForecast(unit)`. What a hook returns is handed to its form | The design named the hooks, not what they take. The tests drive the form and read the screen, so names inside stay free |
| X10 | The headings of `NewItemForecaster` read the kept input, so the form changes by more than its imports | E10. The design record said both |
| X11 | `NewItemForecast` answers `itemCounts` with a percentile and a count, as `ManualForecast` does | Its fields were not listed |

`AS_CONFIGURED` and `ON` give the same answer today, for REST as well, so no test can tell them apart.

**What a user can notice after S1.** All of it follows from E4, E10 and P5; none of it is a new look.

1. A forecast counts to exactly the day picked, also around midnight, and Feature dates behind the metrics charts are right west of UTC.
2. An answer that comes late no longer appears after the input was cleared, the mode switched, a day removed or another unit opened. The result of the
   unit left goes at once.
3. After a failed run, the headings of the new item forecast name the types and the day of the result still shown.
4. While a day of the new item forecast is half typed, the message is the existing sentence "Failed to run new item forecast. Please try again."
   instead of a technical text of the server.

### S2: what its tests settled (2026-12-29)

| # | Choice | Why |
|---|---|---|
| X12 | `ForecastRealityCheck` takes the unit's name from the page (`unitName`), so it changes by more than its imports | The label of its table names the unit, and the answer no longer carries that name. Nothing changes on the screen |
| X13 | `backtest/backtestDays.westOfUtc.test.ts` belongs to the tests written before the code: the days asked for and the days answered, west of UTC. It is frozen like the others, but the nwdes record does not name it, so the host checks that it stays unchanged | The other tests run in Zurich only, where a day read as UTC still shows as that day. The first review asked for it. The record cannot be closed again: 15 entries of S1 name files that S1 moved or deleted, and S1 is delivered |
| X14 | `useBacktest(unit, hasForecastFilter)` and `backtestRefusalSentence(reason)` are the names the tests bind; the answer is `backtest { backtest refusal { reason } }` | The design named the hook and the enum, not their form |
| X15 | `BacktestPeriods` and `BacktestRefusalReason` live in the module's Application, not in its Domain. The nwdes design record still names the Domain paths, because it cannot be closed again (see X13) | The old address checks the dates before it looks up the unit and words the refusal, so `ForecastController` uses both types. The boundary rule lets the API reach Application and not Domain, and its list of exceptions may only shrink. `ItemCountForecast`, `ForecastDate` and `OutlookReason` already live there |
| X16 | A reality check that is reopened while its run is still going asks again only when the filter choice or the unit is another one, and the older answer is then dropped. With the same question it keeps waiting for the run that is going | P5 and E7 together. The old page showed the answer for the old filter choice under the new one. The review of S2 found it |

A half typed backtest date is not described anywhere. S2 keeps what happens today.

### S3: what its tests settled (2026-12-29)

| # | Choice | Why |
|---|---|---|
| X17 | For a unit two or more levels above the leaf units the tests hold that a forecast is queued once each time it is asked for, and not that something is forgotten | Only units right above the leaf units remember what a forecast was made from (`ForecastInputFingerprintStore`), so a higher one is always calculated again |

**An idea for the improvement backlog, not part of this Story:** `ForecastingApplicationLayoutArchUnitTest` (Story 6380) names the types of the module by hand.
A rule that reads them from the namespace would need no new entry per class. The review of S2's tests raised it; the maintainer decides.

**Decision of the maintainer (2026-12-29)**

| # | Decision |
|---|---|
| V8 | S2's code starts although the third review of its tests is recorded as rejected. The real gaps are fixed. The rows of the date rules get readable names; the hand list in `ForecastingApplicationLayoutArchUnitTest` stays as it is. S2's tests get no further review of their own; the review of the whole Story covers them |
| V9 | S3 is not pushed on its own. The whole Story is wrapped up first (final review, examination, finalize checklist), and all of it is pushed together, only after the other session has repaired CI on `main` |
| V10 | The reality check is exempt from "the last result stays" (P6). Each run starts afresh and a failed one shows its message, as before this Story. The first examination had rejected it by the letter of P6 |

The reviewer's example for the hand list, a class of `Application` that uses a GraphQL adapter, is already forbidden for the whole module by namespace in
`ForecastingModuleBoundariesArchUnitTest`.

**Afterwards:** the reviewer read that rule, dropped the finding and accepted S2's tests at `d95b2ffb0`, with nothing open.

## Open before the push (2026-12-29)

Nothing of this Story is pushed. The third examination, on `192b22101`, met 16 of 18 expectations and was rejected on two.

| Row | What it found | What it needs |
|---|---|---|
| E8 | A refused forecast says "You are not allowed to read this unit." Before, it said "Request failed with status code 404". V4 covers only the text of an unexpected server error | A decision of the maintainer: accept the new text (recommended), or bring the old one back |
| E10 | A unit without history shows today's date four times without a note. The page is the same as before; the row asks for more than P7 does | Nothing from the maintainer. The row is an `expectation_defect` and leaves the set |

**When the new text is accepted:** record it as V11, narrow P6 in nwdes with that authority, remove row E10, and examine again. Then finish
`evolution-draft.md` and move it to `docs/evolution/story-6964-forecasting-on-graphql/evolution.md`, merge `origin/main` (a trial merge with
`f773f7764` had no conflicts), build both stacks and run the forecasting tests and E2E on the merged commit, and push.

**Done already:** the review of the whole Story is accepted, mutation testing is above 80 % on both stacks for every slice, the full backend run
passed, and E2E passed 8 of 8. In the full frontend run 9 tests ran into time limits under load; their files passed when run alone.
