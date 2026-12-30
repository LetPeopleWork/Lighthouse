# Story 6964: forecasting moves to GraphQL

ADO Story 6964, parent Epic 6959. Three slices, built on 2026-12-29 on the nwdes route. S1 and S2 were pushed that day, S3 on 2026-12-30.

## What was delivered

- **The web app asks for every forecast over GraphQL:** the manual forecast, the new item forecast, the backtest and the reality check (S1, S2).
- **A new forecast is asked for over GraphQL too**, for a unit on any level. A leaf unit asks for the forecast of every unit it works for (S3).
- **The rules left the REST controller.** Both ways ask the same classes of the module, so they give the same result.
- **The REST addresses still answer as before.** All six are marked as replaced, until Story 6969.
- **The frontend of the module lives in `src/modules/forecasting`** (V7).

## What a user can see

These differences are wanted. They are the input for the release notes.

| Where | Before | Now |
|---|---|---|
| Any forecast with a day picked | Around midnight, or west of UTC, it could count to the day beside it | It counts to exactly the day picked |
| Feature dates behind the metrics charts | Could show the day before, west of UTC | Show the right day |
| Forecasts, after the input was cleared, the mode switched or another unit opened | A late answer of the earlier question could still appear | It is dropped |
| New item forecast, after a failed run | The headings named the new input above the old result | They name what the shown result was made from |
| Any forecast the server refuses, for example after access was taken away | "Request failed with status code 404" | "You are not allowed to read this unit." |
| New item forecast, with a day half typed | A technical text of the server | "Failed to run new item forecast. Please try again." |
| Reality check, reopened with another filter choice while a run is going | Could show the answer for the old choice | Asks again and drops the older answer |
| Forecast filter, after changing the unit | A late failed request of the previous unit could switch it off | It stays as it is |

## Numbers

| What | Result |
|---|---|
| Code | 219 files, 16,342 lines added and 3,481 removed, tests included; deleted files are not counted in the lines |
| Full backend run | 20,874 of 20,874 passed, on the commit merged with `main` |
| Full frontend run | 11,543 of 11,543 passed, on the same commit |
| E2E on a throwaway instance | 8 of 8 passed, on the same commit |
| Examination | Accepted in the fourth round: 18 of 18 expectations met, on the same commit |
| Mutation S1 | 87.14 % backend, 87.56 % web |
| Mutation S2 | 95.65 % backend, 81.09 % web |
| Mutation S3 | 97.67 % backend, 100 % web |

## Found on the way

- A test that checks for a text with `getByText` says nothing about its place. Three rows of the backtest result promised an order or a line in the
  chart and could not fail. A second reader of the web tests found them after the slice was accepted.
- A property test repeated the rule of the code word for word and so could not disagree with it.
- The final review left 26 of its 36 questions open in its first round. It had to be sent back to answer them.
- A mutation run in place gives source files a newer time, and the page check then refuses the built pages as old. The run puts the times back now.
- The first examination could not see whether the pages still behave as before, because no command showed the earlier pages. The check runs both
  side by side now, on the same server and data. All 147 forecast answers over REST are the same as before the Story.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D1 to D6, E1 to E10, X1 to X17 and V1 to V11: followed, checked against the code at the end. D5: `forecast-filter/schema` is still read over REST and moves with #6966. V4: only the text of an unexpected server error differs. V9: S3 was pushed only with the whole Story wrapped up and CI on `main` repaired. V11: a refused forecast has a new text. X1 to X17 were taken while the maintainer was away and are open to them. |
| Docs prose | `docs/concepts/api-versioning.md` says that forecasts moved to GraphQL. No other page describes something that changed. |
| Screenshots | N/A, because no page looks different. |
| Demo data | N/A, because no data is new. |
| Website assets | N/A, because no picture changes. |
| Clients (CLI, MCP) | N/A, because every REST address answers as before. |
| Context map, `ARCHITECTURE.md` | Both say that forecasting is asked over GraphQL. No new concept, term, event or edge. |
| Usage-data event | N/A, because users get nothing new to use. The events of the manual forecast and the reality check stay, each held by a test. |
| Expensive tests in the area | Backend: ten classes left the list of tests that start a web host. Their rows run at the service port or as unit tests; `ForecastControllerAuthorizationTests` is covered by the guard rows of S3. `RealityCheckWireContractTest` stays until Story 6969, because its subject is the REST answer. `Slice01OneSentenceAboutYourSamplingWindowTest` went from 51 rows to the 2 that need the whole path; the rest is proven by the service and the verdict policy. Frontend: the six `TeamForecastView.realityCheck` files (124 tests, 31.3 s on CI) are gone. 18 tests for the wiring stay in the page (6.4 s here); wording and grading are 138 tests on functions, in under 0.1 s. |
| Mutation | See above; at least 80 % in every run. |
| Release notes | N/A; written at /release. The table above is the input. |

## Knowingly left open

- A unit without history answers "When will 20 Work Items be done?" with today, four times and without a note. This was so before. The note for too
  little data shows only with a target date. An idea for the maintainer.
- `ForecastingApplicationLayoutArchUnitTest` names the types of the module by hand. A rule that reads them from the namespace would need no entry per
  class. An idea for the improvement backlog.
- A target date may be any distance away. GraphQL ends a request after 30 seconds, REST had no limit (X8).
- Two identical requests for a new forecast at the same moment: the second one can be marked as skipped in the refresh history, although the stored
  forecast is newer than both. REST does the same.
- The refusals (not allowed, no such unit, too much asked at once) do not say what to do about them.
- The last examination did not see these on the running server. Tests hold them: a leaf unit that works for no unit, wrong backtest dates on an upper
  unit, and no log line for a refused reality check. Not checked on the page: a failure right after changing the target date, and the summary of
  excluded items, which tests follow only as far as the answer the page gets.
- The REST addresses go with Story 6969.
