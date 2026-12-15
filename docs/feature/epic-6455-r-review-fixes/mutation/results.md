# Mutation testing: Epic 6455 review fixes, slice S1 (unit forms read the unit's own level)

Run 2026-12-15 against `epic-6455-r-review-fixes` @ `094dc91fd` plus the tests added by this pass. Gate is 80 % kill rate on each stack touched.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend | N/A, no backend file changed since the S1 oracle commit | - | - | - | - | - |
| Frontend (StrykerJS) | **87.18 %** | 39 | 34 | 5 | 0 | 2 m 33 s |

Configs: `stryker.6455r.frontend.json`, `vitest.stryker.mutation.ts` (copied to `Lighthouse.Frontend/` for the run, because the config names it relative to the run directory).

A first run with wider line ranges scored 64.29 % (56 mutants, 36 killed, 18 survived, 2 without coverage). Most of its survivors sat in lines the slice did not change (the loading flags and `catch` of `StatesList`, the `> 0` guard of `ModifyUpperUnitSettings`), so the ranges were narrowed to the changed lines. The real gaps it showed were closed (below); the figure above is the second, plain (non-incremental) run.

## Frontend

Mutated lines: the level-dependent lines of `WorkItemTypesComponent.tsx` (no mutants: calls only), `StatesList.tsx` 103-109 and 121, `GeneralSettingsComponent.tsx` 60-66, `ModifyUpperUnitSettings.tsx` 103-107, `reportPrintRoutes.tsx` 103-116, `RefreshSettingUpdater.tsx` 50-53, `UpgradeNotesBox.tsx` 33-36, `useLevelWords.ts` (whole file), `PortfolioMetricsView.tsx` 20-25.

| file | killed | survived |
| --- | --- | --- |
| StatesList.tsx | 4 | 0 |
| useLevelWords.ts | 15 | 0 |
| UpgradeNotesBox.tsx | 2 | 0 |
| RefreshSettingUpdater.tsx | 1 | 0 |
| GeneralSettingsComponent.tsx | 2 | 1 |
| reportPrintRoutes.tsx | 9 | 2 |
| PortfolioMetricsView.tsx | 1 | 1 |
| ModifyUpperUnitSettings.tsx | 0 | 1 |

### Closed by this pass

- `useLevelWords.test.tsx` (new): the words of a level are the organisation's; the Team terms stand in for the level of the Teams and the Portfolio terms for any other level while the levels cannot be read. Killed all six survivors of `useLevelWords.ts`.
- `StatesList.test.tsx`: a change of level fetches the other kind of states (kills the dropped `level` dependency).
- `GeneralSettingsComponent.test.tsx`: the Linear team picker is offered on the level of the Teams and not on an upper level (kills the `"portfolio"` literal).
- `reportPrintRoutes.test.tsx`: a level 3 row beside levels 1 and 2, and the "no print page" test now waits for the redirect to the overview. Before, it asked synchronously for a lazily loaded page and could not fail; with the whole condition replaced by `true`, it now fails (checked by hand).

### Accepted survivors

- `GeneralSettingsComponent.tsx:64` `"team"` replaced by `""`: equivalent. An empty context lists every wizard, and no wizard is limited to upper levels, so the Team level shows the same pickers.
- `reportPrintRoutes.tsx:111` `||` for `&&` and `true` for the condition: the `||` mutant is equivalent (an undefined level is not above the Teams). The `true` mutant fails the redirect test when applied by hand (see above); Stryker still reports it as surviving, so it is listed rather than claimed killed.
- `PortfolioMetricsView.tsx:24` and `ModifyUpperUnitSettings.tsx:105` dependency lists emptied: the level of a page comes from its address, and a different level mounts a new page, so no test can change the level of a mounted component. The dependency is correct by the hook rules and enforced by the lint rule.

### Not mutated

`CreateWizardShell.tsx`, `CreateTeamWizard.tsx`, `CreateUpperUnitWizard.tsx`, `ModifyTeamSettings.tsx`, `EditUpperUnit.tsx`, `UpperUnitDetail.tsx` and `UnitCreate.tsx`: the slice only passes the level on as a prop, with no operator, literal or branch to mutate; the oracle observes the result end to end.

# Mutation testing: Epic 6455 review fixes, slice S2 (upgrade keeps portfolio types; box renamed)

Run 2026-12-15 against `epic-6455-r-review-fixes` @ `006cd89e7`. Gate is 80 % kill rate on each stack touched.

| stack | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **98.53 %** | 68 | 67 | 0 | 1 | 3 m 28 s |
| Frontend (StrykerJS) | **100 %** | 2 | 2 | 0 | 0 | 7 s |

Configs: `stryker.6455r-s2.backend.json` (the whole of `ConnectionMappingAdministrationService.cs`, because Stryker.NET ignores line ranges; filter: `ConnectionMappingAdministrationServiceTest`, `ConnectionMappingEditTest`, `CopyMappingTest`, `UpgradeKeepsPortfolioTypesTest`, all in-process), `stryker.6455r-s2.frontend.json` (lines 29 and 40 of `UpgradeNotesBox.tsx`, the heading constant and its use; `vitest.stryker.mutation.ts` copied to `Lighthouse.Frontend/` for the run).

## Accepted survivors

- `ConnectionMappingAdministrationService.cs:84` string of the exception message for an outcome an add never answers: no test reaches it, and it is a diagnostic for a programming error. The changed line (the level filter in `NarrowingsOn`) has no surviving mutant.
