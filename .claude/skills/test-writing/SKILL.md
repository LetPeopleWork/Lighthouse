---
name: test-writing
description: How Lighthouse writes tests so they are fast, sit in the lowest layer that can prove them, and can fail. Load it before you write, change or plan any test, acceptance scenario text or test plan, then read the half for your stack (references/frontend.md for the frontend, references/backend.md for the backend). Applies to DISTILL and DELIVER steps and to reviewers of their output.
---

# Test writing

Read this file in full, then the half for your stack: `references/frontend.md` for the frontend, `references/backend.md` for the backend.
Read each file with the read tool in full mode and fresh, not as a line window. Each file ends with a line "End of <file>". Quote that last line back in
your report, one per file. If you did not see it, you read a cut copy: read the file again in pages.

## Checklist

Tick every item before you write a test, and again before you hand it over.

1. Name the behaviour in one sentence, and the lowest layer that can prove it (see "Layer rule").
2. A rule (arithmetic, ordering, filtering, validation, wording, a decision) is asserted on a function or hook, not through a render.
3. One render per wiring: several checks of one wiring share one render within one test.
4. The fixture is as small as the behaviour allows. A long list only when the list itself is the test.
5. Time is a fake clock, advanced by the test or left to follow real ticks (`shouldAdvanceTime`). Never a sleep or a real wait.
6. A slow or flaky test is made smaller or deterministic. It is never given a longer timeout or a retry.
7. The test passes alone, in the file's order and in a shuffled order. It builds its own state and resets what it changes.
8. A new view pins its loading look and its failure look, not only the loaded one.
9. The test can fail: you deleted or inverted the production line it claims to cover, saw it go red, put the line back, and `git diff` shows that file as it was.
10. Names are plain words. The test says Feature and Work Item, never a tracker's word. No nWave scenario tags (see the last section).
11. You ran the fast loop for what you touched (see "The fast cycle") and the test the step names.
12. Backend: a new acceptance scenario starts at the application-service port (`ServicePortHarness`, or `new` for up to three collaborators) under `Tests/Acceptance/<Feature>/`.
13. Backend: a test starts a host only as a named skeleton or as a wire contract in `Tests/Contracts/`, never as the default.
14. Backend: the rule is pinned by a unit test or at the port, and the wiring by one host test.
15. Backend: each fixture builds its own state; no state is shared across fixtures.
16. Backend: time is `FakeLighthouseClock`, never the ambient clock.
17. Backend: a feature's mutation config names `Tests.Acceptance.<Feature>`, since that folder is outside the integration filter.
18. Improve the tests you touch: when you touch a test class, leave it better than you found it (see "Improve the tests you touch").
19. You read this file and the half for your stack in full mode, fresh, and quoted the last line of each back.

## The fast cycle

Inside a DELIVER step, work on the fast loop; the full gates run later.
Red, green and refactor use `pnpm test:fast --changed` (`pnpm test --changed` after a component edit) and
`Lighthouse.Backend/Test-Fast.ps1`, which builds first,
plus the test the step names, whatever its tier. A step whose behaviour lives in a `.test.tsx` or an integration test also runs its own named test.
The full gates run once per slice, when it is ready. Small fixes after that get the tests they affect plus both builds; CI runs the rest.
A clean fast loop never replaces them.

On the backend, `Lighthouse.Backend/Test-Fast.ps1 -Changed` narrows the run to what you edited: the changed test classes or their
folder, the whole fast set when that is not enough, and no test when no backend file changed. Ask with `-Changed -WhatIf` first; it prints the choice with its reasons and
runs nothing. A run of the whole fast set or of `Architecture` takes the heavy-run lock, a run of a few classes does not. A chosen
run leaves out the architecture rules, so run them before the slice ends.

## Layer rule

A test lands in the lowest layer that can prove it. From the bottom: a function or hook with no DOM (a `.test.ts` file); one rendered
component with its wiring (a `.test.tsx` file); an integration test across the host; an end-to-end test with Playwright. On the backend the
lowest layer that can prove a business outcome is the application-service port, below the host (see `references/backend.md`).
Moving a test down beats adding one higher up. Time is the gate: each test has a per-test limit, and a test that cannot meet it belongs lower.

The frontend limit is read from `vitest.config.ts` (`BUDGET_SECONDS` for a `.test.tsx` test, `FAST_BUDGET_SECONDS` for any other test
file) by the reporter `src/tests/timeBudget/timeBudgetReporter.ts`, which prints a `Time budget:` summary line ending in `offenders`.
On CI every limit is multiplied by a factor and a file's first test gets an allowance (`LIMIT_FACTOR`, `FIRST_TEST_ALLOWANCE_SECONDS`).
A test over its limit that is not in the allow-list `src/tests/timeBudget/slowTests.ts` fails the run. The allow-list says a test is "listed here with why it
is slow": a listed test carries a reason and a ceiling, and is the exception, not a way out.

Finding: tests asserted on a function took a fraction of the time of tests proving the same kind of rule through a rendered page or dialog,
and the slowest tests in a green main run are page and dialog tests that render long lists.

## Improve the tests you touch

When a change touches a test class, on either stack, it leaves the class better than it found it.
On the backend, the rows it touches move down to the application-service port or to unit level, so a line comes off `HostUsersStillToMove`.
On the frontend, a test moves down a layer that the frontend half allows: a rule goes onto a function or hook, a render is shared, a fixture shrinks.
The how is in each half, as its last rule. A touched test is never made slower, and never kept as it is because it was there first.

## A check that cannot fail is not a check

Finding: a test that compares a value with the result of the same computation, or asserts on a mock set up to return the value it
asserts, stays green after the production line is deleted. Stryker mutates product code per feature, and a mutation run may not catch a
change to visible text; a change that only adds or edits tests has nothing to mutate. So the deliberate break is the proof, not an option: delete or
invert the production line the test covers, run the one test, see it red for the reason in its name, put the line back.

Example, with `getBubbleSize` from `src/utils/charts/scatterMarkerUtils.tsx`:

```ts
// Cannot fail: the expectation is computed by the code under test.
expect(getBubbleSize(4)).toBe(getBubbleSize(4));

// Can fail: the expected value is written out.
expect(getBubbleSize(4)).toBe(11);
```

## The pyramid is a direction

Steer by this picture: about ninety percent of tests fast, about nine and a half percent integration, about half a percent end to end,
by test count; a target picture, not a measurement. It is a direction and gates nothing, because a share can be met by adding trivial tests. What gates is time, by the layer
rule above.

## No nWave scenario tags

The rule is in `CLAUDE.md` (DISTILL writes no nWave scenario tags into the code); it holds for every test this skill guides.

End of SKILL.md
