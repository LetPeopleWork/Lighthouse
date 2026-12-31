# Mutation testing: Story 6967, slice S4

Run 2026-12-31 on the slice's reviewed code. The gate is 80 % per changed module.

| module | score | killed / counted | wall clock |
| --- | --- | --- | --- |
| Backend (boards, connections to choose from, defaults) | **100 %** | 10 / 10 | 3 m 44 s |
| Frontend | **91.2 %** (75.3 % before the kill round) | 145 / 159 | 7 m 16 s, rerun 5 m 7 s |

Configs: `stryker.6967-S4.backend.json`, `stryker.6967-S4.frontend.json` with `vitest.stryker.6967-S4.mutation.ts`.

- The backend run leaves out `WizardsController` and the two module registration files. `WizardsController` only hands over to
  `ConnectionBoards` now.
- Seven backend mutants did not compile, so Stryker never tested them. Two turn `All()` into `Any()` and can never compile. The
  other five are in `ConnectionBoards.cs`. Its two branches were broken by hand instead: without the "no boards" answer one
  test fails, and without the catch of a refusal three tests fail.

## Closed in the kill round

| test | what it holds |
| --- | --- |
| `BoardWizard.test.tsx`: keeps waiting for the connection it is now pointed at when an earlier one fails late | a late failure neither shows nor ends the spinner |
| `BoardWizard.test.tsx`: takes the reason and Retry away with the board that could not be read | clearing the choice clears everything about it |
| `BoardWizard.test.tsx`: reads the same board again on Retry | Retry leaves after it succeeded |
| `boardsQuery.test.ts` (new) | a connection deleted meanwhile, and the details of a refusal |
| `connectionFromAnswer.test.ts` (new) | the parent default when the tracker's own parent comes first |
| `OverviewDashboard.test.tsx`: shows its content only once the connections are there | the loading look of the overview |

The first run also showed code and a test that did nothing. The picker's resets on Confirm and Cancel left, because it forgets
its state when it opens. The test about Cancel never closed the picker and passed on an answer left over from another test; it
now closes and opens it again.

## Survivors left, with the reason

- `BoardWizard.tsx:50`, `:59`, `:97`: the read number counts down instead of up. It only has to differ.
- `BoardWizard.tsx:44`, `:54`: the first value of an error text or flag, replaced before the read ends.
- `BoardWizard.tsx:56`: a dependency array. `:153`, `:154`: a guard for a read that handles its own failures.
- `boardsQuery.ts:7`, `:26`: the text of an operation. `tsc` checks it against the schema through the generated types.
- `connectionFromAnswer.ts:167`, `:190`: the options of a connection, which no unit form reads.
- `OverviewDashboard.tsx:83`: the list while there is none; the page shows its spinner then.
