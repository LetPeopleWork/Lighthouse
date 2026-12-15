# Mutation testing: 6844 (items without a parent on the next level up)

Run 2026-12-15. Gate is 80 % on each stack. Backend: Stryker.NET, `perTest`, class-name filter; the S5 oracle class
`ItemsWithoutParentTest` is listed under `allowed-slow-classes` because it is the only test of the count end to end (it
runs on in-process SQLite with no web host, 5 tests in about 5 s); no other acceptance, integration or host class is in
the filter. Frontend: StrykerJS, `perTest`.

| stack | scope | score | tested | killed | survived |
| --- | --- | --- | --- | --- | --- |
| Backend, S5 members only | `HasParentIn`, `LevelAbove`, `UnitReader.LevelAboveUnit`, the count in `FeatureListService`, `ReferencesHeldOn`, the `WithoutParent` line of `FeatureListRows` | **86.36 %** | 22 | 19 | 3 |
| Backend, all seven mutated files | whole files, S5 lines are a small part of them | 36.84 % | 95 | 35 | 60 |
| Frontend | `ItemsWithoutParentNote.tsx` and its mount in `UpperUnitFeatureList.tsx` | **80.95 %** | 21 | 17 | 4 |

The whole-file backend score is buried by `Feature.cs`, `FeatureRepository.cs` and `UnitReader.cs`, which S5 changed in a few
lines and whose other code no S5 test reaches; those survivors are pre-existing lines and are not recorded one by one.
The S5 figure above is taken from the mutants on the S5 lines in the Stryker report.

Configs: `stryker.6844.backend.json`, `stryker.6844.frontend.json`, `vitest.stryker.6844.ts`.

## Tests added
- `FeatureParentTest`: an empty reference is never a parent, a held one is, and an empty reference stays no parent beside an empty held one.
- `FeatureRepositoryHeldOnLevelTest`: the references held by items on one level, once each, ignoring other levels and unasked references, and an item held on two levels counts on each (killed `Any` to `All`).
- `FeatureAboveTheTeamsTest`: `LevelAbove` of a held level, of the top, and of a level the structure does not hold (killed `FirstOrDefault` to `First`).
- `UnitReaderLevelAboveTest` (earlier): found level, no level above, unit not found, loud refusal without the structure query.
- `UpperUnitFeatureList.withoutParent.test.tsx`: the count shows on the page in the tenant's word, and the note's Retry loads the list again (killed the `onRetry` mount mutant).

## Accepted survivors
- `FeatureListService.cs:59` (`reference.Length > 0` to `>= 0`): equivalent, an empty reference reaches `HasParentIn`, which refuses it anyway.
- `FeatureRepository.cs:169` (the early return for no references): equivalent, the query over no references answers nothing.
- `UnitReader.cs:9`: the text of the refusal message.
- Frontend `ItemsWithoutParentNote.tsx` lines 30 and 50: the `sx` layout of the note (flex row, gap, margin); cosmetic, no behavior.
- `FeatureListOwners.cs` has no mutants: it only delegates.
- `git status` after the frontend run showed no stray mutant.
