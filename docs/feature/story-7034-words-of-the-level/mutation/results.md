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
