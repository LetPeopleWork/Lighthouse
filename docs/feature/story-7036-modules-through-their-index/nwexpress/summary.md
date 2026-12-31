# nwexpress summary

kit: be201cb48c6ac7bf6514670405fabea8627a0ba46492947106b9ab413acaf0dd commit: none

## Request coverage

- S1: Card: t-7036
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S2: A frontend module (`Lighthouse.Frontend/src/modules/<module>`) should be used only through its `index.ts`.
  - promises: P1
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S3: ADR-270 and ADR-301 rule 10 say so,
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S4: but no check holds it: six production imports and 62 test import pairs reach past an entry today.
  - promises: P1, P6
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S5: Story #6966 creates the next module, so the
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S6: check must exist first.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S7: Behaviour-free for users.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S8: Read first, in full: `docs/feature/story-7036-modules-through-their-index/feature-delta.md` (decisions I1 to I4, D1 to D4, and what a trial of
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S9: Fallow 4.0.0 showed), `docs/product/architecture/adr-269-*.md`, `Lighthouse.Frontend/.fallowrc.json`,
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S10: `Lighthouse.Frontend/src/layerBoundaries.enforcement.test.ts`, `.claude/skills/test-writing/SKILL.md` and its `references/frontend.md`,
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S11: and the frontend sections of `docs/ci-learnings.md` and `CLAUDE.md`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S12: One slice:
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S13: 1.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S14: New cases in `src/layerBoundaries.enforcement.test.ts` and the check on the real code, seen RED for the right reason and committed first
  - promises: P1, P6
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S15: where the hooks allow it; otherwise record the RED output and commit it together with the change.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S16: 2.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S17: `.fallowrc.json` as in D1: `modules` gets `autoDiscover: ["src/modules"]` and `publicFiles: ["index.ts"]`; zones for files directly in `src` and for
  - promises: P1, P3, P4
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - tests P3: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - tests P4: src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
- S18: `src/tests`; `coverage` with `requireAllFiles` and `allowUnmatched: ["*", "public/**"]`; the rule `from: modules` goes.
  - promises: P4
  - tests P4: src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
- S19: Findings of the kind
  - promises: P4
  - tests P4: src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
- S20: boundary-coverage carry `details.path` and no `from_path`, so the reader of the report must handle them.
  - promises: P4
  - tests P4: src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
- S21: 3.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S22: The run that includes tests (D2): no `--production`, the configuration read from `.fallowrc.json` with `publicFiles` extended by `testing.ts` and
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S23: `*Api.ts`, only findings with `details.reason === "internal_file"` whose importer is a test file or lies in `src/tests`.
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S24: 4.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S25: The exception for `ApiServiceContext.ts` as one rule (D3), and the list of the 62 test import pairs, compared in both directions (D4).
  - promises: P5, P6
  - tests P5: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S26: 5.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S27: Fix the four other production imports: `App.tsx` (2), `BaseMetricsView.tsx` (1), `usageDataReporter.ts` (types only, 1), by exporting from the module's `index.ts`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S28: The lazy `ReportsPage` stays lazy inside `index.ts`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S29: Follow tests that mock or import the old paths where they no longer apply.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S30: 6.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S31: Update the texts in the same test and in ADR-269 that say only production files are checked, if they became wrong.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S32: - I1 to I4 in the feature document are the maintainer's and bind.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S33: In particular: tests follow the rule with a list that only shrinks; the list is not
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S34: emptied in this Story; `ApiServiceContext.ts` keeps naming the API ports by file.
  - promises: P5, P6
  - tests P5: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S35: - Do not move or rename module files, and do not change what a user sees.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S36: - Work in this checkout, on its current branch.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S37: No push, no rebase, no merge, no `git stash`, no ADO change.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S38: - Rigor `standard`: start the independent reviewer (`nw-software-crafter-reviewer`) with model `haiku`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S39: - Test rules, for you and for the reviewer: read the test-writing skill and its frontend half with ctx_read in full mode and `fresh=true`, and quote the last line of each
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S40: back.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S41: No nWave scenario tags in the code.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S42: Every new test must be able to fail for a real defect, shown by a deliberate break in place that is then undone.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S43: No test that repeats
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S44: another.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S45: Where nWave's test rules disagree with that skill, the skill wins.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S46: The reviewer names any test that cannot fail or adds nothing, and does not approve without a recorded RED.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S47: - Comments are rare, in plain words, and never cite a decision id or an ADR as the explanation.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S48: - Do not use `code-fact`: it needs so much memory that it has frozen this machine.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S49: This also overrides review instructions that ask for it.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S50: - Never link or copy `node_modules`, and never run frontend tests in a copy of the frontend.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S51: `node_modules` is installed here.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S52: - Run tests through the package scripts, for example `pnpm test src/layerBoundaries.enforcement.test.ts`, never `vitest` directly.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S53: Fast loop: that file, plus `pnpm test --changed`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S54: - A shell command is killed after about 120 seconds with exit 137.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S55: Anything that may take longer than a minute: start it with `ctx_shell` and `run_in_background: true` and a
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S56: `timeout_ms`, as `<command> > <log> 2>&1; echo "exit=$?" >> <log>`, then wait in rounds of `bash .claude/scripts/wait-round.sh <log>` until it prints `done: exit=N`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S57: - One heavy run at a time on this machine: put `bash .claude/scripts/heavy-run.sh` in front of `pnpm test` (full) and `pnpm test --changed`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S58: Waiting for the lock is not a hang.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S59: Focused runs and `pnpm build` do not need it.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S60: The reviewer does not repeat the full suite; it reads the log of yours.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S61: - Commits: conventional, refactor apart from the check, scope `frontend`, subject ends with `(Story 7036)`, hooks on.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S62: Each message ends with
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S63: `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>` and `Claude-Session: https://claude.ai/code/session_01ToezcR6eSMPK3psrxNZ577`, and no other trailer.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S64: - The process lines about `nwave-ai tests run`, pytest and "never with a file lock" are for Python projects.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S65: Here `pnpm test` with the heavy-run script above replaces them.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S66: For a JUnit report, pass
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S67: Vitest's `--reporter=junit --outputFile=<path>` through `pnpm test`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S68: RED is shown in this checkout, before the change or with the change undone in place, not in an archived copy of the tree.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S69: The time limits per test are those of the test-writing skill: this file starts Fallow for each case, about 0.3 seconds, and that is accepted.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S70: - Use absolute paths below the working directory in ctx_* calls.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S71: A relative path may resolve to the main checkout, which you must not touch.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S72: Unless a sentence says otherwise, it is observed through `pnpm test src/layerBoundaries.enforcement.test.ts` in `Lighthouse.Frontend`.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S73: On the base commit that file passes with 22 tests, and the cases below are not in it.
  - promises: P1
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S74: 1.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S75: A production file outside a module that imports a file of the module other than `index.ts` fails the check, which names both files.
  - promises: P1
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S76: The cases are an importer in a page, one in another module, one directly in `src`, and a type-only import.
  - promises: P1
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S77: 2.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S78: A module that imports the `index.ts` of another module is not reported, and a page that imports it is not reported.
  - promises: P2
  - tests P2: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S79: 3.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S80: A module added later is covered with no change to the configuration: the cases use a module name that the configuration does not mention.
  - promises: P3
  - tests P3: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S81: 4.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S82: A production file in a new top-level folder of `src` fails the check, which names it, and so does a file directly in `src/modules`.
  - promises: P4
  - tests P4: src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
