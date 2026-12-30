# Mutation testing: Story 7029 (a report names its items with the words of its unit's own level)

Run 2026-12-30 on `cd4697054`, only the lines the Story changed. The gate is an 80 % kill rate.

| Stack | First run | After the added test |
| --- | --- | --- |
| Frontend (StrykerJS) | 83.3 % (30 of 36 killed, 5 survived, 1 without coverage) | **97.2 %** (35 of 36) |
| Backend | N/A: the Story changes no backend file | |

Config: `stryker.7029.frontend.json` with `vitest.stryker.7029.mutation.ts`. The second number joins the first run with a rerun of
`reportPrintRoutes.tsx` lines 60 to 69, where all 9 mutants were killed.

## What the first run found

Nothing proved that Retry on a PDF asks again only for what failed, the terms or the levels. The two rows "asks again for the ... that failed
and leaves the ... alone" in `reportPrintRoutes.test.tsx` now do.

## Survivor

- `reportPrintRoutes.tsx` line 85, the text "Failed to load the levels" replaced by an empty text. The page only
  asks whether there is an error and never shows this text, so nobody can see the difference.
