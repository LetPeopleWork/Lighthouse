# Mutation testing, feature P (Epic 6455)

Gate: 80 % kill rate on each stack a slice touches. One run per slice, on its frozen code.

## S1, level numbers (#6846)

Run 2026-12-11 on `52ef155c3`.

| Stack | Score | Config |
|---|---|---|
| Backend (Stryker.NET) | **90.38 %** | `stryker.6846.backend.json` |
| Frontend (StrykerJS) | **98.72 %** (93.59 % before the two tests below) | `stryker.6846.frontend.json` |

The backend filter takes in five wire contract tests: the level addresses and answers are proven only there.

**Closed by this pass**

- The word of the level above while the levels load: `ConnectionMappingTab.states.test.tsx`.
- A Portfolio's settings read the types of level 2: `WorkItemTypesComponent.mapping.test.tsx`, now for a Team and a Portfolio.

**Accepted survivors**

- Seven message texts in the two controllers: no test pins the wording.
- `LevelsController.TheAddedLevel`, `FirstOrDefault` to `First`: both throw when no level was added.
- `LevelId.Of`, always Team: not changed by this slice, and covered by tests outside the filter.
- `UpgradeNotesBox`, the React key of a line.

