# Mutation testing: Story 6967, slice S2

Run 2026-12-30 on the slice's reviewed code (`525403d89` before the rebase). The gate is 80 % per changed module. One run
per module, as `/mutation-testing` says.

| module | score | killed / counted | wall clock |
| --- | --- | --- | --- |
| Tracker integration | **100 %** | 16 / 16 | 3 to 4 minutes |
| Organisation set-up (with the two connection controllers, their DTO and helpers) | **89.77 %** | 158 / 176 | 3 to 4 minutes |
| Platform host (the time limit) | **83.3 %** (59.52 %, then 78.57 % in the runs) | 35 / 42 | 6 m 8 s for the second run |
| Frontend | **83.62 %** (79.04 % before the kill round) | 383 / 458 | 13 m 18 s, then 5 m 3 s |

Configs: `stryker.6967-S2-*.backend.json`, `stryker.6967-S2.frontend.json` with `vitest.stryker.6967-S2.mutation.ts`.

The platform host's last step from 33 to 35 killed mutants was not run again: `GraphQlApiTest` was proven by the same two
breaks by hand. Each test failed with its line changed, and passed again once the code was restored.

The frontend config leaves out the specs whose only change was to drop a mock of a removed REST function: they do not
reach the changed code.

## Closed in the kill round

| test | what it kills |
| --- | --- |
| `TrackerQuestionsTest` | which requests count as asking a tracker, also those the library will refuse: fragments, operation names, unreadable text |
| `GraphQlApiTest` | the clock that is set up when nobody brought one, and the limit on what a request may cost |
| `connectionInItsForm.test.ts`: what is sent for a create, an edit and a check | the mapping from the form to the request, for all five trackers |
| `CreateConnectionWizard.saveOnItsWay.test.tsx`: answers that arrive after going back | answers that no longer belong to what is on screen |

## Survivors left, with the reason

**Organisation set-up**

- `WorkTrackingSystemConnectionController.cs:62`, `:75`, `:88`, `WorkTrackingSystemConnectionsController.cs:101` and
  `ConnectionChangeFields.cs:47`: the texts of exceptions for an outcome that does not exist.
- `ConnectionRefusal.cs:7` and `:11`: the texts of two refusals. The tests pin the reason, which the screen acts on.
- `ConnectionChanges.cs:51`: whether mappings were sent, turned round, for a refusal that names either list.
- `ConnectionEdit.cs:20`: a start value that both callers set. `DefaultsInASave.cs:15`: plus against minus, where a
  request never has both kinds. `:21`: which of two refusals comes first. `:48`: a default that is cleared twice.
- All others are on lines this slice did not write.

**Platform host**

- `GraphQlApi.cs:20` (not written in this slice): that exception details stay hidden. The result object does not show the
  difference, only the text sent to a caller does.
- `RequestTimeLimit.cs:41`: clearing the result of a request that was cancelled. In the tests there is none yet.
- `RequestTimeLimit.cs:46`: giving the caller's own token back. No test has a later step that reads it.
- `RequestTimeLimit.cs:62`: disposing a result that was cut off. Nothing shows it from outside.
- `TrackerQuestions.cs:25`: the answer to a request that cannot be read, reached a second way.
- `TrackerQuestions.cs:43` and `:50`: the order in which fields are looked at, and inheritance of a mark on a method.

**Frontend**

- `useAnswersInTime.ts`, `ModifyConnectionSettings.tsx:103` to `:186`, `EditConnection.tsx:65` and `:77`,
  `useTrackersFillingEveryLevel.ts:36`: dependency arrays, and clean-up of a form that is no longer on screen.
- `CreateConnectionWizard.tsx:160`, `:185`, `:201`, `:407`: one of two places that both disregard an earlier answer, so each
  hides the mutant of the other. `:340` and `:390`: a check for a late answer that a second check repeats.
- `CreateConnectionWizard.tsx:244`, `:287`, `:298`, `:372`: guards against a state the buttons do not allow.
- `useTrackers.ts:9`, `:11` and `EditConnection.tsx:56`: the keys of the query cache, and reading again on focus.
- `saveConnection.ts:62` to `:66`, `ModifyConnectionSettings.tsx:117`: a missing value that the schema does not send.
- The rest are layout values, start values that are overwritten, and lines this slice did not write.
