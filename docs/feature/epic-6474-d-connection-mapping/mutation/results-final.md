# Mutation testing, feature D final refactor (6474d)

Run 2026-12-02 against `main` @ `8675dadb2`, on frozen code. Scope: the lines changed after the slice runs
(`git diff -U0 1bb38929b HEAD` on the five files). Gate: 80 % per stack.

| stack | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET, perTest) | **98.51 %** (whole file) | 67 | 66 | 0 | 1 | 7 m 30 s |
| Frontend (StrykerJS, perTest, incremental) | **100 %** | 10 | 10 | 0 | 0 | 1 m 12 s |

Configs: `stryker.6474d.final.backend.json`, `stryker.6474d.final.frontend.json`, `vitest.stryker.mutation.final.ts`.

## Backend

Stryker.NET ignores line ranges, so `ConnectionMappingAdministrationService.cs` was mutated whole (66 mutants tested, 781 ignored by the
repository's own ignore rules, 37 compile errors). Mutants on the changed lines (63, 107, 145, 167, 172, 177, 254-256, 268-271):
1 killed, 2 compile errors, 20 ignored; none survived. The refactor mostly removed a delegate and merged two helpers, so little mutable code
changed.

Only non-kill: line 84, a string mutation to `$""` (NoCoverage). Line 84 is not in the changed lines, so it belongs to the slice runs
(accepted there) and is not touched by this refactor.

## Frontend

| file | tested | killed | survived |
| --- | --- | --- | --- |
| `models/Levels/Level.ts` (21-24) | 5 | 5 | 0 |
| `models/Mapping/mappedTypes.ts` (68-77) | 5 | 5 | 0 |
| `OnboardingStepper/levelsSentence.ts` (1, 5) | 0 | 0 | 0 |
| `OnboardingStepper/TeamsOnlyQuestion.tsx` (4, 19) | 0 | 0 | 0 |

The last two files have no mutable code on their changed lines (an import and a destructuring of `inOrdinalOrder(...)`); their behaviour
is mutated through `inOrdinalOrder` in `Level.ts`, whose five mutants are killed by `levelsSentence.test.ts` and `TeamsOnlyQuestion.test.tsx`.

First frontend run scored 50 % because the vitest include list lacked `WorkItemTypesComponent.mapping.test.tsx` and
`GeneralSettingsComponent.test.tsx`, the specs that pin the two sentences built from `WHO_CAN_MAP_IT`. Adding them to the config
(not a test change) gave 10/10.

## Closed by this pass
No new tests were needed.

## Accepted survivors / equivalents
None on changed lines. Line 84 above is outside the diff.