- S83: 5.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S84: `src/services/Api/ApiServiceContext.ts` may import `src/modules/<module>/<Name>Api.ts`.
  - promises: P5
  - tests P5: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
- S85: The same import from another file in `src/services` fails.
  - promises: P5
  - tests P5: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
- S86: `ApiServiceContext.ts` importing an inner file with another name fails.
  - promises: P5
  - tests P5: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
- S87: 6.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S88: A test outside a module may import `index.ts`, `testing.ts` and `<Name>Api.ts` of it.
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S89: Another inner file is reported, for a test file and for a kit in `src/tests`.
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S90: A module's own test may import its inner files.
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S91: A production file that imports `testing.ts` fails.
  - promises: P1
  - tests P1: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- S92: 7.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S93: On the real code, the production imports that reach past an entry are exactly the two of `ApiServiceContext.ts` that sentence 5 allows.
  - not-testable (challenge this): red cannot show it on the base commit; the existing sixteen-leaks test on the real code turns red for the four other imports after the configuration change and before the fix
- S94: The listed test imports equal the found ones in both directions.
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S95: The trial found 62 pairs in 20 files; the number may fall where a fix removes one, and may not grow.
  - promises: P6
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - tests P6: src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- S96: 8.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S97: The existing layer rules and their sixteen listed leaks are unchanged.
  - not-testable (challenge this): preservation, the existing layer tests pass before and after
- S98: 9.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S99: `pnpm build` exits 0 without an error or a warning from Biome, `tsc` or Vite, and the page of the reports of several units keeps a chunk of its own.
  - not-testable (challenge this): observed by running pnpm build and reading its output
- S100: On the base commit the build prints `assets/ReportsPage-….js 19.15 kB`, `ReportPrintPage-….js 0.44 kB`, `ReportsPrintPage-….js 0.92 kB` and `index-….js 1,221.66 kB`.
  - not-testable (challenge this): base numbers, compared by hand with the build output
- S101: 10.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S102: The full `pnpm test` passes once, before the handoff, and its time budget reports 0 offenders.
  - not-testable (challenge this): observed by one full pnpm test run
- S103: Lighthouse.Frontend/src/**/*.test.ts* | change | tests that import or mock a path that is now exported from an index
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S104: The RED evidence is a JUnit report of a run of the new tests failing on the base commit.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S105: Keep it where the executor declares it, in the workspace, not in docs/feature.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check
- S106: Name the base commit and the candidate commit beside it in the closing record.
  - not-testable (challenge this): heading, context or process instruction, no behaviour of the check

## Edge matrix

- I1.empty: n/a (challenge this): a project with no import past an entry reports nothing, already held by the listed-leak tests
- I1.unknown: a finding with neither both ends nor a path => the reader throws and the test fails | self-probe: not probed | pre-feature not probed
- I1.malformed: n/a (challenge this): a report that is not JSON or has no list already fails, existing guard unchanged
- I1.dependency-gone: the checker cannot start or exits with another status => the test fails, existing test covers status 2 | self-probe: not probed | pre-feature not probed
- I1.repeated: n/a (challenge this): one entry per file pair, existing test covers repeated imports
- I1.concurrent: n/a (challenge this): each run reads the tree and writes only its own temporary folder
- I1.crash: n/a (challenge this): a killed run has no status 0 or 1 and fails the test through the existing guard

