# Resume notes: Story 7034

Written on 2026-12-31. The worktree of that day is gone; everything needed is in this folder and on `main`.

## Where it stands

- S1 and S2 are on `main`. S3, S4 and S5 are open.
- Start again with `/afk story-7034-words-of-the-level`, at "DELIVER S3".
- `nwdes` runs from the top of the checkout, without a lane. S3 to S5 have no oracle yet.

## Answers the maintainer gave for this run

| Question | Answer |
|---|---|
| Each slice ends with | refactor, review, mutation testing |
| Push | each slice, once its gates are green; CI is watched beside the next slice |
| 5-minute review window | skipped for the whole Story; a short summary per slice, "hold" pauses |
| Priority of other sessions | none, first come |
| Rigor | `standard`: Sonnet designs and builds, Haiku reviews and examines |
| Story in ADO | 7034 stays Active until the last slice is pushed, then Resolved; Closed on green CI |

## Open slices

| Slice | Oracle to write | Files |
|---|---|---|
| S3 | `src/pages/Overview/TextsAboutEveryLevel.test.tsx` | "7. Slices" in `feature-delta.md`; also `OverviewDashboard.tsx`, which waits for the levels against D8 |
| S4 | `Lighthouse.Backend.Tests/Acceptance/WordsOfTheLevel/RefusalsNameNoUnitTest.cs` | "7. Slices"; search the connectors and `API` for backend texts again first |
| S5 | `src/components/Common/Connection/UpdateQuestionPerLevel.test.tsx`, support `Acceptance/ConnectionsOverGraphQl/ConnectionUsagePerLevelOverGraphQlTest.cs` | "7. Slices"; GraphQL `ConnectionUsage.levels { level unitCount }`, `schema.graphql` written again |

After S5: refactor pass, whole-candidate review, an examine command declared in `.nwave/examine.json` (built beside the last slice, on the E2E page
objects), EXAMINE, mutation testing on files changed since their slice's run, then hold with the list under "For the hold" and "Host decisions while
building". Update `docs/product/architecture/brief.md` ("Frontend word rule", still marked as designed only) and `ARCHITECTURE.md` section 12.

## Approved oracle files

They stay byte for byte as approved until the whole-candidate review has closed: `DeliveryWordsOfTheLevel.test.tsx`, `unitWordsRule.test.ts`,
`UpperUnitWordsOfTheLevel.test.tsx`, `UpdateTaskLevelTest.cs`, `UpdateControllerTest.cs`.

## Found on the way, not fixed

- `reportRefusalCopy.ts` takes `workItemsTerm`, but no sentence uses it.
- `CreateUpperUnitWizard.tsx`: "Free users cannot create at this level" looks unreachable, because no connection is listed without the level's words.
- `UpdateController`: the older rules about waiting and cancelling have no fast test; the task manager scenarios that start a host carry them
  (`API/Integration/TaskManager`). They are on the feature's list of slow tests.

## The entry point after S2

`useWords()` answers `unit(level)` and `item(level)`, which are empty for a higher level that is not read, so the text leaves the word out.
`unitNoun(level)` and `itemNoun(level)` always answer, with "Unit" and "item" as the neutral words, for a text that needs a noun.

## What helped

- `root-context-deliver.txt` in this folder is the shared root context of every DELIVER prompt. Replace `<CHECKOUT>` and `<SCRATCHPAD>` and add a
  part for the slice.
- An agent stops after 40 turns without a report. Give a budget in the prompt and continue it with a list of what is left.
- After a backend DTO change, write `openapi/v1.json` again: `LIGHTHOUSE_WRITE_OPENAPI=1 dotnet test` on the `API.Swagger` tests. The S2 builder
  missed it, although every test it ran was green.
- SonarCloud refuses complex regular expressions and an ungrouped `^`, which no local check sees.
- Mutation testing: `mutation/results.md` names the configs. The Vitest copies go into `Lighthouse.Frontend/` before a run.
- `src/levelNumberPlaces.enforcement.test.ts` lists every file that may name the level right above the leaf units. A changed-files run does not pick
  it up, so run it whenever a slice uses `LEVEL_ABOVE_THE_LEAF_UNITS`.
