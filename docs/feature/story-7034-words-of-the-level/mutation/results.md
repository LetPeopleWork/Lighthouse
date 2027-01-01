# Mutation testing: 7034 (Every text uses the word of the level it speaks about)

Gate: 80 % on each module. One section per slice.

## S1 (2026-12-31, on 288921588; the kill round is in the commit that adds this file)

Backend: N/A, because S1 changes no backend file.

| Module | Score | Tested | Killed | Survived | No coverage |
|---|---|---|---|---|---|
| Hooks (`useWords`, `useLevelItemWords`) | **100 %** | 16 | 16 | 0 | 0 |
| Level words (`wordsOfLevel`, `joinedWords`) | **94.4 %** | 108 | 102 | 5 | 1 |
| Delivery dialog (changed lines) | **93.0 %** | 43 | 40 | 2 | 1 |
| The word check (`src/tests/unitWordsRule.ts`), after the kill round | **89.1 %** | 311 | 277 | 31 | 3 |

The first three rows are from before the kill round, so they are the lower bound. The check scored 77.0 % (275 of 357) before it. The 54 %
total of the very first run is not valid: Stryker ran only tests that import a mutated file statically, and the
approved oracle of the check loads it through a path in a variable. `related: false` corrects that.

Configs: `stryker.7034-s1.frontend.json` with `vitest.stryker.mutation.ts`, `stryker.7034-s1-rule.frontend.json` with
`vitest.stryker.rule.mutation.ts`.

### Closed by this pass

- The leaf unit takes its own words once the levels are read.
- "Couldn't check what the connection offers." and "At least one item must be selected" for a level that is not read.
- The check sees `getTerm` called on an object. That was a real hole, found by the slice review.
- Rows for words in conditional and logical expressions and fragments, a file that does not parse, allowed texts, and look-alike calls. Guards and
  fallbacks of the check that no behaviour needed were deleted.

### Accepted survivors

- `wordsOfLevel`: three around "levels read, but not this one", where each path ends in the same Terminology words.
- `joinedWords`: the separator for a list of one word is never used.
- The check: variants of the pre-filter (they change only which files are parsed), anchors that no existing key or path tells apart, empty
  fallback values, type checks a non-string cannot pass anyway, and `case` labels that fall through to the same answer.
- The check, `field !== "test"` in a conditional: a comparison already ends the shown part before that line, and nobody writes a bare string as a
  condition.

### Not mutated

- One-line hand-overs of `level` in `DeliveryModals`, `DeliverySection`, `DeliveryTimelineTab` and `UpperUnitDeliveryView` produced no mutant.
- `unitWords.enforcement.test.ts` is left out of the runs, because it reads the files Stryker has rewritten.

## S2 (2026-12-31, on d00646c61; the kill round is 6995021a2)

| Module | Score | Tested | Killed | Survived | No coverage |
|---|---|---|---|---|---|
| Hooks (`useWords`), after the kill round | **85.7 %** | 14 | 12 | 2 | 0 |
| Level rules (`src/models/Levels`), whole slice | **91.3 %** | 115 | 105 | 10 | 0 |
| Level rules, the neutral words added by the kill round | **83.3 %** | 12 | 10 | 2 | 0 |
| Unit pages (`src/pages/Portfolios`, `src/pages/Units`) | **97.2 %** | 36 | 35 | 1 | 0 |
| Settings pages | **95.0 %** | 20 | 19 | 1 | 0 |
| `capitalised` | **100 %** | 5 | 5 | 0 | 0 |
| Shared components, after the kill round | **84.0 %** | 50 | 42 | 6 | 2 |
| Reports, after the kill round | **100 %** | 12 | 12 | 0 | 0 |
| Backend, `UpdateTaskNaming`, after the kill round | **100 %** | 11 | 11 | 0 | 0 |
| Backend, `UpdateController`, the lines S2 changed | **100 %** | 1 | 1 | 0 | 0 |

The first run scored 87.1 % in total (244 of 280), but reports only 52.2 % and shared components 78.6 %. Only those two, `useWords` and the new
rules were run again. The backend naming started at 5 of 11. All of `UpdateController` scores 15 of 30: its older rules about waiting and
cancelling have no fast test, scenarios that start a host carry them.

Configs: `stryker.7034-s2.frontend.json` with `vitest.stryker.s2.mutation.ts`, `stryker.7034-s2-kill.frontend.json` with
`vitest.stryker.s2kill.mutation.ts`, `stryker.7034-s2.backend.json`.

### Closed by this pass

- The neutral "Unit" and "item" were written out in many files, each with its own untested fallback. They are now one rule with its own tests.
- The words of a report owner on a higher level, in the bulk result, the list and the refusals.
- The kinds of update task that name a level, and those that name none.

### Accepted survivors

- `ActivitySection`: guards around a missing level and an unknown update type, where the other path ends in the same text or in no word. The task
  name alone, for a level without words, is not covered.
- `FeatureMoveMenu`: "somewhere", the text for a level without words, is not covered.
- `ConnectionChoiceStep`: "Select the connection to use:" for a level without words is not asserted.
- `CreateUpperUnitWizard`: "Free users cannot create at this level" looks unreachable (see `resume.md`).
- `useWords`: the check for a missing level ends in the same empty answer. `item` is proven by tests that this narrow run leaves out.
- The neutral item words: the plural "items" and "has no default size" are not asserted by a test.

