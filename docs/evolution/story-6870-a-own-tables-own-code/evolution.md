# Story 6870 A — Own tables, own code

Feature A of three for ADO #6870 (A, B, C). Workspace: `docs/feature/story-6870-a-own-tables-own-code/`; decisions and design:
`docs/feature/story-6870-owner-writes-outside-modules/feature-delta.md`.

## What was delivered

Backend only, behaviour-free, with no migration. The list of writers that sit in no module went from 30 lines to 10: 19 went with
this feature, one with the API key seeder that Story #6757 moved on `main`.

- **A1.** The report, sizing log and usage data consent repositories and the clean-up of orphaned Features moved into the
  module or platform folder that owns their tables.
- **A2.** Organisation set-up fills its own tables at the start: four seeders moved, in the same start-up order.
- **A3.** A unit's blocked rule is written once on save, a write-back mapping and the not-tracked Feature are built whole, and
  Promises fills the closure record of a Delivery.
- **A4.** The write rule counts an aggregate that still sits in `Models`, and a nested type, as part of the context that owns it.

## What was learnt

- The write rule could not tell which module a nested type is in. The A2 craft had bent a seeder to get around that; A4 fixed the
  rule and put the seeder back as it was.
- nwave-ai 4.12.0 needs `examine.public` in `.nwave/config.json`, and ends an examiner's probe after 60 seconds unless
  `.nwave/examine.json` sets a longer `timeout`. Both are set now.
- `backend-tests Report` selects the whole suite, not the Reports tests.
- The examiner's `architecture-rules` takes about 10 minutes, a direct run of the same rules 80 seconds. The tests themselves are
  equally fast; the cause is not known yet.
- Expectations on how code is built (E1, E5, E6) cannot be seen by an examiner. Word them as something a public command prints.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1, M4 followed. M2 and M3: the API key seeder came with #6757. M5: done in A4. M6: feature B. M7: the four lines stay, each with a comment. M8: this push. |
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | N/A, because no stored shape changed. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | Done with the slices. No context or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Expensive tests in the area | Moved down: the tests of the sizing log and usage data consent repositories and of the optional feature and terminology seeders. `WriteBackMappingForNewAdditionalFieldIntegrationTest` was not moved: feature B changes the same save of a connection, and its move is decided there. The others stay for the reasons in the feature delta. |
| Mutation | Done: 80.21 %, and 17 of 17 on the changed lines (`mutation/results.md`). Frontend N/A, because no frontend file changed. |
| Final review | Accepted, no findings. |
| EXAMINE | E2, E3, E4 and E7 met. E1, E5 and E6 are observation gaps, waived by the maintainer (2026-12-24). Accepted in the second round, on the rebased candidate. |
| Full backend tests | 19,903 passed, 2 skipped, none failed, before the last rebases. After them: a clean build and the architecture rules. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- Six of the 10 lines go with features B and C. Four stay on purpose.
- `KernelCatalogue` names Forecasting as the owner of `WriteBackMappingDefinition`, `TableOwnership` names Tracker integration. The
  maintainer decides; the recommendation is Tracker integration.
- Two notes of the final review: `StoredRecordsPattern` does not cover the consent repository in the platform lane, as its
  comment says; and a test on the length of a fixed list cannot fail, which belongs to Story #6977.
