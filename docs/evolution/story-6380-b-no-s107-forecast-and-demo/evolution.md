# Story 6380 (S07d), part B: the write-back, forecast, demo and refinement services no longer silence the rule on constructor parameters

Delivered on 2026-12-28 in one nwdes feature with five slices, pushed once. Decisions and splits:
`docs/feature/story-6380-s07d-no-s107-on-services/feature-delta.md`. Part A: `docs/evolution/story-6380-a-no-s107-access-and-connections/evolution.md`.
With this part the Story is finished: no service silences S107 any more.

## What changed

Behaviour-free: no route, answer, stored row or log text changed. Log sources follow the new class names.

| Slice | Before | Now |
|---|---|---|
| B1 | `WriteBackTriggerService` | Keeps the triggers; `WriteBackValueCalculator` works out the value of a field |
| B2 | `ForecastService` | Keeps the forecast of a round; `ForecastInputGatherer`, `SimulationRuns`, and `HowManySimulation` behind `IHowManySimulation` |
| B3 | `DemoBlockedHistoryBackfillHandler` | Keeps the reaction; `DemoBlockedHistory` writes the history |
| B4 | `DemoDataService` | Keeps the order of loading; `DemoScenarios`, `DemoDataClearance`, `DemoUnits`, `DemoDeliveries`, `DemoVotes`, wired by `AddDemoData()` |
| B5 | `RefinementViewQuery` | Keeps the view; `SizingLogQuery` behind `ISizingLogQuery` reads the log of an item |

The list of files that silence the rule went from 13 to 8 with this part, and to 7 with Story 6963, which took `WorkItemDto` off. All seven are API files (a DTO, two endpoint files,
four controllers), which are not part of this Story.

## What the tests now prove that they did not before

- A broken write-back mapping between two good ones costs only itself, and it is logged.
- A round started on the forecast threads draws every run on them.
- Demo data is cleared before anything is added, and is added in one fixed order.
- The made-up history of the demo delivery, which units each demo scenario brings, and what is staged for a new demo unit.
- Every percentile a write-back can name writes the day of that percentile.
- Three forecast tests on a fixed dataset draw from a fixed start. One of them failed by chance in about one run of 400.

## Evidence

- Full gates on `93015fcb3`: both builds without a warning, `dotnet test` 20644 of 20644, `pnpm test` 11322 of 11327. The five failures and
  53 slow tests were load: their 26 files ran again alone on the merge, 525 of 525, none over its time limit (D8). After that came only
  documents and the merge of `16b70d302`, one frontend test helper, which the `pnpm test` run already used; both builds ran again on the merge.
- Mutation per slice: 98.4, 95.7, 93.3, 97.8 and 100 %. `docs/feature/story-6380-b-no-s107-forecast-and-demo/mutation/results.md` lists what was
  not caught, with the reason.
- The whole-candidate review is accepted without a finding. The source-blind examination is accepted: six expectations met; E1, E6 and E9
  waived by the maintainer, because no public command shows them; E10 is advisory and was judged by the review.
- Answers before and after are identical: 147 forecast, 327 refinement, 403 refresh and 48 Delivery answers. `refinement-answers-compare` is new.
- Slice B3 was merged on a waiver of the maintainer (D9): its record says rejected, for the form of its evidence. The whole-candidate review looked at it
  again in full and found it behaviour-free.
- The oracle approvals were renewed after the merge of main. The one of B2 stays rejected and is waived (D13): no test checks that the forecast
  code is split by job. The whole-candidate review judged that, class by class, and confirmed it.
- The fast tests ran once per slice. For B4 they ended with one failure by chance and were not repeated (D11); the run of B5 covered B4. For B5 they ended with one real finding in a test's
  set-up, fixed and not repeated (D12); the full `dotnet test` covers both.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M3, M4 followed. M5: "no suppression" is about S107; `RefinementController` got a narrow suppression of S6960 (D10). D6 and D8 to D13 followed. D7 with one difference: main was merged twice, the second time for the fix of its own CI run. |
| Docs prose | N/A, because nothing a user reads or does changed. |
| Screenshots | N/A, because no page changed. |
| Demo data | The same scenarios, units, deliveries, votes and history as before; compared by the examination. |
| Website assets | N/A, because no asset changed. |
| Clients (CLI, MCP) | N/A, because no route and no answer changed. |
| Context map, `ARCHITECTURE.md` | ADR-270, `brief.md` and `c4-diagrams.md` name the new classes. No context, term, event or edge between contexts is new. |
| Usage-data event | N/A, decided at DEVOPS: nothing a user can do changes. |
| Expensive tests in the area | See the table below. |
| Mutation | Per slice, at least 93 %. |
| Release notes | N/A; written at /release. |

**Slow tests of part B** (13 classes that started a web host, about 209 s in CI run 51981531690)

| Class | Outcome |
|---|---|
| `Slice01WriteBackCollectionTest`, `Slice04QuietWriteBackTest` | Gone: at the port in `OneRefreshWritesBackOnceTest` and `QuietWriteBackAtThePortTest` |
| `SkipUnchangedForecasts`, six classes | Gone: at the port in `UnchangedRoundsSkipAtThePortTest`. One host test stays as the skeleton (M4): `Slice01QuietRoundsSkipScenarios`, one row |
| `Slice00OneForecastPerBatchScenarios` | Gone: at the port in `OneForecastPerRoundTest` |
| `Slice05DemoPortfolioBlockedHistoryTest`, `Slice01DemoBackfillTeamHistoryTest` | Gone: at the port in `DemoBlockedHistoryAtThePortTest` |
| `DemoDataStateEnteredSeamIntegrationTest` | Same file, no web host any more |
| `Slice02RefinementListTest` | Gone: 10 rows at the port, 2 on the controller, 3 proven elsewhere |

## Knowingly left open

- Nothing tests that the update queue keeps the newest follow-up. A unit one level up may be forecast twice when its first leaf unit finishes
  before the round is fully queued; not proven, and the same before this Story.
- The logs name the new classes as their source. A log filter somebody set on an old class name no longer matches.
- The first demo scenario says "with a a set of Epics". Users read it, so this Story leaves it.
- `ForecastController` has 10 constructor parameters without a finding.
- ADR-120 names `DemoDataService.BuildFeatureBreakdownJson`, which is in `DemoDeliveries` now; ADR-201 describes the write-back at its time.
- No test refuses a forecast class that bundles its parameters into one object (D13); only a reviewer would notice it.
- No command compares the values written back to a tracker, or what a demo load removes, between two revisions (E1, E6).
- The examine command `backend-tests` ends with exit code 0 even when tests fail (`|| true` behind its filter), so only its printed lines tell the
  result. Older than this Story; the full `dotnet test` of this part did not use it.
