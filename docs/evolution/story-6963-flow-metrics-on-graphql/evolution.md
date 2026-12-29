# Story 6963: flow metrics move to GraphQL

ADO Story 6963, parent Epic 6959. Part A (four slices) shipped with v26.12.28.6. Part B (four slices) followed on 2026-12-29. Both ran on the nwdes route.

## What was delivered

- **The web app reads every flow metric over GraphQL.** It sends no metrics request to the REST API any more, and a test keeps it that way.
- **One answer for every level.** An item has one row type, whichever unit it comes from, and says whether it is a Feature.
- **Each chart stands alone.** It gets a unit and a range and does the rest itself, so a report can place it (Epic 6299).
- **The REST addresses of the metrics still answer as before.** They are marked as replaced, for the clients, until Story 6969.
- **The old way is gone from the web app:** the two metrics services and the hook that loaded the whole tab.

## What a user can see

These differences are wanted. They are the input for the release notes.

| Where | Before | Now |
|---|---|---|
| Any chart, after choosing another range | A number of the earlier range could stand beside a current one | It stays hidden until the current one is there |
| View Data of the Feature size process behaviour chart | Listed more Features than the chart draws | Lists the Features the chart draws |
| Cumulative time per state, with items picked and a named Cycle Time | Ignored the picked items | Combines both |
| The list behind Features being worked on | Showed one of several items Lighthouse does not track | Shows all of them |

The aging chart and the WIP tile stay dimmed until the SLE risk is there, as before. The design had planned to show them at once.

## Numbers

| What | Result |
|---|---|
| Code of part B | 306 files, 14,589 lines added and 14,672 removed, tests included |
| Full backend run | 20,705 tests: 20,703 passed in the full run, two licence tests lacked a file git ignores and passed once it was there |
| Full frontend run | 11,108 of 11,108, no test over its time budget |
| E2E on a throwaway instance | 33 of 33: every spec of the flow and metrics folders, the forecast filter, the unit page, the forecast over several teams and the Delivery metrics |
| Examination of part B | accepted after three rounds, 16 of 17 met; all 366 REST answers and 147 forecast answers are the same as before. A browser that opens every tab on three levels sends no REST metrics request |
| Mutation | Per slice, in the `mutation/results.md` of both feature folders. B3: 80.66 % backend, 88.02 % web. B4: 91.30 % web; no backend run, because its one changed line was broken by hand instead and a test failed. |

## Found on the way

- The list of blocked items of a higher level would have lost its column Blocked since. Neither the oracle, the review nor the mutation run saw it;
  the next slice did.
- Two tests that check the whole source tree failed only after the slice was closed. They belong into the focused run of every frontend slice.
- Four tests counted answers that are kept, but an answer nobody shows is dropped at once. On a busy machine they failed. They count arrivals now.
- The shared local plugin for Sonar rule S7780 did not look at templates or test helpers. It does now.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D1 to D11, X1 to X26 and V1 to V10: followed. The reviews of the slices and of both parts checked the work against them; X21 to X24 and X26 were checked once more in the code at the end. X26 was taken while the maintainer was away and is open to them. |
| Docs prose | `docs/concepts/api-versioning.md` says that the web app reads the flow metrics over GraphQL and that the REST addresses are replaced. No other page describes something that changed. |
| Screenshots | N/A, because no chart looks different. |
| Demo data | N/A, because no data is new. |
| Website assets | N/A, because no picture changes. |
| Clients (CLI, MCP) | N/A, because every REST address answers as before. |
| Context map, `ARCHITECTURE.md` | ADR-270 has the edges Forecasting to Access and Flow metrics to Access; `ARCHITECTURE.md` has the GraphQL band. |
| Usage-data event | N/A, because users get no new feature; the existing events of the Metrics tab stay. |
| Expensive tests in the area | `BaseMetricsView.loading` went from 82 tests to 41, `BaseMetricsView` from 143 to 49, `TeamMetricsView.hiddenFeatures` from 12 to 3 (counted as `it` blocks; the three files now take 4.9 s, 2.4 s and 2.0 s). `useMetricsData` and `BaseMetricsView.cumulativeStateTimeDialog` are gone. On the backend `WorkItemEstimateApiIntegrationTest` and the classes on blocked items are gone, except `Slice02FeatureBlockedCaptureTest`, whose subject is the recording, and `Slice05PredefinedFieldTest`, whose subject is the settings. `MetricsEndpointIntegrationTest` stays because it checks the operations endpoint, `Slice01StaleSignalTest` because it checks the refresh signal. |
| Mutation | See above; at least 80 % in every run. |
| Release notes | N/A; written at /release. The table above is the input. |

## Knowingly left open

- Whether each chart looks the same as before was not observed: no command compares the look of two versions. The words and the
  states of the charts are held by the page tests, and all E2E specs of the charts pass. An advisory row of the examination.
- The aging chart and the WIP tile wait for the SLE risk (X26). Open to the maintainer.
- A closed Work Item names the reference of its parent, also when the reader may not open that parent. REST and GraphQL do the same, as before
  this Story. A question for the maintainer.
- The REST addresses of the metrics go with Story 6969.
