# Mutation testing — Epic 6474 feature D, slice S3 (a unit picks its item types from its connection's mapping)

Run 2026-12-02 against `main` @ `452dad2ca`. Gate is 80 %. Frontend only: S3 changed no backend file, so the backend needs no run. One kill
round, tests only, no production edit; the approved oracle files (`WorkItemTypesComponent.mapping.test.tsx`, `mappedTypes.test.ts`) are unchanged.

| stack | run | scope | score | killed | survived | no coverage | timeout |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS) | first run | S3's changed lines (293 mutants) | 70.99 % | 207 | 75 | 10 | 1 |
| Frontend (StrykerJS) | **kill round** | S3's changed lines (293 mutants) | **81.91 %** | 239 | 45 | 8 | 1 |

The first run used wider line ranges in `useCreateWizard.ts` (102-123, 166-197) and `GeneralSettingsComponent.tsx` (75-110), which took in 23
mutants of lines S3 did not change. The config now holds the exact `git diff -U0` hunks, and both rows above count only mutants on those
lines. Stryker's own table, which still carries the 23 from the incremental file, reads 70.57 % (222 / 83 / 10 / 1 of 316) before and 80.70 %
(254 / 53 / 8 / 1) after. Wall clock: 18 min 46 s (first run, perTest coverage), 5 min 41 s (incremental: 249 of 293 results reused).

Config `stryker.6474d.S3.frontend.json` with `vitest.stryker.mutation.S3.ts`, run from `Lighthouse.Frontend/` as
`pnpm exec stryker run ../docs/feature/epic-6474-d-connection-mapping/mutation/stryker.6474d.S3.frontend.json --incremental`.
Mutated whole: `mappedTypes.ts`, `WorkItemTypesComponent.tsx`, `useMappedTypesOnConnectionChange.ts`, `useConnectionMapping.ts`. Mutated by
S3's line ranges: `useCreateWizard.ts`, `useModifySettings.ts`, `usePageFreshQuery.ts`, `GeneralSettingsComponent.tsx`, `CreateWizardShell.tsx`,
`ModifyTeamSettings.tsx`, `ModifyProjectSettings.tsx`. Not mutated: `UnitLevel.ts`, `WizardDtoBase.ts`, `WizardEntityType.ts` (types only), and the
one-line prop pass-throughs in `CreateTeamWizard.tsx` / `CreatePortfolioWizard.tsx` (the wizard tests in the include list render them).

Per file after the kill round (killed / survived / no coverage, S3 lines): `useMappedTypesOnConnectionChange.ts` 36 / 2 / 0,
`useCreateWizard.ts` 53 / 2 / 0 (+1 timeout), `useModifySettings.ts` 32 / 3 / 1, `useConnectionMapping.ts` 14 / 2 / 0, `mappedTypes.ts` 28 / 1 / 1,
`WorkItemTypesComponent.tsx` 41 / 17 / 2, `GeneralSettingsComponent.tsx` 20 / 10 / 2, `usePageFreshQuery.ts` 7 / 3 / 0,
`ModifyTeamSettings.tsx` 11 / 2 / 1, `ModifyProjectSettings.tsx` 10 / 3 / 1, `CreateWizardShell.tsx` 1 / 0 / 0.

## Closed

| mutants | killed by |
| --- | --- |
| `useMappedTypesOnConnectionChange.ts` 11 (the no-ask guard `:62-63`, its `\|\|` chain, the dropped reset `:60`, `followConnection` body `:48`, the late-failure guard `:40`, the log message `:39`) | new `useMappedTypesOnConnectionChange.test.ts` (renderHook): mapped/dropped split, no ask without loader, connection or item types, a late answer and a late failure for an earlier connection, a followed connection, a failed read |
| `useCreateWizard.ts:81` mapped-null guard, `:116` and `:166` not-mapped resets, `:169` schema reads no types, `:171-172` clear ticks when no mapping is asked, `:259` four guard mutants, `:267-268` (no coverage) failed read | six tests in `useCreateWizard.test.ts`, "the types a connection maps" |
| `useModifySettings.ts:556` (two), `:508` `system?.id` | three tests in `useModifySettings.test.ts`, "the types a new connection maps": no ask for a schema without item types, an ask for a connection without schema, dependent data still loads when the saved connection is gone |
| `useConnectionMapping.ts:28` `enabled` (two), `:48` loader deps | new `useConnectionMapping.test.tsx` |
| `GeneralSettingsComponent.tsx:62` not-mapped initial state | assertion added to "renders correctly with provided settings" |

## Not killed (stopped at the gate, per the one-round instruction)

| location | mutants | note |
| --- | --- | --- |
| `GeneralSettingsComponent.tsx:60` level `Portfolio`/`Team`, `:88-89` (no coverage) failed read, `:103-104` board-types and connection guards | 9 | real gap: only the oracle drives Load from board through this component, and only for a Squad with a good mapping. Follow-up: board-load tests in `GeneralSettingsComponent.test.tsx` for a portfolio, a failed mapping read, a board with no types and no selected connection |
| `WorkItemTypesComponent.tsx` `sx` objects and strings (`:65, 76, 94, 132, 185`), React `key` templates (`:50, 55`); `GeneralSettingsComponent.tsx:249` `sx` | 13 | equivalent: layout and React keys only |
| `WorkItemTypesComponent.tsx:110` `titleAccess`, `:160-161` default `[]` props, `:156` `isForTeam` default, `:177` fallback tracker text (no coverage) | 5 | real but small gaps: every caller passes the props; the "not used by this tracker" fallback for an unknown tracker is untested. Follow-up |
| `usePageFreshQuery.ts:57, 59, 91`, `useConnectionMapping.ts:42`, `useMappedTypesOnConnectionChange.ts:51`, `useModifySettings.ts:524` hook dependency arrays | 6 | equivalent in practice: the dependencies are stable for a component's lifetime (context service, query client, the stable `followConnection`), so `[]` returns the same callback |
| `useConnectionMapping.ts:13` key `"connection-mapping"` to `""` | 1 | equivalent: both readers build the key through the same function and nothing else names it |
| `useMappedTypesOnConnectionChange.ts:23` initial `droppedTypes` | 1 | real gap: no test reads the hook before any change. Follow-up |
| `useModifySettings.ts:225` `settingsRef.current?.` and `?? []` (one no coverage), `:543` `changeConnection(undefined, false)` to `true` | 3 | equivalent: a connection change can only happen after settings loaded, and an undefined connection asks for nothing whatever the flag |
| `useCreateWizard.ts:81` `length > 0` to `true` / `>= 0` | 2 | equivalent: `mappedBoardTypes` already answers `null` for an empty board |
| `mappedTypes.ts:66` `?.types` and `?? []` (one no coverage) | 2 | the "connection holds no row for the level" case; the oracle `mappedTypes.test.ts` (not editable) does not cover it. Follow-up outside the oracle |
| `ModifyTeamSettings.tsx` / `ModifyProjectSettings.tsx` `:102` level string, `selectedWorkTrackingSystem?.` (`:178, 183` / `:198, 203`), `workItemTypes \|\| []` (no coverage) | 7 | the optional chains and `\|\| []` are defensive (the page renders the field only with loaded settings and a connection); the level string reaches the loader, which the oracle covers only through the team page. Follow-up |

## After the runs

`git status` showed only the S3 configs, results and the edited and new test files. No `.stryker-tmp-*` folder remains; reports went to the
gitignored `reports/mutation/`. `pnpm build`: see the commit report.
