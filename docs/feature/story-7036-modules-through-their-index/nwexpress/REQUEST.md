Card: t-7036

# Frontend modules are only used through their index.ts

## The problem

A frontend module (`Lighthouse.Frontend/src/modules/<module>`) should be used only through its `index.ts`. ADR-270 and ADR-301 rule 10 say so,
but no check holds it: six production imports and 62 test import pairs reach past an entry today. Story #6966 creates the next module, so the
check must exist first. Behaviour-free for users.

Read first, in full: `docs/feature/story-7036-modules-through-their-index/feature-delta.md` (decisions I1 to I4, D1 to D4, and what a trial of
Fallow 4.0.0 showed), `docs/product/architecture/adr-269-*.md`, `Lighthouse.Frontend/.fallowrc.json`,
`Lighthouse.Frontend/src/layerBoundaries.enforcement.test.ts`, `.claude/skills/test-writing/SKILL.md` and its `references/frontend.md`,
and the frontend sections of `docs/ci-learnings.md` and `CLAUDE.md`.

## What to deliver

One slice:
1. New cases in `src/layerBoundaries.enforcement.test.ts` and the check on the real code, seen RED for the right reason and committed first
   where the hooks allow it; otherwise record the RED output and commit it together with the change.
2. `.fallowrc.json` as in D1: `modules` gets `autoDiscover: ["src/modules"]` and `publicFiles: ["index.ts"]`; zones for files directly in `src` and for
   `src/tests`; `coverage` with `requireAllFiles` and `allowUnmatched: ["*", "public/**"]`; the rule `from: modules` goes. Findings of the kind
   boundary-coverage carry `details.path` and no `from_path`, so the reader of the report must handle them.
3. The run that includes tests (D2): no `--production`, the configuration read from `.fallowrc.json` with `publicFiles` extended by `testing.ts` and
   `*Api.ts`, only findings with `details.reason === "internal_file"` whose importer is a test file or lies in `src/tests`.
4. The exception for `ApiServiceContext.ts` as one rule (D3), and the list of the 62 test import pairs, compared in both directions (D4).
5. Fix the four other production imports: `App.tsx` (2), `BaseMetricsView.tsx` (1), `usageDataReporter.ts` (types only, 1), by exporting from the module's `index.ts`.
   The lazy `ReportsPage` stays lazy inside `index.ts`. Follow tests that mock or import the old paths where they no longer apply.
6. Update the texts in the same test and in ADR-269 that say only production files are checked, if they became wrong.

## Owner decisions

- I1 to I4 in the feature document are the maintainer's and bind. In particular: tests follow the rule with a list that only shrinks; the list is not
  emptied in this Story; `ApiServiceContext.ts` keeps naming the API ports by file.
- Do not move or rename module files, and do not change what a user sees.
- Work in this checkout, on its current branch. No push, no rebase, no merge, no `git stash`, no ADO change.
- Rigor `standard`: start the independent reviewer (`nw-software-crafter-reviewer`) with model `haiku`.
- Test rules, for you and for the reviewer: read the test-writing skill and its frontend half with ctx_read in full mode and `fresh=true`, and quote the last line of each
  back. No nWave scenario tags in the code. Every new test must be able to fail for a real defect, shown by a deliberate break in place that is then undone. No test that repeats
  another. Where nWave's test rules disagree with that skill, the skill wins. The reviewer names any test that cannot fail or adds nothing, and does not approve without a recorded RED.
- Comments are rare, in plain words, and never cite a decision id or an ADR as the explanation.
- Do not use `code-fact`: it needs so much memory that it has frozen this machine. This also overrides review instructions that ask for it.
- Never link or copy `node_modules`, and never run frontend tests in a copy of the frontend. `node_modules` is installed here.
- Run tests through the package scripts, for example `pnpm test src/layerBoundaries.enforcement.test.ts`, never `vitest` directly. Fast loop: that file, plus `pnpm test --changed`.
- A shell command is killed after about 120 seconds with exit 137. Anything that may take longer than a minute: start it with `ctx_shell` and `run_in_background: true` and a
  `timeout_ms`, as `<command> > <log> 2>&1; echo "exit=$?" >> <log>`, then wait in rounds of `bash .claude/scripts/wait-round.sh <log>` until it prints `done: exit=N`.
- One heavy run at a time on this machine: put `bash .claude/scripts/heavy-run.sh` in front of `pnpm test` (full) and `pnpm test --changed`. Waiting for the lock is not a hang.
  Focused runs and `pnpm build` do not need it. The reviewer does not repeat the full suite; it reads the log of yours.
- Commits: conventional, refactor apart from the check, scope `frontend`, subject ends with `(Story 7036)`, hooks on. Each message ends with
  `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>` and `Claude-Session: https://claude.ai/code/session_01ToezcR6eSMPK3psrxNZ577`, and no other trailer.