## S3 (2027-01-01, on 83f93c8d7; the kill round is in the commit that adds this section)

Backend: N/A, because S3 changes no backend file.

| Module | Score | Tested | Killed | Survived | No coverage |
|---|---|---|---|---|---|
| Shared components (`UpdateAllButton`, `OnboardingStepper`), after the kill round | **100 %** | 10 | 10 | 0 | 0 |
| Level rules (`wordsOfLevel`) | **100 %** | 14 | 14 | 0 | 0 |
| Reports | **90.0 %** | 10 | 9 | 1 | 0 |
| Overview, after the kill round | **100 %** | 11 | 11 | 0 | 0 |
| Settings pages | **100 %** | 16 | 16 | 0 | 0 |

The first run scored 93.4 % (57 of 61) and took 6 min 12 s; shared components stood at 80 %.

Config: `stryker.7034-s3.frontend.json` with `vitest.stryker.s3.mutation.ts`.

### Closed by this pass

- The label and the sentence of the onboarding step that adds a leaf unit.
- Several System Admins are listed with a comma in the notice without access.

### Accepted survivor

- `useBulkCreation`: the tooltip of Create reports for a reader who may create is empty; a text there is not asserted.

### Not mutated

- `useWords` produced no mutant on the changed lines. `unitWords.enforcement.test.ts` is left out, because it reads the files Stryker has rewritten.

## S4 (2027-01-01, on f7cd48961)

Frontend: N/A, because S4 changes no frontend code, only one test's sample text.

| Scope | Score | Tested | Killed | Survived | No coverage |
|---|---|---|---|---|---|
| The lines S4 changed, in the nine mutated files | **100 %** | 27 | 27 | 0 | 0 |
| The nine whole files | 87.9 % | 290 | 255 | 12 | 23 |

Config: `stryker.7034-s4.backend.json`. 3 min 57 s, no kill round.

`ForecastFilterRuleService` stands at 61 % as a whole file (31 of 51). All its open mutants are in older code; its integration tests are left out of this
run because they are slow. The other whole files are at 75 % or more, and no open mutant is on a line of S4.

### Not mutated

- The four connectors (800 to 4,000 lines each, one to four sentences changed) and `LeafUnitCollectionEndpoints` (one sentence). Every changed sentence
  is pinned word for word by `RefusalsNameNoUnitTest`, `JiraBoardQueryAssemblyTest` or `TeamsControllerTest`.
- Sentences held in a constant produce no mutant: `ConnectionInUsePolicy`, `ServiceNowBoardVerdict` and the two shared sentences of
  `ConnectionValidationResult`. The same tests pin them.

### The refusals of `OwnerSettingRefusals` (2027-01-01, after the first EXAMINE)

Not mutated by Stryker: the fix changes only the sentences. The same 311 tests (the refusal tests and the controllers that answer them) ran before
and after it, each on a clean tree:

| Commit | Result |
|---|---|
| b14ecfa93 "a refused setting names no unit, still failing" | 26 failed, 285 passed (exit 1) |
| 3d24ca30a "a refused setting no longer calls a unit of every upper level a Portfolio" | 311 passed (exit 0) |

The old form of all three titles and of the detail is among the 26 failures, so each of the four sentences is pinned word for word.

### The detail of two ServiceNow refusals (2027-01-01, after the second EXAMINE)

The same kind of change, two sentences. The 116 tests of these refusals ran before and after it, each on a clean tree: on 66f35bc2d ("the detail of
two ServiceNow refusals names no unit, still failing") 2 failed, one per sentence; on 3eb90edb9 (the fix) all passed.

## S5 (2027-01-01, frontend on fbb97f5ba, backend on 2f8b28642)

| Scope | Score | Tested | Killed | Survived | No coverage |
|---|---|---|---|---|---|
| Frontend: the lines S5 and the later fix to the move menu changed | **100 %** | 62 | 62 | 0 | 0 |
| Backend: the lines S5 changed, in the seven mutated files | **100 %** | 8 | 8 | 0 | 0 |
| Backend: the seven whole files | 62.5 % | 64 | 40 | 10 | 14 |

Configs: `stryker.7034-s5.frontend.json` with `vitest.stryker.s5.mutation.ts`, `stryker.7034-s5.backend.json` (3 min 47 s). The first frontend run scored
89.6 % (43 of 48) in 5 min. The second run reported one survivor, the empty usage in `ConnectionAdditionalFields`, out of its incremental file: the
code it depends on had changed in another file. Broken by hand, five tests of that page fail, so it counts as killed.

All open backend mutants are in older code of files S5 only touches: the connection DTO, the two repositories and the follower counts. Many are
"no coverage" because this run selects only the tests of S5.

### Closed by this pass

- A connection is used when the server names any level for it. The second check on the count was not needed and is gone.
- No unit is named while the levels are not read, even when only leaf units are counted.

### Not mutated

- `unitWords.enforcement.test.ts` is left out, because it reads the files Stryker has rewritten.
