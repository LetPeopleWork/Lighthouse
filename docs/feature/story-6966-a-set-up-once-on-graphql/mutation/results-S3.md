# Mutation testing — 6966 part A, slice S3 (levels and upgrade notes over GraphQL)

Run 2027-01-01 against `88f4d19dc4`, changes since `adc4b3b609`. Gate is 80 % kill rate on each module, on both stacks.

| module | score | tested | killed | survived or uncovered | timeout |
| --- | --- | --- | --- | --- | --- |
| Backend, Organisation set-up | **80.00 %** | 45 | 36 | 9 | 0 |
| Backend, `LevelsController` | **100 %** | 33 | 33 | 0 | 0 |
| Backend, both together | **88.46 %** | 78 | 69 | 9 | 0 |
| Frontend, `src/modules/organisation` | **100 %** | 45 | 45 | 0 | 0 |
| Frontend, the changed line of `useTopLevelChanges.ts` | **100 %** | 1 | 1 | 0 | 0 |
| Frontend, all together | **100 %** | 46 | 46 | 0 | 0 |

One backend survivor was closed after the run, so the first row would now read 37 of 45 (82.22 %). Stryker did not run
again for it: the same break, made by hand, turned the new test red.

Configs: `stryker.6966-A-S3.backend.json`, `stryker.6966-A-S3.frontend.json`, `vitest.stryker.6966-A-S3.mutation.ts`.

## Backend

### Closed by this pass
- `LevelChanges` line 39: a level somebody else removed between the check and the removal. Without the translation the
  answer is a server error. `LevelsControllerLevelAboveTest` has a row for it.

### Accepted survivors
- `ChangeLevelFields` lines 28, 44 and 62, `UpgradeNoteFields` line 34, the message of `_ => throw ...`: it speaks to a
  developer who adds an outcome without an answer.
- `ChangeLevelFields` line 23, the sentence when no level is found to add one on top of: the levels would have to
  disappear between two reads of the same request.
- `LevelFields` line 31, `?? []`: the read answers a row for every level, so the right side only satisfies the compiler.
- `LevelChanges` lines 21 and 54, `Single` against `SingleOrDefault`: an organisation always has exactly one leaf level.

### Not tested, because they do not compile
- Four conditions with a pattern (`is { } held`, `is StructureRead.Migrated migrated`): without the match the variable is not set.

## Frontend

Left out of the test list: `levelNumberPlaces.enforcement.test.ts` reads the source files Stryker rewrites, and
`PortfolioDetail.test.tsx` is a whole page that covers no changed line of its own.

### Learned
- 46 mutants took under 3 minutes: one oracle that mounts only hooks and two boxes covers every operation.
