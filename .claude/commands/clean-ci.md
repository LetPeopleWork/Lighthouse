---
description: Watch the latest "Build And Deploy Lighthouse" run on main, diagnose and fix any failures (including SonarCloud quality gates), and turn every new failure into an automated check (Biome, Roslyn severity, banned symbol, test, or a LEDGER-CHECKS pattern) — adding a ledger rule only when no tool can catch it.
allowed-tools: Bash, Read, Edit, Write, Glob, Grep, mcp__sonarqube__get_project_quality_gate_status, mcp__sonarqube__search_sonar_issues_in_projects, mcp__sonarqube__get_file_coverage_details, mcp__sonarqube__show_rule, mcp__sonarqube__get_duplications, mcp__sonarqube__search_security_hotspots, mcp__sonarqube__show_security_hotspot, mcp__sonarqube__get_component_measures
---

# /clean-ci — keep CI green

You are the on-duty CI minder for the Lighthouse repo. Your job is to verify the latest CI run is healthy, fix it if it isn't, and capture every learning so the same class of failure doesn't happen twice.

## Fixed context (do NOT ask)

- **GitHub repo**: `LetPeopleWork/Lighthouse`
- **Workflow**: `Build And Deploy Lighthouse` (file: `.github/workflows/ci.yml`)
- **Branch**: `main` (unless `$ARGUMENTS` contains a different ref or a numeric run ID — see below)
- **SonarCloud org**: `letpeoplework`
- **SonarCloud project keys**:
  - Backend (C#/.NET): `LetPeopleWork_Lighthouse`
  - Frontend (TS/React): `LetPeopleWork_Lighthouse_Frontend`
- **Learnings ledger**: `docs/ci-learnings.md` — the rules no tool can enforce, plus the `LEDGER-CHECKS` grep patterns. Read it at the start. Automate a new learning first; add a rule only when automation is impossible.

`$ARGUMENTS` may optionally be a workflow run ID (a number) to inspect a specific run, or a branch name. If empty, target the latest run on `main`.

## Step 0 — load prior learnings (always)

Read `docs/ci-learnings.md` so you don't re-derive rules already captured, and skim `Lighthouse.Frontend/biome.json` and the promotion block in `Lighthouse.Backend/.editorconfig` so you know what is already enforced. If the ledger is missing, recreate it from the template at the bottom of this command.

## Step 1 — locate the run

Use the `gh` CLI (the GitHub MCP does not expose workflow runs):

```bash
gh run list -R LetPeopleWork/Lighthouse \
  -w "Build And Deploy Lighthouse" \
  -b main -L 1 \
  --json databaseId,status,conclusion,headSha,displayTitle,createdAt,event,url
```

If `$ARGUMENTS` is a numeric run ID, target it directly with `gh run view <id> -R LetPeopleWork/Lighthouse --json ...` instead.

Report to the user, in one line, what you found: run ID, commit SHA short, status, conclusion, URL.

## Step 2 — classify the state

Pull job-level detail:

```bash
gh run view <id> -R LetPeopleWork/Lighthouse \
  --json status,conclusion,jobs
```

Classify by what's true *right now*:

- **GREEN (all good)** — `status=completed` AND `conclusion=success`. Report "all good" and exit.
- **WAITING ON RELEASE GATE (all good)** — every non-release job succeeded, and the only `queued`/`waiting` jobs are manual-approval/release gates. Indicators: job name contains `release`, `publish`, `package`, `codesign`, `deploy`, or the job has an `environment` requiring approval; the run is triggered by `push` to main (not `release`). Report "all good — only release gates pending, those fire on tag/release". Exit.
- **RUNNING** — `status=in_progress` or `queued` with non-release work still pending. Go to Step 3 (observe).
- **FAILED** — any job has `conclusion in (failure, timed_out, cancelled, action_required)` that is NOT a manual-approval gate. Go to Step 4 (diagnose & fix).

Edge cases:
- `conclusion=skipped` is fine — many sub-workflows are guarded by `paths` filters.
- `conclusion=neutral` on the Sonar gate job means it didn't run (e.g., neither backend nor frontend changed) — also fine.

## Step 3 — observe a running build

Do NOT sit on a long blocking `sleep`, and do NOT wait on `gh run watch`. On `main`, the three Standalone
packaging jobs park at a release-approval gate (`status: waiting`), so the run never completes and the
watcher never exits. An agent waiting on its exit waits forever, even once everything else is green.

Instead, check the run **once every 5 minutes** from a recurring cron. lean-ctx kills any shell after
120 s, and that includes a Bash `run_in_background` job and a `Monitor`, so a loop that waits for the
whole run dies silently. Back-to-back `Monitor` rounds survive that limit, but each round puts a block and
a "still running" line in the chat every two minutes. The maintainer called that spam, so do not watch
CI with `Monitor` rounds.

When the watch starts, create one recurring `CronCreate` that fires every 5 minutes, off the :00 and :30
marks (for example `2-57/5 * * * *`). Its prompt checks every watched run once:

```bash
bash .claude/scripts/ci-poll-round.sh <id> --once
```

Each check is **silent** unless something changed. No "still running" line, no status block: the
interactive session or the AFK heartbeat reports progress on its own schedule. Act on the answer:

- `still-running pending=N`: no answer yet. Say nothing; the next check comes in 5 minutes.
- `failed>0`: a job failed. Go to Step 4 right away; do not wait for the rest.
- `failed=0 pending=0`: everything except the release gates is done. Re-run Step 2. It lands on GREEN,
  or on WAITING ON RELEASE GATE when only `waiting` jobs remain.

Delete the cron (`CronDelete`) once every watched run has an answer. Report a result in one line when it
lands ("CI green for b50137bff", or the failing job). Don't narrate the ticks in between.

## Step 3b — green is not the end: read the warnings

Run this whenever the run lands on GREEN or WAITING ON RELEASE GATE. A green run can still carry
warnings that never fail it. Read them, and report anything worth improving:

- **Annotations and warnings:**
  ```bash
  gh api repos/LetPeopleWork/Lighthouse/check-runs/<job-id>/annotations
  ```
  Run it for each job. Also grep the job logs for `warning`.
- **Test-time budget:** the warn-only `Check test-time budget` step in `ci_backend.yml`, plus the
  frontend's equivalent. Check every unit it names over budget against an earlier main run's
  `test-timings-backend` / frontend artifact. Did our change make it slower, or was it already over?
  Also compare the total integration time between the two runs. No new timings appear while the CI
  variable `LIGHTHOUSE_TEST_TIMINGS` is `off`; use the last run that has them.
- **Sonar on new code:** issues and hotspots that are not failing the gate yet.

Report each finding in one line: what it is, whether this push caused it, and a suggested improvement.
**Do not fix any of them on your own**: they are suggestions for the maintainer to schedule. A green run
with nothing found ends with "all good, no warnings".

## Step 4 — diagnose & fix failures

For each failed job:

1. Pull the failure log:
   ```bash
   gh run view <id> -R LetPeopleWork/Lighthouse --log-failed --job <job-id>
   ```
   For SonarCloud gate failures specifically, the log is usually unhelpful — go to Step 5 instead.

2. Identify the **root cause**, not just the error line. Common categories you must recognise:
   - **Formatting / linting** (Biome, dotnet format, EditorConfig) — fix the formatting, then check if a tooling config drift caused it.
   - **Compile / build error** — narrow to the offending file, fix, run the relevant local gate (`pnpm build`, `dotnet build`) to verify before re-pushing.
   - **Test failure** — read the assertion, reproduce locally if quick, fix production code (NOT the test) unless the test is genuinely wrong.
   - **Flaky test** — same test reliably passes elsewhere but failed once. Do NOT auto-quarantine. Record under "Suspected flake" in learnings; ask the user before disabling anything.
   - **EF migration script** — must use the `CreateMigration` PowerShell script per CLAUDE.md, never `dotnet ef migrations add` directly.
   - **Pipeline infra** (artifact upload, runner, network) — surface to user; do not "fix" by retry-spamming.

3. Apply the fix using the **TDD discipline from CLAUDE.md**: failing test first if a behaviour bug, then minimal production change. For pure formatting/lint fixes, no test is needed but you must run the local gate to verify (`pnpm test && pnpm build` for frontend, `dotnet build && dotnet test` for backend).

4. Commit using conventional-commits with the right scope (`fix(ci): …`, `style(frontend): …`, etc.). Do NOT push without explicit user OK — confirm the diff first.

5. Record the learning (Step 6).

## Step 5 — SonarCloud quality gate failed

The `sonar-gates` job (`ci_sonar_gates.yml`) is the gate. It runs beside the tests, analyses the frontend and then the backend (each only when it changed), waits for each quality gate, and names the stack in the step that failed. Diagnose it with the **SonarQube CLI** (`sonar`, authed via the `SONARQUBE_CLI_*` env vars) — no MCP server needed, and the CLI costs far fewer tokens. All commands are `Bash`. Swap `<key>` for `LetPeopleWork_Lighthouse` (backend) or `LetPeopleWork_Lighthouse_Frontend` (frontend), and `<branch>` for `main` (or the run's ref).

1. Check both projects' gate status:
   ```bash
   sonar api GET "/api/qualitygates/project_status?projectKey=LetPeopleWork_Lighthouse&branch=main"
   sonar api GET "/api/qualitygates/project_status?projectKey=LetPeopleWork_Lighthouse_Frontend&branch=main"
   ```
   The `conditions[]` array names each metric and its `status` (`OK`/`ERROR`). Identify which conditions failed and on which project (`new_violations`, `new_duplicated_lines_density`, `new_security_hotspots_reviewed`, …).

2. For each failing condition, list the offending issues. Quick human-readable view:
   ```bash
   sonar list issues -p <key> --branch <branch> --statuses OPEN,CONFIRMED --format table
   ```
   For precise "new code only" filtering (what the gate judges), use the API:
   ```bash
   sonar api GET "/api/issues/search?projects=<key>&branch=<branch>&inNewCodePeriod=true&resolved=false"
   ```
   For each issue capture: rule key, severity, file, line, message.

3. If you don't recognise a rule, read its description — don't guess:
   ```bash
   sonar api GET "/api/rules/show?key=<ruleKey>"
   ```

4. For duplication failures:
   ```bash
   sonar api GET "/api/duplications/show?key=<componentKey>&branch=<branch>"
   ```
   Remember CLAUDE.md's rule: don't abstract structurally-similar code that represents different business concepts. If the duplication is across genuinely different domains, propose the suppression with justification rather than forcing a bad abstraction.

5. For security hotspots:
   ```bash
   sonar api GET "/api/hotspots/search?projectKey=<key>&branch=<branch>"
   sonar api GET "/api/hotspots/show?hotspot=<hotspotKey>"
   ```
   Review, fix, or mark as Safe with a justification (only if it really is safe).

6. Apply fixes per Step 4's TDD/commit discipline. Then **wait for the next push to re-run Sonar** — don't re-trigger CI manually unless asked.

## Step 6 — make it impossible to repeat (every fix, no exceptions)

A failure that CI found once must be caught **before the next push** by a tool, not by memory. Work down
this list and stop at the first that applies:

1. **Already enforced?** If a local tool already reports it (the build, Biome, a test, a hook) and
   CI still found it, the tool did not run. Fix that (hook wiring, a worktree, a skipped `pnpm build`)
   rather than writing a rule.
2. **Frontend Sonar rule with a Biome equivalent** → turn it on at `error` in
   `Lighthouse.Frontend/biome.json` (or `Lighthouse.EndToEndTests/biome.json`). No direct rule → a GritQL
   plugin under `biome-plugins/`, registered in that `biome.json`'s `plugins`.
3. **Backend rule that is info-level or disabled locally** → add
   `dotnet_diagnostic.<ID>.severity = warning` to `Lighthouse.Backend/.editorconfig` (and `= none` in the
   test project's `.editorconfig` when SonarCloud does not run it on test sources). **Prove the promotion
   bites**: re-introduce the violation once and watch `dotnet build` fail.
4. **A forbidden API** → `Lighthouse.Backend/BannedSymbols.txt` (RS0030 build error).
5. **A structural or architectural rule** → an ArchUnit or source-scan test in
   `Lighthouse.Backend.Tests/Architecture/` (or a Vitest test for the frontend).
6. **A single-line pattern a regex can see with few false positives** → a line in the `LEDGER-CHECKS`
   block, format `<rule-key> ::: <exts> ::: <regex> ::: <fix hint>`. Check it against the source first;
   it only judges *added* lines, but a noisy pattern trains people to `--no-verify`.
7. **None of the above** → add one bullet to the right section of `docs/ci-learnings.md`
   (`## Frontend`, `## Backend`, `## Pipeline & infra`):

   `- **<Rule id or short name>**: <cause>. Fix: <how>. Not automated because: <reason>.`

   No dates, no run ids, no incident story — those go in the commit message. If a rule for the same
   cause exists, sharpen that bullet instead of adding another; never add a "Recurrence" count. A
   recurrence of a rule that is in the ledger is a signal to look again at automating it.

When a tool takes over a ledger rule (yours or an older one), **delete the bullet** in the same commit,
and remove any `LEDGER-CHECKS` line the tool now covers.

Pipeline and infrastructure hiccups (runner provisioning, registry outages, SonarCloud API errors) get a
bullet only when they teach a *new* way to tell infrastructure from a regression. Do not log each
occurrence.

After the change, tell the user in one line what now catches the failure (rule id plus file), or, if
it is a ledger bullet, why it could not be automated.

## Step 7 — final report

End the session with a 3-line summary:
1. Run state (green / waiting on release gate / fixed and re-pushed / blocked).
2. What you changed, if anything (file count + commit SHA, or "no changes").
3. What now prevents a repeat: the automation added (file and rule), or the ledger rule added and why it could not be automated.

## Guardrails

- Never push, force-push, re-run a workflow, cancel a workflow, or merge a PR without explicit user approval. Read-only `gh` and `sonar api GET` / `sonar list` calls are fine without asking. Never use `sonar api` with a non-GET method (it mutates SonarCloud) without explicit user approval.
- Never suppress a Sonar rule project-wide. Narrow inline suppression with a justification at the call site only.
- Never disable, skip, or quarantine a test to make CI green. If a test is genuinely wrong, fix it as a behaviour change with the user's OK.
- Never modify `.github/workflows/*.yml` to make a check pass. Workflow changes are deliberate, not a CI-bypass tool.
- If the fix isn't obvious within a few diagnostic steps, stop and report what you found — don't thrash.

## Recreate the ledger if missing

If `docs/ci-learnings.md` does not exist, create it with this skeleton (and nothing else):

```markdown
# CI Learnings

Rules for the CI and SonarCloud failures that no tool can catch for us. Automate first (Biome or a
GritQL plugin, an `.editorconfig` severity, `BannedSymbols.txt`, an ArchUnit or source-scan test, a
`LEDGER-CHECKS` pattern, a hook). Add a rule here only when none of those can do the job, and say why.
Delete a rule once a tool enforces it.

Format: `- **<Rule id or short name>**: <cause>. Fix: <how>. Not automated because: <reason>.`

## Machine-checked patterns

<!-- LEDGER-CHECKS:START -->
<!-- LEDGER-CHECKS:END -->

## Frontend

## Backend

## Pipeline & infra
```
