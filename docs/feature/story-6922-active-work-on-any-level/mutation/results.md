# Mutation testing — 6922 S1 (Active Work on any level)

Run 2026-12-20 against `main` @ `d89f2102a` (slice base `8df3f0572`), frozen code. Gate is 80 % kill rate on each stack.

| stack | scope | score | tested | killed | survived | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.2.0) | 4 whole files | **80.95 %** | 84 | 68 | 16 | 7 m 09 s |
| Backend | mutants on the lines S1 changed | **93.33 %** | 15 | 14 | 1 | same run |
| Frontend (StrykerJS), first run | ActiveWorkIndicator whole + changed ranges | 82.00 % | 50 | 41 | 9 | 1 m 32 s |
| Frontend, after the kill round (forced, no incremental) | same | **90.00 %** | 50 | 45 | 5 | 1 m 35 s |
| Frontend, after the kill round | mutants on the changed lines | **91.18 %** | 34 | 31 | 3 | same run |

Configs: `stryker.S1.backend.json`, `stryker.6922.frontend.json`, `vitest.stryker.6922.ts` (the frontend vitest config is
gitignored in `Lighthouse.Frontend/`; this is the committed copy, listing the specs that cover the mutated files).
Changed lines are those of `git diff -U0 8df3f0572 HEAD`.

Backend filter: `ActiveWorkOnAnyLevelTest` (the oracle, an acceptance class, allowed on purpose in `allowed-slow-classes`:
it is the only suite that pins the hidden-Team and level-2 rules through the whole read, and the run still took 7 min),
`FeatureListServiceTest`, `FeatureListRowsTest`, `FeatureListRowsAboveTheTeamsTest`, `FeatureListRowsUnitsBelowTest`,
`UpperItemOutlooksTest`, `UpperItemOutlooksUnitsBelowTest`. 82 mutants "will be tested" after scoping, matching four files.

## Backend

| file | scored | killed | survived / no coverage | on changed lines |
| --- | --- | --- | --- | --- |
| `FeatureListActiveWork.cs` | 12 | 10 | 2 | 10 / 11 |
| `FeatureListService.cs` | 19 | 14 | 5 | 0 / 0 (the changed lines are a rename and an extra argument, no mutant) |
| `UpperItemOutlooks.cs` | 38 | 31 | 7 (2 no coverage) | 1 / 1 |
| `FeatureListRows.cs` | 15 | 13 | 2 | 3 / 3 |

Whole-file figures are 83.33 %, 73.68 %, 81.58 % and 86.67 %; `FeatureListService.cs` is below 80 % only through older
code S1 did not change (nothing on its changed lines is unkilled).

### Closed by this pass
None needed on the backend: the changed-line score is above the gate.

### Accepted survivors
- `FeatureListActiveWork.cs:45` `ConfigureAwait(false)` to `true`: equivalent, it cannot change a result. (changed line)
- `FeatureListActiveWork.cs:89` `Length > 0` to `>= 0`: equivalent. An item with an empty reference id would add a watch for the
  empty reference, and no Team ever has the empty reference in progress, so the output is the same.
- `FeatureListService.cs:42` (`everyFeatureIsLoaded: false` to `true`), `:97` (`ConfigureAwait`), `:60` two `Length` comparisons, `:63`
  negation: older code outside S1's lines. Not touched by this slice.
- `UpperItemOutlooks.cs:30, 46, 137, 156, 157` and the no-coverage `:55-56`: older code paths of the outlook reader outside
  S1's one added method (`ItemsRightAboveTheTeamsBelowEach`, lines 77-86, whose mutant is killed).
- `FeatureListRows.cs:45, 68`: older lines, outside S1's one added line (29, killed).

## Frontend

| file | scored | killed | survived | on changed lines |
| --- | --- | --- | --- | --- |
| `ActiveWorkIndicator.tsx` (whole) | 29 | 26 | 3 | 17 / 18 |
| `columns.tsx:199-214` | 15 | 15 | 0 | 10 / 10 |
| `UpperUnitFeatureList.tsx:124-131, 164` | 5 | 3 | 2 | 3 / 5 |
| `FeatureList.ts:19, 49-50` | 1 | 1 | 0 | 1 / 1 |

### Closed by this pass (first run: 82.00 %, 9 survivors; after: 90.00 %, 5)
Two new specs, outside the oracle files, each shown to fail on its mutant (deliberate break, then restored):
- `columns.activeWork.test.tsx`: the Active Work column sorts as a boolean (type changed to `"string"` fails), is `true` for a
  readable Team (condition replaced by `false` fails), is `true` for hidden Teams only, and is exactly `false` otherwise
  (default `() => undefined` fails). Kills `columns.tsx` lines 199, 203, 207.
- `FeatureList.activeThroughUnreadableTeams.test.ts`: a list from a server that sends no hidden-Team marks reads as none
  (default replaced by `["Stryker was here"]` fails); the marks are kept when sent. Kills `FeatureList.ts:19`.

### Accepted survivors
- `ActiveWorkIndicator.tsx:32, 59, 83`: a `sx` style object emptied or a style string blanked (link underline, icon margin).
  Look only; the user sees these, and the maintainer checks the tooltip visually. Not worth a pixel test.
- `UpperUnitFeatureList.tsx:126` (two mutants): `?? []` fallback replaced and the optional chain dropped. Equivalent: the row
  cells exist only once the list data has arrived, and a fallback that is never a reference id gives the same answer.

`git status` was checked after each frontend run: only the two new specs were untracked.
