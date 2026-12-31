---
description: Run feature-scoped mutation testing for Lighthouse on either stack (Stryker.NET for the backend, StrykerJS for the frontend), interpret the score, and record the run under docs/feature/<feature>/mutation/.
allowed-tools: Bash, Read, Edit, Write, Glob, Grep
---

# /mutation-testing — prove the tests would catch the bug

Mutation testing is the `per-feature` gate in `CLAUDE.md`: after a feature or bug fix is delivered,
before finalization. **Minimum kill rate: 80 % on each module you touched**, on both stacks, so that a
strong module cannot hide a weak one. A stack with no changed files does not need a run — say so explicitly rather than skipping silently.

The point is not the number. The point is the **survivor list**: every survivor is a mutation of
production code that no test noticed. Triage each one; either write the test, or record why the
survivor is acceptable.

## Fixed context (do NOT ask)

- Backend runs from `Lighthouse.Backend/Lighthouse.Backend.Tests/`, frontend from `Lighthouse.Frontend/`.
- Configs are **committed** under `docs/feature/<feature>/mutation/`, named `stryker.<id>.backend.json`
  and `stryker.<id>.frontend.json` where `<id>` is the ADO work item (e.g. `5611`, `5621`).
- Results are written to `docs/feature/<feature>/mutation/results.md`.
- Reference pair to copy from: `docs/feature/servicenow-multi-table-work-item-types/mutation/`.

---

## Before you start

0. **Run the config check first, every backend run, kill rounds included:**
   `python3 .claude/scripts/check-stryker-config.py <stryker.<id>.backend.json>`. It refuses a filter that
   selects an acceptance, integration, host or container suite, or no filter at all. Do not start Stryker
   until it says `OK`. A host that dispatches a mutation agent reads that output before the run goes on.
   This is not optional advice: Epic 6455 A2 lost 28 minutes to an initial test run over
   `Tests.Acceptance.OneStructure` while this file already said to leave acceptance suites out.
   **Every frontend run has its own check**, kill rounds included, with the commit the slice started from:
   `python3 .claude/scripts/check-stryker-frontend-config.py <stryker.<id>.frontend.json> --base <commit>`. It
   refuses a Vitest `include` list that misses a test file changed since that commit, or one beside a mutated
   file. A missing file never runs, and what it proves counts as "no coverage" against the score, which the
   progress line hides: Story 6999's first run showed 44 % because of it. Name a file that really does not belong
   with `--leave-out <file>`, and say why in `results.md`.
1. **Nothing else may touch the build output.** Stryker builds the solution and reruns the suite
   hundreds of times. Running `dotnet test`, `dotnet build` or a second Stryker against the same
   `bin/` **crashes the test host** mid-run (`The active test run was aborted. Reason: Test host
   process crashed`) and the failures look like real test failures. Finish one, then start the other.
2. **The tree must be green first.** A red suite makes every mutant "killed" for the wrong reason.
3. Before the **first** backend run of a feature, `rm -rf StrykerOutput` so you cannot misread a
   previous run's report. Between kill rounds, keep it and read the newest timestamped folder.

---

## Backend — Stryker.NET

Run **from `Lighthouse.Backend/Lighthouse.Backend.Tests/`**:

```bash
dotnet stryker --config-file ../../docs/feature/<feature>/mutation/stryker.<id>.backend.json
```

### Config shape

```json
{
  "stryker-config": {
    "project": "Lighthouse.Backend.csproj",
    "solution": "../Lighthouse.sln",
    "test-projects": ["Lighthouse.Backend.Tests.csproj"],
    "mutate": [
      "**/Modules/TrackerIntegration/Adapters/Connectors/ServiceNow/ServiceNowStateSpanMapper.cs"
    ],
    "thresholds": { "high": 80, "low": 70, "break": 0 },
    "coverage-analysis": "perTest",
    "test-case-filter": "(FullyQualifiedName~ServiceNow)&FullyQualifiedName!~IntegrationTest",
    "reporters": ["progress", "json", "cleartext"],
    "concurrency": 4,
    "additional-timeout": 30000,
    "verbosity": "info"
  }
}
```

- **`mutate` takes whole-file globs, one entry per changed file.** Stryker.NET **ignores line ranges**
  (`file.cs:20-40`, `{20..40}`) — they silently widen to the whole file. Only the frontend supports
  ranges. Consequence: if you changed 27 lines of a 1100-line file, mutating it buries your change's
  score under untouched code. Either accept that and report per-file, or exclude the file and say in
  `results.md` that you did, and why the change is covered another way.