## Definition of done

- SC1 (P1): not-held (no held self-probe case)
  - GIVEN a fixture with module "billing" and imports from "src/pages/Page.tsx", module "shipping", "src/App.tsx", a type import, a nested index.ts and testing.ts
  - WHEN findLeaks runs on it
  - THEN exactly 6 entries naming both files
  - test: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- SC2 (P2): not-held (no held self-probe case)
  - GIVEN a module and a page that import "src/modules/billing/index.ts"
  - WHEN findLeaks runs
  - THEN none of those 2 imports is listed
  - test: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- SC3 (P3): not-held (no held self-probe case)
  - GIVEN the module name "billing", absent from ".fallowrc.json"
  - WHEN findLeaks runs
  - THEN its inner imports are listed, 6 entries
  - test: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
- SC4 (P4): not-held (no held self-probe case)
  - GIVEN "src/workers/sync.ts", "src/modules/loose.ts", "public/serviceWorker.js" and "tooling.config.ts"
  - WHEN findLeaks runs
  - THEN exactly ["src/modules/loose.ts","src/workers/sync.ts"]
  - test: src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
- SC5 (P5): not-held (no held self-probe case)
  - GIVEN ApiServiceContext.ts importing "BillingApi.ts", "inner.ts" and "nested/NestedApi.ts", and "Other.ts" importing "BillingApi.ts"
  - WHEN findLeaks runs
  - THEN exactly 3 entries, the direct port import is not one
  - test: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
- SC6 (P6): not-held (no held self-probe case)
  - GIVEN a page test, a kit in src/tests, a hook test and a module own test that import "inner.ts", and a page test using "index.ts", "testing.ts" and "BillingApi.ts"
  - WHEN findDeepTestImports runs
  - THEN exactly 3 entries, the three entries and the own test are absent
  - test: src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything

## Questions for the owner

- S17: Keep that import allowed, as ADR-269 says each layer allows every zone except the named ones?
  - existing behaviour: a layer allow list names no zone for files directly in src, so naming them as a zone would newly refuse a layer file that imports one
  - status: ANSWERED
  - answer: the layer allow lists gain the zone for files directly in src, so no layer import that was allowed before becomes a leak
- S23: May the run that includes tests drop the layer rules from its copy of the configuration?
  - existing behaviour: a layer rule reports a hook, component, model or utility test import in place of the module entry it passes, with no internal_file reason
  - status: ANSWERED
  - answer: the copy of the configuration for the test run has an empty rules list as well as the longer publicFiles, so a layer rule cannot hide a deep test import; owner absent, decided by the executor
- S93: Should the two pairs be observed once and not pinned by a test?
  - existing behaviour: D3 makes the exception a rule so that a new module needs no new entry, while pinning exactly two pairs would need one
  - status: ANSWERED
  - answer: no test pins the two ApiServiceContext pairs; the rule allows that shape and the pairs are observed once by a recorded probe; owner absent, decided by the executor

## Observed side effects (git, BASE to HEAD)

- M ARCHITECTURE.md (+1 -1 lines)
- M Lighthouse.Frontend/.fallowrc.json (+18 -19 lines)
- M Lighthouse.Frontend/src/App.tsx (+1 -2 lines)
- M Lighthouse.Frontend/src/components/Common/ParentWorkItemCell/ParentWorkItemCell.test.tsx (+1 -1 lines)
- M Lighthouse.Frontend/src/layerBoundaries.enforcement.test.ts (+300 -13 lines)
- M Lighthouse.Frontend/src/modules/flow-metrics/index.ts (+1 -0 lines)
- M Lighthouse.Frontend/src/modules/reports/index.ts (+8 -0 lines)
- A Lighthouse.Frontend/src/modules/reports/testing.ts (+2 -0 lines)
- M Lighthouse.Frontend/src/pages/Common/MetricsView/BaseMetricsView.tsx (+1 -1 lines)
- M Lighthouse.Frontend/src/services/UsageData/usageDataReporter.ts (+1 -4 lines)
- M Lighthouse.Frontend/src/tests/sourcesReached.ts (+5 -1 lines)
- M docs/feature/story-7036-modules-through-their-index/feature-delta.md (+14 -0 lines)
- A docs/feature/story-7036-modules-through-their-index/nwexpress/REQUEST.md (+105 -0 lines)
- A docs/feature/story-7036-modules-through-their-index/nwexpress/summary.md (+749 -0 lines)
- M docs/product/architecture/adr-269-frontend-layer-rules-are-checked-by-fallow-and-ratcheted-in-an-enforcement-test.md (+8 -5 lines)

## Commits (git log, BASE to HEAD)

- 3490016a5 test(frontend): a module used past its index.ts fails the layer check (Story 7036)
- 637327a0d refactor(frontend): the module imports that reached past an index.ts go through an entry (Story 7036)
- 7ca392872 chore(frontend): the layer check holds module entries, in tests too (Story 7036)
- 640a633f3 docs(frontend): ADR-269 and the feature record say what the module check covers (Story 7036)
- 5f5af89b1 docs(frontend): the architecture overview says how modules are entered (Story 7036)
- 289fda7ec test(frontend): the reach of a source file skips imports the build erases (Story 7036)
- 85e5e5fe8 docs(frontend): the record of the module entry check (Story 7036)
- f92aa5e65 docs(frontend): the architecture overview counts the listed layer leaks right (Story 7036)