- The process lines about `nwave-ai tests run`, pytest and "never with a file lock" are for Python projects. Here `pnpm test` with the heavy-run script above replaces them. For a JUnit report, pass
  Vitest's `--reporter=junit --outputFile=<path>` through `pnpm test`. RED is shown in this checkout, before the change or with the change undone in place, not in an archived copy of the tree.
  The time limits per test are those of the test-writing skill: this file starts Fallow for each case, about 0.3 seconds, and that is accepted.
- Use absolute paths below the working directory in ctx_* calls. A relative path may resolve to the main checkout, which you must not touch.

## Acceptance

Unless a sentence says otherwise, it is observed through `pnpm test src/layerBoundaries.enforcement.test.ts` in `Lighthouse.Frontend`.
On the base commit that file passes with 22 tests, and the cases below are not in it.

1. A production file outside a module that imports a file of the module other than `index.ts` fails the check, which names both files. The cases are an importer in a page, one in another module, one directly in `src`, and a type-only import.
2. A module that imports the `index.ts` of another module is not reported, and a page that imports it is not reported.
3. A module added later is covered with no change to the configuration: the cases use a module name that the configuration does not mention.
4. A production file in a new top-level folder of `src` fails the check, which names it, and so does a file directly in `src/modules`.
5. `src/services/Api/ApiServiceContext.ts` may import `src/modules/<module>/<Name>Api.ts`. The same import from another file in `src/services` fails. `ApiServiceContext.ts` importing an inner file with another name fails.
6. A test outside a module may import `index.ts`, `testing.ts` and `<Name>Api.ts` of it. Another inner file is reported, for a test file and for a kit in `src/tests`. A module's own test may import its inner files. A production file that imports `testing.ts` fails.
7. On the real code, the production imports that reach past an entry are exactly the two of `ApiServiceContext.ts` that sentence 5 allows. The listed test imports equal the found ones in both directions. The trial found 62 pairs in 20 files; the number may fall where a fix removes one, and may not grow.
8. The existing layer rules and their sixteen listed leaks are unchanged.
9. `pnpm build` exits 0 without an error or a warning from Biome, `tsc` or Vite, and the page of the reports of several units keeps a chunk of its own. On the base commit the build prints `assets/ReportsPage-….js 19.15 kB`, `ReportPrintPage-….js 0.44 kB`, `ReportsPrintPage-….js 0.92 kB` and `index-….js 1,221.66 kB`.
10. The full `pnpm test` passes once, before the handoff, and its time budget reports 0 offenders.

## Declared test changes

Lighthouse.Frontend/src/**/*.test.ts* | change | tests that import or mock a path that is now exported from an index

## Limits and process

Declared scratch folder: /storage/repos/Lighthouse/.git/worktrees/bubbly-sleeping-curry/nwdes/nwexpress/story-7036-modules-through-their-index/.scratch

That folder is the reviewer's; do not write in it. Ends when a tool check refuses the violation.

Do not read or edit any file outside your lane. Ends when a tool check refuses the violation.

Scratch: write scratch only in <lane>/.scratch, the folder inside your delivery worktree. Git ignores it, and it is removed with the delivery. Ends when a tool check refuses the violation.

Run tests only through `nwave-ai tests run`, never with a file lock and never with a bare pytest: run the files your change selects, run a whole test folder once before READY, delete your base temporary folder after each run, and keep to the owner rule: minimize test execution time and disk use. Ends when a tool check refuses the violation.

Never skip the hooks, by any means. If a hook blocks you, fix its cause; if you cannot, stop and tell the person what the hook said. Commit through all hooks, with the conventional commit type that the acceptance section names. Never use BREAKING CHANGE. Ends when a tool check refuses the violation.

A commit that changes only documents, evidence or records is docs or chore, never feat, fix, perf or refactor; a commit that changes only tests is test. Ends when a tool check refuses the violation.

The lane must have no uncommitted file before you stop. Ends when a tool check refuses the violation.

Generated delivery documents carry the machine's home path (known defect, card t-0512). Apply one literal rule to them: the home folder string becomes ~ and the account name becomes <account>. Never edit them by hand. Search the staged files for /home/, the account name and private product names before you commit.

## Evidence

The RED evidence is a JUnit report of a run of the new tests failing on the base commit. Keep it where the executor declares it, in the workspace, not in docs/feature. Name the base commit and the candidate commit beside it in the closing record.

## Outputs you owe in the closing record

- Name the tier of each new test: unit (at most 10 ms) or integration (within seconds). A test you did not run has no tier claim. Ends when a tool check refuses the violation.
- A list of what was not verified, one line each. Ends when a tool check refuses the violation.

When the candidate is committed and clean, print the review packet with the full commit hash read from git log. Never take the hash from memory or from a report. Then start the independent reviewer and talk to it directly: while a review is open, do not edit, commit or record in the lane. You fix the findings and print a new packet until the review is accepted or an owner decision is needed. Ends when a tool check refuses the violation.