- **When an old file drags the whole-file score, score the changed lines from the report too.** Each mutant in
  `StrykerOutput/<timestamp>/reports/mutation-report.json` carries `location.start.line`; keep those on the lines
  `git diff -U0 <slice base> HEAD -- <file>` adds (`@@ ... +start,count @@`) and report that score beside the
  whole-file one. Epic 6455 E S1: 77.91 % over 17 whole files, 93.33 % on the 45 mutants of the slice's own lines,
  with a start-up migrator (8 changed lines of 191, 38 unkilled mutants in older failure paths) making the difference.
- **One backend run per module the change touched**, with that module's own test classes in the filter. Mutate the changed
  files only, never the whole module. A module with one or two changed files may join another run; its score is still
  reported apart. Changed files outside `Modules/` form a run of their own or join the module they serve. This keeps the
  test set small: under `perTestInIsolation` the cost grows with the number of tests, and a feature-wide run over 44 files
  and about 1,400 tests was heading for an hour in coverage capture alone. Split a module's run again beyond about 15 files.
  Prefer mutating per slice (AFK `refactor-review-mutation`) so the scope never gets that big. The frontend is split the
  same way when a change touches several folders of `src/modules`.
- **Give survivors a second look with wider tests.** Part of a module is proven by tests outside its own test folder, for
  example a shared acceptance class. Before you write a test, run the surviving files again with the classes that reach
  them from outside added to the filter (no host or container class). A mutant only those tests kill is not a gap and
  counts as killed. List it in `results.md` all the same: it says that the module lacks a test of its own.
- **`coverage-analysis`: `perTest` by default, `perTestInIsolation` as the fallback.** `perTest` records
  coverage in one test host; `perTestInIsolation` starts a host per test, so its coverage capture grows with
  the test count. Measured on Story 6849 (12 files, about 585 tests, the same class filter): 9 min 15 s with
  `perTestInIsolation` (coverage capture 6 min 48 s) against 2 min 51 s with `perTest` (coverage capture 20 s),
  with the same survivors. A test that leaks static state can blur `perTest`'s coverage map; that shows as a
  survivor or "no coverage" in code a test clearly reaches, never as a false kill. Re-run just that file with
  `perTestInIsolation` before writing a test for it, and say so in `results.md`.
- **`test-case-filter` must cover every changed file's tests**, not just the headline ones. A file
  whose tests are filtered out reports as survivors across the board.
