# Mutation testing — Epic 6474 feature B, slice S3 (one data freshness value per level)

Run 2026-11-30 against branch `wip/epic-6474-feature-b-s1`. Gate is 80 % kill rate on each stack touched.

## Frontend

**S3's frontend meets the gate: 85.51 % (59 of 69) after one kill round, up from 66.67 % (46 of 69).** Every mutant left is
equivalent or sits in code no input can reach (see below). Counted over the mutants Stryker made, all on lines S3 wrote: the two row
components are new in S3, and `SettingsService.ts` is mutated only on lines 22-40, the two freshness methods.

| run | score | mutants | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| run A (S3 as reviewed) | 66.67 % | 69 | 46 | 15 | 0 | 8 | — |
| **kill round** (tests below, incremental) | **85.51 %** | 69 | 59 | 8 | 0 | 2 | 41 s |

Config, run from `Lighthouse.Frontend/` as `pnpm exec stryker run stryker.6474b-s3.frontend.json`, with the Vitest config
`vitest.mutation.6474b-s3.config.ts`. Mutated: `LevelFreshnessRow.tsx`, `RefreshSettingUpdater.tsx`, `SettingsService.ts:22-40`,
`RefreshAndOrderingTab.tsx:14-16` (no mutant: the tab only places the rows). Tests run: every `src/pages/Settings/Refresh/*.test.tsx`
(the kill round widened this from the oracle file alone, so the new files count), `src/pages/Settings/Organization/**/*.test.tsx` and
`SettingsService.test.ts`. The JSON report `stryker-S3-frontend.json` is gitignored (`**/mutation/stryker-*.json`), as in S1 and S2.

### Per file (score / mutants / killed / survived / no coverage)

| file | run A | kill round |
| --- | --- | --- |
| `pages/Settings/Refresh/LevelFreshnessRow.tsx` | 76.67 % / 30 / 23 / 7 / 0 | 93.33 % / 30 / 28 / 2 / 0 |
| `pages/Settings/Refresh/RefreshSettingUpdater.tsx` | 69.70 % / 33 / 23 / 8 / 2 | 75.76 % / 33 / 25 / 6 / 2 |
| `services/Api/SettingsService.ts` (lines 22-40) | 0.00 % / 6 / 0 / 0 / 6 | 100.00 % / 6 / 6 / 0 / 0 |
| **total** | **66.67 % / 69 / 46 / 15 / 8** | **85.51 % / 69 / 59 / 8 / 2** |

`RefreshSettingUpdater.tsx` stays under 80 % on its own; all eight of its mutants left are equivalent or unreachable (table below).

### Kill round

Tests only, no production edit. The approved oracle `RefreshSettingUpdater.test.tsx` is unchanged.

| mutant | killed by |
| --- | --- |
| `LevelFreshnessRow.tsx:17` `value >= 1` to `value > 1` | `LevelFreshnessRow.test.tsx` "is named after its level, accepts 1 minute as the smallest value and saves it" |
| `LevelFreshnessRow.tsx:35` `if (!saved)` to `if (true)` | `LevelFreshnessRow.test.tsx` "keeps the value the admin typed once it is saved" |
| `LevelFreshnessRow.tsx:52` `slotProps` to `{}` | `LevelFreshnessRow.test.tsx` "is named after its level, …" (finds the field by its accessible name, checks `min="1"`) |
| `LevelFreshnessRow.tsx:53` `htmlInput` to `{}` | same test |
| `LevelFreshnessRow.tsx:55` `aria-label` to `` `` `` | same test |
| `RefreshSettingUpdater.tsx:49` `level.levelId === levelId` to `false` | `RefreshSettingUpdater.values.test.tsx` "compares a later change with the value saved last, not with the one first loaded" |
| `RefreshSettingUpdater.tsx:42` effect dependencies `[settingsService]` to `[]` | `RefreshSettingUpdater.values.test.tsx` "shows the values of a new settings service in place of the old ones" |
| `SettingsService.ts:22, 23, 25` (method bodies, route) | `SettingsService.test.ts` "should read the data freshness of each level" |
| `SettingsService.ts:32, 33, 35` (method bodies, route) | `SettingsService.test.ts` "should send one level's data freshness" |

`SettingsService.test.ts` also gains "should reject a data freshness without its minutes" (the list is parsed, not trusted).

Break check: Stryker is the deliberate break here. Each mutant in the table was killed in the kill round by the new test named
beside it (its `killedBy` in the report), and each had survived or had no coverage in run A.

### Mutants left, with the reason each is equivalent or unreachable

| location | mutation | verdict |
| --- | --- | --- |
| `LevelFreshnessRow.tsx:41` | `sx={{ alignItems: "baseline" }}` to `{}` | equivalent: styling only, aligns the text with the field; nothing a test or user can act on changes |
| `LevelFreshnessRow.tsx:41` | `"baseline"` to `""` | equivalent: same styling value |
| `RefreshSettingUpdater.tsx:18` | initial levels `[]` to `["Stryker was here"]` | equivalent: the start state is loading, and `LoadingAnimation` renders no rows while loading or on error; the first answer replaces the list |
| `RefreshSettingUpdater.tsx:19` | initial `isLoading` `true` to `false` | equivalent: the effect sets it to `true` before the first paint the test (or user) can see |
| `RefreshSettingUpdater.tsx:20` | initial `hasError` `false` to `true` | equivalent: the effect sets it to `false` before the first paint |
| `RefreshSettingUpdater.tsx:52` | `return true` to `return false` after a save | equivalent: a saved value changes the row's key, so the row is built again from the saved value; the row's own reset on `false` runs on the row being replaced |
| `RefreshSettingUpdater.tsx:53` | `catch` block emptied | equivalent: it then returns `undefined`, which the row treats exactly like `false` (shows the saved value again) |
| `RefreshSettingUpdater.tsx:68` | row key to `` `` `` | equivalent: every reload passes through the loading look, which removes the rows, so no stale row is kept; after a save the row's props carry the new saved value; React only logs a duplicate-key warning |
| `RefreshSettingUpdater.tsx:39` | `.catch` callback emptied (no coverage) | unreachable: `fetchData` catches every error itself, so its promise never rejects; the `.catch` stays because the lint rule against floating promises asks for it |
| `RefreshSettingUpdater.tsx:40` | `console.error` text to `""` (no coverage) | unreachable, same reason; log text only |

### Runs

- `pnpm exec stryker run stryker.6474b-s3.frontend.json` (kill round, incremental): 85.51 %, "Final mutation score of 85.51 is greater
  than or equal to break threshold 80", done in 41 s.
- `pnpm exec vitest run src/pages/Settings/Refresh src/services/Api/SettingsService.test.ts`: 4 files, 21 tests passed.
- `pnpm test --changed`: exit 0, 3 files, 12 tests passed, 0 time-budget offenders.
- `pnpm biome check ./src`: "Checked 1534 files … No fixes applied."