## Review

- candidate frozen: commit:85e5e5fe8f3608a4432d022c07b4cc4f87ab7efd (recorded 2026-12-31T16:50:00+00:00)
- verdict: accepted by nw-software-crafter-reviewer-haiku for commit:85e5e5fe8f3608a4432d022c07b4cc4f87ab7efd (recorded 2026-12-31T16:57:02+00:00); it holds for that identity only
- unverified: PRD-PO-1 (not-judged: Request outcome-to-promise record for the design is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-DES-1 (not-judged: Proposed-decision record for this Request is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-DES-2 (not-judged: slice ownership record is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-DES-3 (not-judged: slice-to-product-slice mapping is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-DES-7 (not-judged: guard-row decision for general laws is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-DES-16 (not-judged: reuse-analysis targets record is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-DES-17 (not-judged: paradigm statement for the design facts is not in the lane view; touched code is config and tests); it blocks nothing and is not a yes
- unverified: ARCH-4 (not-judged: whole-graph inward-dependency report was not run; only the cycle probe for the reports and flow-metrics indexes was run); it blocks nothing and is not a yes
- unverified: TEST-9 (not-judged: port class treatment does not apply: the tests drive the Fallow binary over fixture roots, with no port or double); it blocks nothing and is not a yes
- unverified: TEST-11 (not-judged: general-law verification selection for the change is not in the lane view; the check was run as the selection); it blocks nothing and is not a yes
- unverified: TEST-12 (not-judged: obligation-to-observation mapping record is not in the lane view); it blocks nothing and is not a yes
- unverified: TEST-20 (not-judged: domain-reader wording was not assessed against a vocabulary record; titles were checked for symbols and paths only); it blocks nothing and is not a yes
- unverified: PRD-ORC-1 (not-judged: obligation enumeration O1 with DESIGN ids is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-ORC-2 (not-judged: shared-obligation coverage records are not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-ORC-8 (not-judged: NotTested declarations are not in the lane view; none is present in the test file); it blocks nothing and is not a yes
- unverified: PRD-ORC-11 (not-judged: the feature DSL is not in the lane view; helpers are local to the file and were read only); it blocks nothing and is not a yes
- unverified: PRD-ORC-14 (not-judged: incidental-test deletion record is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-ORC-15 (not-judged: pre-edit oracle review record is not in the lane view); it blocks nothing and is not a yes
- unverified: OBL-ORACLE-1 (not-judged: whether spawned Fallow over fixture roots is the DESIGN-declared locator is a design question not in the lane view); it blocks nothing and is not a yes
- unverified: OBL-ORACLE-2 (not-judged: no construction restriction or error-code identity is in scope; row not applicable); it blocks nothing and is not a yes
- unverified: OBL-CRAFT-2 (not-judged: crafter fail-fast call record is not in the lane view); it blocks nothing and is not a yes
- unverified: PRD-CRAFT-2 (not-judged: the oracle baseline is not in the lane view, so the diff of the oracle cannot be separated from the declared test change); it blocks nothing and is not a yes
- unverified: PRD-CRAFT-3 (not-judged: projected DESIGN decisions are not in the lane view; E1-E6 were judged instead); it blocks nothing and is not a yes
- unverified: PRD-CRAFT-4 (not-judged: bound paradigm is not stated in the lane view; the diff is configuration and tests, with no domain unit); it blocks nothing and is not a yes
- unverified: PRD-CRAFT-6 (not-judged: the whole-oracle green run is not in evidence; the recorded full run predates fix 289fda7ec; only the focused file was run by the reviewer); it blocks nothing and is not a yes
- unverified: PRD-CRAFT-9 (not-judged: not applicable: the work did not close rejected); it blocks nothing and is not a yes
- unverified: PRD-ITEM (not-judged: per-Request items from the producer handoff are not in the lane view); it blocks nothing and is not a yes
- unverified: CODE-D13 (not-judged: the diff does not touch a stable local invariant of the constructor kind; not applicable); it blocks nothing and is not a yes
- unverified: CODE-M2 (not-judged: dead-code sweep of the whole frontend was not run; the changed files were read and no dead branch was seen); it blocks nothing and is not a yes
- unverified: EVID-1 (not-judged: the full pnpm test of the candidate is not in evidence; the recorded full run predates fix 289fda7ec; only focused runs were reproduced); it blocks nothing and is not a yes
- unverified: EVID-3 (not-judged: the claimed full population of files and tests was not reconciled to raw evidence); it blocks nothing and is not a yes
- unverified: EVID-6 (not-judged: the search for home paths, the account name and private names in the added lines was not run); it blocks nothing and is not a yes
- unverified: EVID-7 (not-judged: no generated file of the candidate was regenerated and compared; src/generated is gitignored); it blocks nothing and is not a yes
- unverified: EVID-9 (not-judged: commit type versus paths was not checked against the commit message of the candidate); it blocks nothing and is not a yes
- unverified: EVID-12 (not-judged: the handoff guarantee-to-support mapping is not in the lane view); it blocks nothing and is not a yes

- handoff claims: 2 of 3 checked sentences are not backed by the diff and are left out of the summary
## 1. oracle: Frame the work and write the oracle (revision 1)

- **request**:
  - docs/feature/story-7036-modules-through-their-index/nwexpress/REQUEST.md
- **promises**:
  - P1: a production file that imports a module past its index.ts fails the check, which names both files (page, other module, file in src, type-only, testing.ts)
  - P2: a module or a page that imports the index.ts of a module is not reported
  - P3: a module the configuration does not mention is covered
  - P4: a file in a new top-level folder of src, or directly in src/modules, fails the check by name
  - P5: only ApiServiceContext.ts may name a module API port by its file, and no other inner file
  - P6: a test or kit outside a module may use index.ts, testing.ts and the API port file only; a module own test may use anything; today deeper imports are a list compared in both directions
- **sentence_map**:
  - S1 => not-testable: heading, context or process instruction, no behaviour of the check
  - S2 => P1
  - S3 => not-testable: heading, context or process instruction, no behaviour of the check
  - S4 => P1,P6
  - S5 => not-testable: heading, context or process instruction, no behaviour of the check
  - S6 => not-testable: heading, context or process instruction, no behaviour of the check
  - S7 => not-testable: heading, context or process instruction, no behaviour of the check
  - S8 => not-testable: heading, context or process instruction, no behaviour of the check
  - S9 => not-testable: heading, context or process instruction, no behaviour of the check
  - S10 => not-testable: heading, context or process instruction, no behaviour of the check
  - S11 => not-testable: heading, context or process instruction, no behaviour of the check
  - S12 => not-testable: heading, context or process instruction, no behaviour of the check
  - S13 => not-testable: heading, context or process instruction, no behaviour of the check
  - S14 => P1,P6
  - S15 => not-testable: heading, context or process instruction, no behaviour of the check
  - S16 => not-testable: heading, context or process instruction, no behaviour of the check
  - S17 => P1,P3,P4
  - S18 => P4
  - S19 => P4
  - S20 => P4
  - S21 => not-testable: heading, context or process instruction, no behaviour of the check
  - S22 => P6
  - S23 => P6
  - S24 => not-testable: heading, context or process instruction, no behaviour of the check
  - S25 => P5,P6
  - S26 => not-testable: heading, context or process instruction, no behaviour of the check
  - S27 => not-testable: heading, context or process instruction, no behaviour of the check
  - S28 => not-testable: heading, context or process instruction, no behaviour of the check
  - S29 => not-testable: heading, context or process instruction, no behaviour of the check
  - S30 => not-testable: heading, context or process instruction, no behaviour of the check
  - S31 => not-testable: heading, context or process instruction, no behaviour of the check
  - S32 => not-testable: heading, context or process instruction, no behaviour of the check
  - S33 => P6
  - S34 => P5,P6
  - S35 => not-testable: heading, context or process instruction, no behaviour of the check
  - S36 => not-testable: heading, context or process instruction, no behaviour of the check
  - S37 => not-testable: heading, context or process instruction, no behaviour of the check
  - S38 => not-testable: heading, context or process instruction, no behaviour of the check
  - S39 => not-testable: heading, context or process instruction, no behaviour of the check
  - S40 => not-testable: heading, context or process instruction, no behaviour of the check
  - S41 => not-testable: heading, context or process instruction, no behaviour of the check
  - S42 => not-testable: heading, context or process instruction, no behaviour of the check
  - S43 => not-testable: heading, context or process instruction, no behaviour of the check
  - S44 => not-testable: heading, context or process instruction, no behaviour of the check
  - S45 => not-testable: heading, context or process instruction, no behaviour of the check
  - S46 => not-testable: heading, context or process instruction, no behaviour of the check
  - S47 => not-testable: heading, context or process instruction, no behaviour of the check
  - S48 => not-testable: heading, context or process instruction, no behaviour of the check
  - S49 => not-testable: heading, context or process instruction, no behaviour of the check
  - S50 => not-testable: heading, context or process instruction, no behaviour of the check
  - S51 => not-testable: heading, context or process instruction, no behaviour of the check
  - S52 => not-testable: heading, context or process instruction, no behaviour of the check
  - S53 => not-testable: heading, context or process instruction, no behaviour of the check
  - S54 => not-testable: heading, context or process instruction, no behaviour of the check
  - S55 => not-testable: heading, context or process instruction, no behaviour of the check
  - S56 => not-testable: heading, context or process instruction, no behaviour of the check
  - S57 => not-testable: heading, context or process instruction, no behaviour of the check
  - S58 => not-testable: heading, context or process instruction, no behaviour of the check
  - S59 => not-testable: heading, context or process instruction, no behaviour of the check
  - S60 => not-testable: heading, context or process instruction, no behaviour of the check
  - S61 => not-testable: heading, context or process instruction, no behaviour of the check
  - S62 => not-testable: heading, context or process instruction, no behaviour of the check
  - S63 => not-testable: heading, context or process instruction, no behaviour of the check
  - S64 => not-testable: heading, context or process instruction, no behaviour of the check
  - S65 => not-testable: heading, context or process instruction, no behaviour of the check
  - S66 => not-testable: heading, context or process instruction, no behaviour of the check
  - S67 => not-testable: heading, context or process instruction, no behaviour of the check
  - S68 => not-testable: heading, context or process instruction, no behaviour of the check
  - S69 => not-testable: heading, context or process instruction, no behaviour of the check
  - S70 => not-testable: heading, context or process instruction, no behaviour of the check
  - S71 => not-testable: heading, context or process instruction, no behaviour of the check
  - S72 => not-testable: heading, context or process instruction, no behaviour of the check
  - S73 => P1
  - S74 => not-testable: heading, context or process instruction, no behaviour of the check
  - S75 => P1
  - S76 => P1
  - S77 => not-testable: heading, context or process instruction, no behaviour of the check
  - S78 => P2
  - S79 => not-testable: heading, context or process instruction, no behaviour of the check
  - S80 => P3
  - S81 => not-testable: heading, context or process instruction, no behaviour of the check
  - S82 => P4
  - S83 => not-testable: heading, context or process instruction, no behaviour of the check
  - S84 => P5
  - S85 => P5
  - S86 => P5
  - S87 => not-testable: heading, context or process instruction, no behaviour of the check
  - S88 => P6
  - S89 => P6
  - S90 => P6
  - S91 => P1
  - S92 => not-testable: heading, context or process instruction, no behaviour of the check
  - S93 => not-testable: red cannot show it on the base commit; the existing sixteen-leaks test on the real code turns red for the four other imports after the configuration change and before the fix
  - S94 => P6
  - S95 => P6
  - S96 => not-testable: heading, context or process instruction, no behaviour of the check
  - S97 => not-testable: preservation, the existing layer tests pass before and after
  - S98 => not-testable: heading, context or process instruction, no behaviour of the check
  - S99 => not-testable: observed by running pnpm build and reading its output
  - S100 => not-testable: base numbers, compared by hand with the build output
  - S101 => not-testable: heading, context or process instruction, no behaviour of the check
  - S102 => not-testable: observed by one full pnpm test run
  - S103 => not-testable: heading, context or process instruction, no behaviour of the check
  - S104 => not-testable: heading, context or process instruction, no behaviour of the check
  - S105 => not-testable: heading, context or process instruction, no behaviour of the check
  - S106 => not-testable: heading, context or process instruction, no behaviour of the check
- **scenarios**:
  - SC1 | P1 | GIVEN a fixture with module "billing" and imports from "src/pages/Page.tsx", module "shipping", "src/App.tsx", a type import, a nested index.ts and testing.ts | WHEN findLeaks runs on it | THEN exactly 6 entries naming both files
  - SC2 | P2 | GIVEN a module and a page that import "src/modules/billing/index.ts" | WHEN findLeaks runs | THEN none of those 2 imports is listed
  - SC3 | P3 | GIVEN the module name "billing", absent from ".fallowrc.json" | WHEN findLeaks runs | THEN its inner imports are listed, 6 entries
  - SC4 | P4 | GIVEN "src/workers/sync.ts", "src/modules/loose.ts", "public/serviceWorker.js" and "tooling.config.ts" | WHEN findLeaks runs | THEN exactly ["src/modules/loose.ts","src/workers/sync.ts"]
  - SC5 | P5 | GIVEN ApiServiceContext.ts importing "BillingApi.ts", "inner.ts" and "nested/NestedApi.ts", and "Other.ts" importing "BillingApi.ts" | WHEN findLeaks runs | THEN exactly 3 entries, the direct port import is not one
  - SC6 | P6 | GIVEN a page test, a kit in src/tests, a hook test and a module own test that import "inner.ts", and a page test using "index.ts", "testing.ts" and "BillingApi.ts" | WHEN findDeepTestImports runs | THEN exactly 3 entries, the three entries and the own test are absent
- **conflicts**:
  - S1 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S2 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S3 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S4 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S5 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S6 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S7 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S8 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S9 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S10 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S11 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S12 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S13 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S14 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S15 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S16 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S17 | CONFLICT | a layer allow list names no zone for files directly in src, so naming them as a zone would newly refuse a layer file that imports one | Keep that import allowed, as ADR-269 says each layer allows every zone except the named ones?
  - S18 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S19 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S20 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S21 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S22 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S23 | CONFLICT | a layer rule reports a hook, component, model or utility test import in place of the module entry it passes, with no internal_file reason | May the run that includes tests drop the layer rules from its copy of the configuration?
  - S24 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S25 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S26 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S27 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S28 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S29 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S30 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S31 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S32 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S33 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S34 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S35 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S36 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S37 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S38 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S39 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S40 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S41 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S42 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S43 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S44 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S45 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S46 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S47 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S48 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S49 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S50 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S51 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S52 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S53 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S54 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S55 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S56 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S57 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S58 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S59 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S60 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S61 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S62 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S63 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S64 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S65 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S66 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S67 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S68 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S69 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S70 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S71 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S72 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S73 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S74 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S75 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S76 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S77 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S78 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S79 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S80 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S81 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S82 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S83 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S84 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S85 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S86 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S87 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S88 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S89 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S90 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S91 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S92 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S93 | CONFLICT | D3 makes the exception a rule so that a new module needs no new entry, while pinning exactly two pairs would need one | Should the two pairs be observed once and not pinned by a test?
  - S94 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S95 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S96 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S97 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S98 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S99 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S100 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S101 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S102 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S103 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S104 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S105 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
  - S106 | NONE | compared with .fallowrc.json, the enforcement test, ADR-269 and the module imports; nothing there contradicts it
- **decisions**:
  - S17: the layer allow lists gain the zone for files directly in src, so no layer import that was allowed before becomes a leak
  - S23: the copy of the configuration for the test run has an empty rules list as well as the longer publicFiles, so a layer rule cannot hide a deep test import; owner absent, decided by the executor
  - S93: no test pins the two ApiServiceContext pairs; the rule allows that shape and the pairs are observed once by a recorded probe; owner absent, decided by the executor
  - DEC1: the RED command changes into the real checkout, because the request forbids running frontend tests in a copy of the tree and the clone has no node_modules; the checkout then held the base commit plus the test file only
- **mapping**:
  - P1 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - P2 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - P3 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - P4 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
  - P5 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
  - P6 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
  - P6 => src/layerBoundaries.enforcement.test.ts::the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
- **covers_scenarios**:
  - SC1 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - SC2 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - SC3 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - SC4 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
  - SC5 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
  - SC6 => src/layerBoundaries.enforcement.test.ts::the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything
- **interfaces**:
  - I1: pnpm test src/layerBoundaries.enforcement.test.ts, the check over a project root
- **matrix**:
  - I1.empty => n/a: a project with no import past an entry reports nothing, already held by the listed-leak tests
  - I1.unknown => a finding with neither both ends nor a path => the reader throws and the test fails
  - I1.malformed => n/a: a report that is not JSON or has no list already fails, existing guard unchanged
  - I1.dependency-gone => the checker cannot start or exits with another status => the test fails, existing test covers status 2
  - I1.repeated => n/a: one entry per file pair, existing test covers repeated imports
  - I1.concurrent => n/a: each run reads the tree and writes only its own temporary folder
  - I1.crash => n/a: a killed run has no status 0 or 1 and fails the test through the existing guard
- **laws**:
  - LAW0 | none: the behaviour is the configuration of a third-party checker over a few named importer kinds; each run starts a process, so a generated domain does not fit the budget and examples are used
- **messages**:
  - MSG0 | none: the test prints the existing drift message naming each leak; no test pins its wording
- **tests**:
  - Lighthouse.Frontend/src/layerBoundaries.enforcement.test.ts
- **red**: `sh -c 'cd /storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend && pnpm test src/layerBoundaries.enforcement.test.ts --reporter=default --reporter=junit --outputFile.junit="$OLDPWD/.scratch/red.xml"'` exited 1 in 6.873s
  - failing on the pre-feature tree (5): the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index, the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules, the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else, the frontend layers > a module used past its index.ts > lets a test use the index, testing.ts and the API port, and its own module's tests anything, the frontend layers > today's leaks > lets tests and kits reach past a module's entries only in the listed places, and in all of them
  - tests (read from the run): 0 errors, 5 failures, 22 passed, 0 skipped, 27 tests in 3.23s
  - slowest: 0.15s call the frontend layers > a module used past its index.ts > is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index
  - slowest: 0.15s call the frontend layers > each remaining layer rule is in force > refuses a utility reaching into a module, naming both ends
  - slowest: 0.15s call the frontend layers > each remaining layer rule is in force > refuses a utility reaching into a service, naming both ends
  - slowest: 0.15s call the frontend layers > a component reaching into a page > is refused as a new leak even in a file nothing imports
  - slowest: 0.15s call the frontend layers > a component reaching into a page > is refused as a new leak, naming the component and the page
  - slowest: 0.15s call the frontend layers > a module used past its index.ts > lets the file that creates the API ports name a module's port, and nothing else
  - slowest: 0.15s call the frontend layers > each remaining layer rule is in force > refuses a model reaching into a module, naming both ends
  - slowest: 0.15s call the frontend layers > each remaining layer rule is in force > refuses a model reaching into a page, naming both ends
  - slowest: 0.15s call the frontend layers > directions the layers allow > report nothing for a component using a hook
  - slowest: 0.15s call the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
  ```text
   ❯ src/layerBoundaries.enforcement.test.ts:686:38
      684|    });
      685|
      686|    expect(findDeepTestImports(root)).toEqual(entries(refused));
         |                                      ^
      687|   });
      688|  });

  ⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯[4/5]⎯

   FAIL  |default| src/layerBoundaries.enforcement.test.ts > the frontend layers > a file no layer holds > is refused by name, in a new folder of src and directly in src/modules
  AssertionError: expected [] to deeply equal [ 'src/modules/loose.ts', …(1) ]

  - Expected
  + Received

  - [
  -   "src/modules/loose.ts",
  -   "src/workers/sync.ts",
  - ]
  + []

   ❯ src/layerBoundaries.enforcement.test.ts:700:28
      698|    });
      699|
      700|    expect(findLeaks(root)).toEqual([
         |                            ^
      701|     "src/modules/loose.ts",
      702|     "src/workers/sync.ts",

  ⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯⎯[5/5]⎯


   Test Files  1 failed (1)
        Tests  5 failed | 22 passed (27)
     Start at  17:33:40
     Duration  4.39s (tests 90%, environment 7%, setup 2%)

  JUNIT report written to /storage/repos/Lighthouse/.git/worktrees/bubbly-sleeping-curry/nwdes/nwexpress/story-7036-modules-through-their-index/red-tree/.scratch/red.xml
  [ELIFECYCLE] Test failed. See above for more details.
  ```
- **results**:
  - .scratch/red.xml

## 2. craft: Craft the change (revision 1)

- **green**: `pnpm --dir Lighthouse.Frontend test src/layerBoundaries.enforcement.test.ts src/modules/flow-metrics/chartReads.enforcement.test.ts src/modules/reports/unit/print/reportPrint.enforcement.test.ts --reporter=default --reporter=junit --outputFile.junit=/storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/.scratch/green.xml` exited 0 in 6.911s
  - tests (read from the run): 0 errors, 0 failures, 51 passed, 0 skipped, 51 tests in 3.79s
  - slowest: 0.15s call the frontend layers > each remaining layer rule is in force > refuses a model reaching into a module, naming both ends
  - slowest: 0.15s call the frontend layers > each remaining layer rule is in force > refuses a model reaching into a page, naming both ends
  - slowest: 0.15s call the frontend layers > a component reaching into a page > is refused as a new leak even in a file nothing imports
  - slowest: 0.15s call the frontend layers > a listed leak that has been fixed > is refused as stale until its entry is deleted, naming the entry
  - slowest: 0.14s call the frontend layers > each remaining layer rule is in force > refuses a utility reaching into a service, naming both ends
  - slowest: 0.14s call the frontend layers > each remaining layer rule is in force > refuses a hook reaching into a component, naming both ends
  - slowest: 0.14s call the frontend layers > directions the layers allow > report nothing for a component using a hook
  - slowest: 0.14s call the frontend layers > each remaining layer rule is in force > refuses a service reaching into a hook, naming both ends
  - slowest: 0.14s call the frontend layers > each remaining layer rule is in force > refuses a hook reaching into a module, naming both ends
  - slowest: 0.14s call the frontend layers > each remaining layer rule is in force > refuses a utility reaching into a module, naming both ends
  ```text
  $ pnpm generate && cross-env TZ=Europe/Zurich vitest run src/layerBoundaries.enforcement.test.ts src/modules/flow-metrics/chartReads.enforcement.test.ts src/modules/reports/unit/print/reportPrint.enforcement.test.ts --reporter=default --reporter=junit --outputFile.junit=/storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/.scratch/green.xml
  $ graphql-codegen --config codegen.ts
  ❯ Parse Configuration
  ✔ Parse Configuration
  ❯ Generate outputs
  ❯ Generate to src/generated/
  ❯ Load GraphQL schemas
  ✔ Load GraphQL schemas
  ❯ Load GraphQL documents
  ✔ Load GraphQL documents
  ❯ Generate
  ✔ Generate
  ✔ Generate to src/generated/
  ✔ Generate outputs

   RUN  v5.1.2 /storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend

   ✓ |default| src/modules/reports/unit/print/reportPrint.enforcement.test.ts (20 tests) 762ms
  stderr | src/modules/flow-metrics/chartReads.enforcement.test.ts
  Error starting SignalR connection: Error: Cannot resolve '/api/updateNotificationHub'.
      at HttpConnection._resolveUrl (/storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend/node_modules/.pnpm/@microsoft+signalr@11.0.0/node_modules/@microsoft/signalr/dist/cjs/HttpConnection.js:551:19)
      at new HttpConnection (/storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend/node_modules/.pnpm/@microsoft+signalr@11.0.0/node_modules/@microsoft/signalr/dist/cjs/HttpConnection.js:28:29)
      at HubConnectionBuilder.build (/storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend/node_modules/.pnpm/@microsoft+signalr@11.0.0/node_modules/@microsoft/signalr/dist/cjs/HubConnectionBuilder.js:148:28)
      at UpdateSubscriptionService.connect (/storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend/src/services/UpdateSubscriptionService.ts:131:7)

   ✓ |default| src/modules/flow-metrics/chartReads.enforcement.test.ts (4 tests) 11ms
   ✓ |default| src/layerBoundaries.enforcement.test.ts (27 tests) 3676ms

   Test Files  3 passed (3)
        Tests  51 passed (51)
     Start at  17:49:14
     Duration  4.24s (tests 49%, import 21%, transform 14%, environment 13%, setup 3%)

  JUNIT report written to /storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/.scratch/green.xml
  ```
- **results**:
  - .scratch/green.xml
- **scorecard**: `sh -c 'cd Lighthouse.Frontend && /storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend/node_modules/.bin/biome check src'` exited 0 in 11.026s
  ```text
  /storage/repos/Lighthouse/.claude/worktrees/bubbly-sleeping-curry/Lighthouse.Frontend/biome.json:2:13 deserialize ━━━━━━━━━━

    i The configuration schema version does not match the CLI version 2.6.12

      1 │ {
    > 2 │ 	"$schema": "https://biomejs.dev/schemas/2.6.11/schema.json",
        │ 	           ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
      3 │ 	"plugins": [
      4 │ 		"./biome-plugins/iterator-callbacks.grit",

    i   Expected:                     2.6.12
        Found:                        2.6.11


    i Run the command biome migrate to migrate the configuration file.


  Checked 2186 files in 10s. No fixes applied.
  ```
- **typesafe**: refused: the request says Jev consent is unauthorized for this run and ~/.nwave/config.json sets jev unauthorized

## 3. selfreview: Self-review (revision 1)


## 4. handoff: Hand off (revision 1)

- **summary** (sentences the diff backs):
  - Checked by the enforcement test with deliberate breaks, pnpm test --changed and pnpm build.
- **not_verified**:
  - CI and Windows paths
  - the changed screens in a browser; only build and tests ran
  - a full pnpm test on the final candidate
  - imports of JSON samples, which Fallow does not report
  - types by the scorecard, which ran Biome only; pnpm build checked types
  - test folders other than src/tests, of which none exists today
- **pre-review receipt** (run by the tool when this record was written):
  - candidate: commit f92aa5e65b075b1f8518a37ac7e12c2800637333
  - no checks declared