- **Build `test-case-filter` from test class names, never from broad words.** Find the classes that
  cover each changed file (search the test project for the type's name), drop every class that starts a
  web host or a container (`*TestHost`, `*WireContractTest`, scope tests under `Integration/`), and
  list the rest as `FullyQualifiedName~.<ClassName>`. A broad word such as `ApiKey` or `Snapshot` also
  selects host-starting classes outside the folders the tail excludes, and then Stryker stops with
  `Initial test run could not be completed.` and no reason, while plain `dotnet test` with the same
  filter passes (Story 6849: three runs lost before the filter was narrowed to classes).
- **Leave integration and acceptance tests out of the filter by default.** Anything under
  `Tests/API/Integration/` boots the whole app through `TestWebApplicationFactory` on a real SQLite
  file with migrations applied, so a single test costs seconds rather than milliseconds. Under
  `perTestInIsolation`, which starts a fresh test host for every mutant, that turns a few-minute
  run into the better part of an hour. An earlier feature measured 80 minutes with them in against
  3 without, and story 6301's run with two acceptance suites in took about 45 minutes for 236
  mutants. Include a specific acceptance suite only for a good reason, and say
  in `results.md` why: for example, a behaviour that only that suite pins, which no unit test
  reaches. Excluding them makes mutants that only an acceptance test reaches show up as
  survivors. Triage those survivors, and close each with a unit test where one is cheap.
  Typical filter tail: `&FullyQualifiedName!~API.Integration&FullyQualifiedName!~Dogfood`.
- **Do not copy `TestCategory!=Integration` from an old config under `docs/feature/`:** that term now leaves out every test that starts a web host or a container.
- `solution` is relative to the **run directory**, hence `../Lighthouse.sln`.

### Reading the log — the number that matters

Stryker prints a create-count for the whole project before scoping:

```
[INF] 13586 mutants created                 ← whole backend. NOT your scope. Ignore it.
[INF] 13207 total mutants are skipped for the above mentioned reasons
[INF] 365   total mutants will be tested    ← this is your scope. Sanity-check it.
```

If "will be tested" is in the thousands, the `mutate` globs did not match — check the path shape
(they are `**/`-prefixed and relative to the project, not the run directory) before letting it run
for an hour.

Reports land in `StrykerOutput/<timestamp>/reports/` (`mutation-report.html`, `mutation-report.json`).

---

## Frontend — StrykerJS

Run **from `Lighthouse.Frontend/`**:

```bash
pnpm exec stryker run docs/feature/<feature>/mutation/stryker.<id>.frontend.json
```

### Config shape

```json
{
  "packageManager": "pnpm",
  "testRunner": "vitest",
  "plugins": ["@stryker-mutator/vitest-runner"],
  "vitest": { "configFile": "vitest.stryker.mutation.ts" },
  "reporters": ["clear-text", "progress", "json"],
  "coverageAnalysis": "off",
  "concurrency": 2,
  "timeoutMS": 120000,
  "inPlace": true,
  "disableTypeChecks": false,
  "ignorePatterns": ["/dist", "/coverage", "/playwright-report", "/reports", "/src-tauri/target"],
  "mutate": ["src/models/Common/DataRetrievalSchemaDefaults.ts:56-66"],
  "thresholds": { "high": 90, "low": 80, "break": 0 },
  "jsonReporter": { "fileName": "stryker-<id>-frontend.json" },
  "tempDirName": ".stryker-tmp-<id>"
}
```

Frontend-specific traps:

- **The frontend vitest config is gitignored (`**/vitest.stryker*.ts`).** Keep the committed copy beside the Stryker config
  under `docs/feature/<feature>/mutation/` and copy it into `Lighthouse.Frontend/` before the run (Epic 6455 E S2). A kill round
  that adds a spec file must add it to that copy's `include`, or Stryker never runs it.
- **`inPlace: true` mutates your working tree.** StrykerJS restores on a clean exit; a crash or a
  Ctrl-C can leave mutants in `src/`. **Always `git status` after a frontend run** and revert anything
  unexpected before committing.
- **Keep `/src-tauri/target` in `ignorePatterns`.** StrykerJS copies everything not ignored into its sandbox, and
  the Standalone app's Rust build folder can reach tens of gigabytes: Story 6838's first frontend run ran out of
  memory after 3 minutes copying 33 GB of it.
- **Anchor `ignorePatterns` to the root (`/reports`, not `reports`).** An unanchored pattern matches
  case-insensitively at any depth: `reports` silently dropped every `src/**/Reports/` source directory
  ("did not result in any files") in Epic 5878's first run.
- **`disableTypeChecks` must stay `false`.** Left on, Stryker writes `// @ts-nocheck` into every file
  it touches — a previous run put it into 661 files.
- **Vitest needs its own narrowed config.** Stryker reruns the suite per mutant, and sweeping all
  ~282 spec files OOMs the node heap. `vitest.stryker.mutation.ts` copies the normal vitest setup but
  narrows `test.include` to just the specs covering the mutated files. Copy the one at
  `docs/feature/servicenow-multi-table-work-item-types/mutation/vitest.stryker.mutation.ts` and swap
  the `include` list. It carries `// @ts-nocheck` at the top on purpose — it is not a source file.

- **Leave `*.westOfUtc.test.*` files out, and any test that scans `src/`.** The first kind fails Stryker's initial run, because
  only the normal config gives it a clock behind UTC. The second kind (`*.enforcement.test.ts` over the source tree) reads the
  files Stryker has rewritten in place; name it with `--leave-out`.
- **Set `"related": false` under `vitest` when a test loads its subject through a path in a variable.** Stryker by default runs only
  the tests that import a mutated file statically, so such an oracle never runs. Story 7034 S1 showed 35 % and "no coverage"
  on a file that 59 tests cover. Check that every listed test file appears under `testFiles` in the JSON report.
- **Set `onUnhandledError` in the vitest config copy.** A mutant can leave a rejection that nobody handles, and that
  ends the whole run. `docs/feature/story-6925-write-back-on-mapping/mutation/vitest.stryker.mutation.ts` has the form.

`mutate` **does** support line ranges here (`file.ts:56-66`), so scope tightly to the changed lines. In a large file
list one entry per changed range; give only new or small files whole.

---

## Make re-runs cheap — set this up before the first run

Killing survivors means several runs: run, add tests, run again. Without the two settings below every
run re-tests every mutant against every scoped spec, so it never gets faster. Epic 5878 paid for it:
five frontend runs of ~32 min each over 905 mutants, where only the survivors needed re-checking.

- **`"coverageAnalysis": "perTest"`** (frontend; the vitest runner supports it). Stryker first records
  which tests cover which mutant and then runs only those per mutant. `"off"` runs the whole scoped
  suite for each mutant — fine for a few dozen mutants, ruinous for hundreds.
- **Incremental mode.** Frontend: run with `--incremental` and set
  `"incrementalFile": "reports/mutation/stryker-incremental-<id>.json"` (`reports/mutation/` is gitignored — never commit it).
  The next run re-tests only mutants whose code or covering tests changed.
  - **It keeps old results of module-level constants.** When a kill round only adds tests, survivors in a constant (a table of
    words, for example) are reused and still count as survived. Delete that file's entry under `files` in the incremental
    report before the next run (Story 6964: 16 of them, 77.63 % instead of 80 %).
  - **A file taken out of `mutate` still counts**, because the incremental report carries its old results into the new score.
    Delete its entry there too.
- **Leave files out that the change only moved.** Put a moved file in `mutate` only for the lines that changed. Story 6964 S2 started
  with 1,185 mutants, heading for more than an hour, because whole moved files were in.
- **To stop a frontend run, send SIGINT to the process named `stryker`**, not to the shell around it. It then restores the files and
  saves what it has in the incremental report, so the next run goes on from there. Check `git status` all the same.
- **Backend: do NOT use `--with-baseline` / `--since`.** Stryker.NET 5.0 marks it experimental, and
  story 6301 found it useless for a kill round, for two reasons:
  - It re-tests only mutants in *source* files that differ from the committish. A kill round
    changes only tests, so every mutant is dropped as "Removed by since filter" and 0 are tested.
  - In a git worktree it diffs the **main checkout**, not the worktree: the "Changed file" lines
    name paths outside the worktree.

  Make a backend kill round cheap by narrowing instead. Put only the files that still have
  survivors in `mutate`, and only the unit tests that cover them in `test-case-filter`. Record the
  score of the full first run alongside the kill round's per-file figures, never a narrowed run's
  score alone.
- Use a plain first run (no `--incremental` file yet, or `--force`) for the score you record if you
  changed the config between runs; incremental results from a different config are not comparable.
- Stop at the gate. Once every module is ≥ 80 % and the remaining survivors are triaged, record them —
  further rounds are optional and must be asked for, not assumed.

---

## Long runs

Runs take minutes to an hour. Background them **with output redirected to a log file**, not just to a
job handle — background job handles get reaped and you lose the whole run's output:

```bash
dotnet stryker --config-file <cfg> > /tmp/claude-1000/stryker-<id>.log 2>&1
```

then poll with `tail`. Note `setsid` and heredocs into interpreters are blocked by the shell
allowlist; write a script file if you need one.

---

## Triage and recording

For every survivor decide: **write a test**, or **justify it**. Common acceptable survivors are
equivalent mutants (the mutation cannot change observable behaviour), log-message string mutations,
and defensive guards unreachable through the public API. Everything else is a missing test.

Then write `docs/feature/<feature>/mutation/results.md`:

```markdown
# Mutation testing — <id> (<title>)

Run <date> against `main` @ `<sha>`. Gate is 80 % kill rate on each module, on both stacks.

| module | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, Tracker integration (Stryker.NET 4.16.0) | **88.44 %** | 504 | 454 | 45 | 5 | 8 m 51 s |
| Frontend, connections (StrykerJS 9.6.1) | **85.71 %** | 14 | 12 | 2 | 0 | 17 s |

Configs: `stryker.<id>.backend.json`, `stryker.<id>.frontend.json`, `vitest.stryker.mutation.ts`.

## Backend
Per-file table of tested/survived, then:
### Closed by this pass   — survivors that produced new tests, with the scenario each now pins
### Killed only from outside the module — which tests, so that the module's own gap is known
### Accepted survivors    — each with the reason it cannot be killed meaningfully
### Not mutated           — files excluded from `mutate`, and why (e.g. 27 changed lines in a 1100-line file)
```

Commit the configs, the vitest config and `results.md` together with the feature — they are the
evidence the gate was met, and the next feature copies them rather than rediscovering the traps.

## Success criteria

- [ ] Every stack with changed files has a run; stacks without are explicitly declared N/A
- [ ] "total mutants will be tested" sanity-checked against the changed-file set
- [ ] Kill rate ≥ 80 % per module, or a written justification for falling short
- [ ] Every survivor either killed by a new test or listed with a reason
- [ ] `git status` clean after any frontend run
- [ ] Configs + `results.md` committed under `docs/feature/<feature>/mutation/`
