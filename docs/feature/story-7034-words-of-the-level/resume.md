# Resume notes: Story 7034

Written on 2026-12-31, updated on 2027-01-01.

## Where it stands

- All five slices are built, reviewed and mutation tested. The whole-candidate review accepted the candidate, and the EXAMINE ended with one waived
  observation gap (E6).
- S1 to S4 were pushed one by one. S5 and the later corrections go out in one last push.
- Open after that push: the finalize checklist, on the maintainer's word.

## Answers the maintainer gave for this run

| Question | Answer |
|---|---|
| Each slice ends with | refactor, review, mutation testing |
| Push | each slice, once its gates are green; CI is watched beside the next slice |
| 5-minute review window | skipped for the whole Story; a short summary per slice, "hold" pauses |
| Priority of other sessions | none, first come |
| Rigor | `standard`: Sonnet designs and builds, Haiku reviews and examines |
| Story in ADO | 7034 stays Active until the last slice is pushed, then Resolved; Closed on green CI |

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
- Review evidence counts only when it names its commit: run every check on a clean tree and print the commit into the log. Commit a failing test on
  its own before the fix, so that its red run has a commit too.
- A test file added after the oracle's approval is named as an extend target of the slice, never as a new support: that changes the approval.
- The examine command prints which tab of a page is open. Without it the examiner took a Team's list of Features for a wrong word.
- Let the examine command show as many refusals as it can. Doing so found three wrong texts that no search of the code had found.
