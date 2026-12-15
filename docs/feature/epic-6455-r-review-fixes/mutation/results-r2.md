# Mutation testing: R2 (Levels table adds only on top)

Run 2026-12-15 against the lane at `b320c6735`. Gate is 80 % on each stack touched.

| stack | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **98.03 %** | 151 | 149 | 2 | 0 | 2 m 13 s |
| Frontend (StrykerJS) | **89.66 %** | 174 | 156 | 17 | 1 | 3 m 44 s |

Configs: `stryker.r2.backend.json`, `stryker.r2.frontend.json`, `vitest.stryker.r2.ts` (copied to `Lighthouse.Frontend/` for the run, removed afterwards).

## Backend
Files mutated whole: OrganisationStructure.cs, LevelAdministrationService.cs, LevelAddRequest.cs, LevelsController.cs.
Survivors, accepted: `levels.Single()` to `SingleOrDefault()` at two lines of LevelsController.cs (the leaf level always exists once the levels are read, so the result is the same); one exception-message string in LevelAdministrationService.cs that no request can reach.

## Frontend
Per file: AddLevelAboveButton.tsx 70 %, LevelsBox.tsx 88.43 %, useLevelAboveChanges.ts 97.5 %, LevelService.ts (addLevelOnTop lines) 100 %.
Survivors, accepted: layout literals of the button row (`justifyContent`, `display`), the New level dialog title text, and the Levels box literals that were there before this change (loading and could-not-load wording, the count sentence); `levels.answer?.length` where the top level already proves the answer is read (equivalent). The oracle is not edited here, so the dialog title stays unpinned.
