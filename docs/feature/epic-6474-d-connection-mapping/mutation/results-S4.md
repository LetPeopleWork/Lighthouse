# Mutation testing — Epic 6474 feature D, slice S4 (the first-run set-up names the levels and offers Teams only)

Run 2026-12-02 against `main`. Gate is 80 %. Frontend only: S4 changed no backend file, so the backend needs no run. One kill round with tests
in non-oracle files only (`OnboardingStepper.test.tsx`, a new `TeamsOnlyQuestion.test.tsx`); `OnboardingStepper.levels.test.tsx` and
`levelsSentence.test.ts` are unchanged. The round also found one behaviour defect, fixed in its own commit (below).

| stack | run | scope | score | killed | survived | no coverage | timeout |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS) | first run | S4's production lines (91 mutants) | 79.12 % | 72 | 19 | 0 | 0 |
| Frontend (StrykerJS) | **kill round** | S4's production lines (96 mutants) | **88.54 %** | 85 | 11 | 0 | 0 |

The kill round has 5 more mutants than the first run because the fix added a line to `TeamsOnlyQuestion.tsx`.

Config `stryker.6474d.S4.frontend.json` with `vitest.stryker.mutation.S4.ts`, run from `Lighthouse.Frontend/` as
`pnpm exec stryker run ../docs/feature/epic-6474-d-connection-mapping/mutation/stryker.6474d.S4.frontend.json --incremental`.
Mutated whole: `levelsSentence.ts`, `TeamsOnlyQuestion.tsx`. Mutated by S4's `git diff -U0` ranges: `OnboardingStepper.tsx` (79-82, 89, 103-110,
190-204, 248-254) and `OverviewDashboard.tsx` (54-55, 107, 109-112, 277-280). Import lines and the props interface carry no mutants and are left out.

Per file after the kill round (killed / survived): `levelsSentence.ts` 11 / 0, `OnboardingStepper.tsx` 47 / 3, `TeamsOnlyQuestion.tsx` 22 / 8,
`OverviewDashboard.tsx` 5 / 0.

## Fix found by the round

`TeamsOnlyQuestion` took `levels[0]` and `levels[1]` as they arrived, so a reply with the upper level first asked "Do you also group Portfolios
into Teams?" while `levelsSentence` above it ordered by ordinal. It now orders the two by ordinal. Commit `fix(structure): the Teams only question
names the levels by their ordinal`, with a test that failed first.

## Closed by this pass

| Mutant | Test that now pins it |
| --- | --- |
| `isSystemAdmin = false` / `isPremium = false` defaults flipped | no Teams only question and no rename link when the caller passes no role; no rename link for a System Admin without Premium |
| `levels.length > 0` weakened to `true` / `>= 0` | empty level list writes no sentence (the sentence would throw on it) |
| `setKeepsBothLevels(true)` to `false` / empty arrow | choosing "Yes, Teams and Portfolios" drops the question and calls nothing |
| `setIsRemoving(true)` to `false` | both choices disabled while the removal is pending; a second click calls `onTeamsOnly` once |
| `useState(false)` for `removalFailed` to `true` | no failure line before a choice |
| `setRemovalFailed(false)` to `true` | an earlier failure line is hidden while the next try is pending |
| sort condition removed or inverted | levels in order and in reverse order both read correctly |

## Accepted survivors (11)

| Mutant | Why it cannot be killed meaningfully |
| --- | --- |
| `OnboardingStepper.tsx:109` `onTeamsOnly !== undefined` to `true` | Equivalent: the render guard at line 248 repeats `&& onTeamsOnly`, so the question never shows without the callback either way. |
| `OnboardingStepper.tsx:248` `levels !== undefined` to `true` | Equivalent: `asksTeamsOnly` already needs `hasBothLevels`, which needs `levels`. The guard only narrows the type for the compiler. |
| `OnboardingStepper.tsx:191` `sx={{ mb: 2 }}` emptied | Spacing only; jsdom computes no layout. |
| `TeamsOnlyQuestion.tsx:20` `<` to `<=` | Equivalent: with equal ordinals both orders name the same two levels in the same position-independent way the data allows; two levels never share an ordinal. |
| `TeamsOnlyQuestion.tsx` six `sx` mutants (object emptied, `display`, `flexDirection`, `alignItems`, `display`, `flexWrap` blanked) | Layout styling; jsdom computes no layout and the repository does not assert style strings. |
