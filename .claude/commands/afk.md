---
description: AFK mode — drive a feature autonomously through DESIGN → DEVOPS → DISTILL → DELIVER, with refactor + adversarial review (and, if chosen on entry, mutation testing and a push with CI watched) after each slice and a 5-minute review window, then a final refactor → review → mutation, and HOLD. Stops only for a decision that genuinely needs the maintainer. Pushes only if chosen on entry. Stays on until explicitly switched off.
argument-hint: "[feature-id] | off | status"
---

# /afk — carry on without me

The maintainer is away from the keyboard. Drive the named feature forward on your own, as far as it
can safely go, and leave a clean trail. **Stopping is the exception, not the default**; **pushing is
done only when the maintainer chose per-slice pushes on entry** (see "Session options").

## Arguments

Arguments for this run: `$ARGUMENTS`

- `/afk <feature-id>` — enter AFK mode for `docs/feature/<feature-id>/` and start (or resume) the run.
- `/afk` with no id — resume the feature named in the marker; if there is none, detect the single
  in-flight feature from `docs/feature/*/handoff.json` (newest open one) and its `feature-delta.md`. If that is ambiguous, that is a stop (see below).
- `/afk status` — print the marker and the next action. Changes nothing.
- `/afk off` — leave AFK mode (see "Leaving AFK mode").

## The marker — AFK mode is state, not a mood

On entry write `.nwave/afk.json` in the project root (the `.nwave/` directory is gitignored, so it can
never be committed):

```json
{ "feature": "<feature-id>", "entered": "<ISO-8601>", "status": "running",
  "position": "<wave or step>", "hold_after": "mutation",
  "slice_wrapup": "refactor-review" | "refactor-review-mutation",
  "push": "never" | "per-slice",
  "priority": [{ "story": "<id>", "checkout": "<absolute path>" }],
  "blocked_on": null, "log": [] }
```

## Session options — ask on entry, before the first dispatch

The maintainer is still at the keyboard when AFK mode starts, so settle these questions then, in
one `AskUserQuestion` call, and write the answers into the marker. When resuming a run whose marker
already holds them, do not ask again.

1. **How does each slice wrap up?**
   - *Refactor + review* (`slice_wrapup: "refactor-review"`): mutation testing runs once, in the final
     gates, on frozen code.
   - *Refactor + review + mutation* (`slice_wrapup: "refactor-review-mutation"`): each slice also gets
     its own mutation run (see the slice wrap-up below), and the final gate re-runs mutation only on
     files that changed after their slice's run.
   - **Recommend *Refactor + review + mutation*** when the feature has 3 or more slices, or its backend
     changes span several modules. One mutation run over a whole multi-slice feature grows past what
     `perTestInIsolation` handles in reasonable time (Epic 6474 feature A: 44 files, about 1,400 tests,
     coverage capture heading for an hour), and survivors found at the end are far from the code that
     made them. A slice-sized run stays at the few-minute size the project has run for months.
2. **Is each slice pushed on its own?**
   - *No, hold everything locally* (`push: "never"`): nothing is pushed; the hold lists the commits
     ahead of origin.
   - *Yes, push each slice and watch CI on the side* (`push: "per-slice"`): after the slice wrap-up
     (see "Push the slice" below), push and keep working on the next slice while CI runs.

3. **Which parallel sessions go before this one?** Only when `ListAgents` shows another session working in this
   repository; otherwise write `priority: []` and do not ask.
   - Options: *None, first come first served* (recommended), and one per session found, named by its Story
     (`multiSelect`).
   - For each one chosen, add its Story and the checkout it works in to `priority`: the main checkout or its worktree
     (`git worktree list`). Ask when you cannot tell which checkout is whose.
   - Its heavy runs then go first in the queue of the machine. See "Letting another session go first".

If the maintainer does not answer (for example, they launched `/afk` and walked away), default to
`refactor-review`, `never` and no priority, and log that the defaults were taken.

### Letting another session go first

`bash .claude/scripts/heavy-run.sh <command>` takes the machine-wide lock and steps back while a checkout listed in
`priority` runs or queues a heavy run. In AFK mode **every** heavy run of this session and of its agents starts with it,
also with an empty list, because the maintainer can change the list at any time; a waiting run picks up the change.

- When the maintainer says mid-run that another Story goes first (or no longer does), change `priority`, log it, and tell
  the agents that are running. Never stop a run that is already going for it.
- When a Story on the list is done, or its session is gone, take it off the list.
- It covers only the queue for heavy runs. If this feature needs the other Story's result, that is a dependency: write
  it down in `feature-delta.md` with the slice that waits for it.
- It sees only runs that take the lock. A long wait is waiting, not a hang; name it in the status update ("waiting for
  Story 6970's mutation run").

Update `position` at every wave or step boundary and append one line to `log` per meaningful event
(wave done, gate result, decision taken, commit). Read the marker at the start of **every** turn while
it exists: if it exists and says `running`, `blocked` or `paused`, you are in AFK mode, whatever the new message
says.

## Leaving AFK mode — only on an explicit word

The maintainer often answers from a phone while still busy. **A reply is not a return.** Stay in AFK
mode after any message except an explicit exit: `/afk off`, "exit afk", "leave afk", "stop afk",
"I'm back". Anything else — "ok", "yes", an answer to a question, a new instruction — is remote input:
apply it, log it, and keep going. When genuinely unsure whether a message means "I'm back", assume it
does not and say in one line that AFK mode is still on and how to leave it.

On exit: set `status` to `off`, summarise where things stand, and delete nothing.

## The sequence

Resume at the first incomplete item. Skip nothing silently; a wave whose artifacts already exist and
are reviewed is complete.

1. **Precondition — DISCUSS must be done.** AFK mode starts at DESIGN. DISCUSS is the maintainer's
   conversation (framing, stories, what the user sees); if the feature has no DISCUSS artifacts, stop.
2. **DESIGN** (`nw-design`), in *propose* mode: take the recommended option unless it changes what a
   user sees or is told. Record every choice in `feature-delta.md` as the wave expects.
3. **DEVOPS** (`nw-devops`), including the project's own checklist items (e.g. the usage-data event
   question in Lighthouse's `CLAUDE.md`).
4. **DISTILL** (`nw-distill`), including its mandatory multi-reviewer gate.
5. **DELIVER** (`nw-deliver`, the nwdes route in CLAUDE.md): feature and slices recorded in nwdes (≤ 5)
   → per slice: oracle approved with its RED observed → craft to GREEN → plain `git commit` with hooks on.
   No lane unless the run works on several features at once. **When a slice starts** (before its first
   dispatch), move its Story to Active (`/board-sync`) and check the state took. Stop after the last slice; the
   whole-candidate review and EXAMINE belong to step 6. **Do not** push outside the push rules below.
   **At the end of every slice** (its GREEN commit is in), before the next slice starts:
   1. **Refactor** the slice's code (L1–L6, `nw-refactor`), scoped to what the slice touched. This includes
      moving down the host-starting tests whose subject the slice changed (`HostUsersStillToMove`; cost per class
      from the last green CI run's `test-timings-backend` artifact), and on the frontend the rules the slice touched in
      the component test files on the feature's list, with their tests. Say so in every crafter brief: the general
      CLAUDE.md rule alone was not applied. Do it without being asked. No new timings appear while the CI
      variable `LIGHTHOUSE_TEST_TIMINGS` is `off`; use the last run that has them. End it
      with the static checks (`pnpm build` for the frontend and E2E projects, `dotnet build` for the
      backend) and fix what they report before the review.
   2. **Adversarial review** of the slice, with the same rules as the final review below (the rigor
      profile's reviewer model, verbatim quotes, one revision pass, blockers fixed and proven).
   3. **Mutation testing** — only when `slice_wrapup` is `"refactor-review-mutation"`. Run it through
      `/mutation-testing` (invoke it, or hand its file to the agent that runs Stryker), never by copying
      an earlier slice's config and calling Stryker by hand. Same rules as
      the final mutation gate below (≥ 80 % per module the slice touched, cheap re-runs, one kill round,
      survivors recorded), scoped to the files the slice changed, on the slice's now-frozen code.
      Record each run under the feature's `mutation/` folder named after the slice.
   4. **Push the slice** — only when `push` is `"per-slice"`:
      0. **Any commit after the gates re-runs the static checks.** A mutation round, a review fix or a test
         added after the full gates ran gets `pnpm build` and `dotnet build` again before the push; running only
         the new tests misses Biome and Roslyn rules (Story 6920 went red on main this way).
      1. The full local gates (the filtered `dotnet test`, `pnpm test`, `pnpm build`, `dotnet build`) have run once on the
         finished slice; never push red. After that, small fixes get only the tests they affect plus both builds
         (CLAUDE.md, "After small fixes the full suite does not run again"). When a full run is red only on
         time limits under load, re-run just the files it names, on a quiet machine; never the whole suite again. When the slice changes what an API returns or what a page
         shows, also run the E2E specs for that page on a throwaway instance with the premium licence.
         A changed rule can turn demo data that E2E reads into a case the rule now refuses; the unit
         and acceptance gates cannot see that, and CI then goes red on main.
         **The host runs this itself, never a subagent**, with one command:
         `.claude/scripts/e2e-throwaway.sh <log> <spec> ...` as a background job, waited on with
         `wait-round.sh`. The script installs the browser a Playwright bump needs, starts the instance on
         its own port and data, takes the licence fixture from the main checkout when a worktree has none,
         and stops the instance at the end. Specs that sign in (`tests/specs/auth`) need
         `E2E_AUTH=1` in front: it also starts and stops the Keycloak they log in through. Pick only the specs that read what the slice changed (search
         `Lighthouse.EndToEndTests/tests` for the changed words and routes), usually under a dozen
         tests. Page objects that read a changed word are updated first, then run. On 2026-12-18 a
         subagent handed this job spent 16 minutes without starting one test (a missing browser after a
         Renovate bump), and the heartbeat reported "agent running" all along.
      2. `git fetch` and check `origin/main`. If it moved and the push would need a rebase or merge,
         that is a stop ("Trunk moved"), unless it is the second of this run's own lanes (see "Hard rules").
         When `Lighthouse.Backend/openapi/v1.json` changed, the pre-push hook checks the API contract and blocks a
         break (`bash Scripts/setup-git-hooks.sh` installs the tool it needs). A deliberate break needs the trailer
         `API-Breaking-Change: <reason>` in a commit of that push. Making a member of a shared save-and-answer DTO
         optional counts as one, because the answer becomes nullable too (Story 6924).
      3. Push, move the slice's Story to Resolved (`/board-sync`), and start watching the CI run in the
         background by invoking `/clean-ci` and following its Step 3: a silent 5-minute cron check
         (`ci-poll-round.sh <id> --once`) that speaks only when the run has an answer. Never
         `Monitor` rounds for CI (they spam the chat), never a home-made watcher. **Never use
         `gh run watch`**: on `main` the Standalone packaging jobs park at the release-approval gate
         (`waiting`), so the watch never exits and the Story stays Resolved for hours. Carry on with
         the next slice meanwhile; do not wait for CI.
      4. When the loop fires: `failed=0` (only `waiting` packaging jobs left) is green → move the
         Story, and any Bug the push fixed, to Closed at once. Red → diagnose it the `/clean-ci` way
         between two steps (not in the middle of one), fix it as its own commit, and push the fix with
         its gates green. A CI failure still red after one fix is a stop.
   5. **Review window — 5 minutes, only for a feature that changes what a user can do.** Skip it, and say so in the
      slice's status update, for work that improves the system without that: `/continuous-improvement` items, moves and
      splits, and Stories that carry existing screens to another API (the GraphQL Epics), also when a small visible fix
      rides along. Write `"review_window": "none"` into the marker on entry for such work. The maintainer has asked for
      this three times. Otherwise: post a slice summary (what the slice delivered, its commits, the
      refactor and review outcome, anything worth a look) ending with: *"Review window open for 5 min:
      say **hold** to pause before the next slice; otherwise I carry on at HH:MM."* Schedule the
      wake-up with a **one-shot `CronCreate`** (`recurring: false`, pinned to that HH:MM, prompt
      "AFK review window closed: continue with <next step> unless the maintainer said hold") and end
      the turn. Dispatch nothing while the window is open. See "Timers" below for why not `sleep`.
      - If the timer fires with no reply, continue with the next slice.
      - If the maintainer says **hold** (or "wait", "pause"), set `status: "paused"` in the marker and
        wait, still in AFK mode, until they say "go on" / "continue" / "resume". Any other reply in the
        window is remote input: apply it, then continue as soon as the window closes.
      - Delete or ignore the timer's notification once the window is already settled.
6. **Final quality gates, after the last slice**, in this order:
   1. **Refactor** (L1–L6, `nw-refactor`) across the whole feature, ending with the same static checks.
   2. **Adversarial review** of the whole feature — nwdes's whole-candidate review, recorded with
      `--subject candidate` — on the model the agreed rigor profile names for
      reviewers (pass it explicitly; never pick a model of your own); demand a
      verbatim quote for every cited line and spot-check any citation before acting on it. One revision
      pass for its findings; blockers must be fixed and proven (a test that fails before the fix and
      passes after). Then the source-blind **EXAMINE** (`nw-user-examiner`, reviewer model); a rejected
      examine finding comes back as a new oracle test, RED before the fix. Start the pre-push gates in the
      background as soon as the review has accepted, so they run beside EXAMINE (see CLAUDE.md, fast loop).
   3. **Mutation testing** (`/mutation-testing`) — ≥ 80 % kill rate on each module the feature touched.
      Kill real survivors with tests; justify equivalent ones in writing. It runs **only here, once**, on
      frozen code: any later edit shifts the mutated line ranges and makes earlier scores stale.
      Configure it for cheap re-runs from the first run (`coverageAnalysis: "perTest"` plus incremental
      mode — see `/mutation-testing`, "Make re-runs cheap"), and stop iterating once each module is
      ≥ 80 % with the remaining survivors recorded; tell the agent so in its prompt. With per-slice
      mutation, mutate only the files changed since their slice's run (the final refactor and review
      fixes); if none changed, record that and skip the run.
7. **HOLD.** Write the summary (what shipped, locally or pushed, gate numbers, decisions taken, open
   questions, commits ahead of origin), set `status: "holding"`, and do
   nothing more. Do not finalize, do not start the next feature. With `push: "per-slice"`, the final
   gates' commits are pushed the same way as a slice's; otherwise nothing is pushed.

**In a git worktree, leave the marker alone at the end.** Once the work is pushed and CI is green, the
maintainer removes the worktree, and the gitignored marker goes with it. So skip the final marker
writes (`status: "holding"` or `"off"`, closing log lines). Still delete the heartbeat job, move the
ADO items, and post the summary. In the main checkout the marker outlives the run, so update it there.

Wave-defined reviewers and gates run without asking — they are part of the wave, not an extra.

## Ask first, with a 15-minute default, for choices that cost a lot of time

Some choices are not product decisions, but they cost a lot of wall clock. Examples: widening a mutation
run to slow acceptance suites, re-running a long gate, picking a much heavier approach than the default,
or anything you expect to add **20 minutes or more** to the run. Do not simply take your recommendation
on these. Raise them first:

1. Post a short message with the choice, the options, the time each one costs, and your recommendation.
   End it with: *"Going with <recommendation> at HH:MM unless you say otherwise."*
2. Schedule a one-shot `CronCreate` 15 minutes ahead (see "Timers" below). Keep working on anything
   that does not depend on the answer.
3. If a reply arrives, follow it. If the timer fires with no reply, go with the recommendation and log it.

This is not a stop: the marker stays `running`, and nothing is needed beyond the status
update.

## Timers — every wait must be able to wake you

A wait only works if something wakes the session when it ends. Use a **one-shot `CronCreate`**
(`recurring: false`, minute/hour/day/month pinned) only for a wait that really is a clock time: the
review window and the 15-minute default. When it fires, its prompt arrives as a new turn. Never use a cron
to check a job at a guessed time. A job that ends early then sits idle until that time. Do not use
`sleep N` for a wait:

- A Bash `run_in_background` sleep is killed when the shell sandbox has a time limit (lean-ctx kills any
  shell after about 120 s), so the 5- and 15-minute timers die early or never fire.
- A `ctx_shell` background job outlives that limit but sends **no** notification when it ends, so a
  timer run there silently expires and the run stalls until someone asks.

Long local jobs (gates, Stryker) run as `ctx_shell` background jobs. Each one writes its output to a log
under the scratchpad and appends `exit=$?` when it ends. Watch the job, never the clock:

- Start a round with `Monitor`, with `timeout_ms: 115000`. Each round waits about 90 s and exits:
  `bash .claude/scripts/wait-round.sh <log>`.
- `done: exit=N` means the job ended. Read its log and act at once.
- `still-waiting`, `exit 137` or an expiry notice means no answer yet. Start the next round right away.
- A job with several steps appends one `exit=` line per step. Watch for the last step's marker, or pass
  the pattern as the second argument.

CI runs are watched by invoking `/clean-ci` and following its Step 3: one silent 5-minute cron check
(`ci-poll-round.sh <id> --once`). It is separate from the 15-minute heartbeat: the check posts nothing
unless a run has an answer, and the heartbeat stays the only regular status update. Fold the CI state into
the heartbeat as one line. The same holds for `Monitor` rounds on long local jobs: re-arming one is not
worth a chat line; say something only when the job ends. When a cron fires
for a window that is already settled, ignore it.

**Watching is never the work.** A CI watch, or a wait for a long local job, runs *beside* the next real
step, never instead of it. When the poll round is started, start the next ready step in the same turn
(the next slice, the next gate, the feature's mutation run, the next feature of the chain) and come back
to the watch when its round ends. Only a step that depends on the watched result waits for it, for
example a push that needs the previous run green, or a fix that needs the failure log. A turn whose only
action is to re-arm a poll round, while ready work exists, is a stall.

## When to stop — and then really stop

Stop only when continuing would mean guessing something that is the maintainer's to decide:

- A **product decision with no safe default** — it changes what users see, are told, or can do, and
  the artifacts do not settle it. (Engineering choices with a clear recommended option are not this:
  take the recommendation, record it, carry on.)
- A **contradiction between waves** the artifacts cannot resolve, or a DISTILL reconciliation gate
  that returns CLARIFICATION_NEEDED on a product question.
- A **gate still red after one revision cycle** (two for DISTILL's review), or the same failure twice.
- **Outward or irreversible action needed**: a push not covered by `push: "per-slice"`, a force/rebase, creating/removing/closing tracker
  items beyond the `/board-sync` auto-transition rules (Active on start, Resolved on push, Closed on CI green), touching shared infrastructure.
- **Trunk moved underneath you** in a way that needs a rebase or merge — report, never resolve it
  yourself. The one exception is the second of this run's own lanes (see "Hard rules").
- Missing environment: credentials, a service that will not start, a tool that is not installed.
- Scope is ambiguous: no feature named and more than one in flight.

**Ask through `AskUserQuestion`** (stop questions and the 15-minute ones alike): selectable options with the recommendation first, so the maintainer can answer on a phone; the message around it still says the context and the consequence of each option.

To stop: write the question as a short, self-contained message (the options, your recommendation, and
what happens under each), set `status: "blocked"` and `blocked_on` in the marker, and **end the turn**. No further writes, dispatches or "while I wait" work. When the
answer arrives, record it and resume from `position` — still in AFK mode.

## Hard rules for the whole run

- **A step that has a project command or skill runs through it**: mutation testing through
  `/mutation-testing`, CI through `/clean-ci`, tracker moves through `/board-sync`, test writing through the
  `test-writing` skill. When a run teaches something about the step, the lesson goes into that command or
  skill file in the same session and is committed with the run's other docs, not into memory.

- **Heavy runs go through `bash .claude/scripts/heavy-run.sh`**, the agents' included; every dispatch carries that line.
- **Follow the rigor profile on every dispatch** (the table in CLAUDE.md). Pass `model` explicitly: the
  profile's crafter model for crafters and designers, its reviewer model for every reviewer and the
  examiner, gates included. AFK
  mode never picks a stronger or weaker model of its own.
- **Push only as the session options allow** (`push: "per-slice"`, at a slice's end with its gates
  green); otherwise never. Never `git pull --rebase`, never force anything. Say how many commits are
  ahead of origin at the hold.
- **The lane that pushes second may be rebased.** When a run works on two Stories side by side and the first
  one is pushed, rebase the other's own unpushed commits onto `origin/main` right before its push, without
  asking. Then check that it builds (`dotnet build`, `pnpm build`) before pushing; the slice's own full gates already ran before the rebase, so they are not repeated (maintainer, 2026-12-15). A conflict that is not trivial is a stop.
- Commit every GREEN slice with a plain `git commit` (hooks on, never `--no-verify`), conventional
  commits, the project's trailers. Write multi-line commit messages to a file and use
  `git commit -F` — inline `-m` can be rewritten by hooks.
- **One writer per worktree.** Two agents never write in the same checkout at once, not even on different
  files: one `git checkout --` by either of them discards the other's uncommitted work. Reviewers that only read
  are fine; they record only once the tree is clean.
- **Wait for each agent's completion notification** before dispatching the next agent that touches
  the same files or runs the same build — a hand-back message is not completion. Run in parallel only
  when the work is on separate stacks and builds cannot collide.
- After every agent: verify its claims that matter (`git log`, `git status`, the test numbers it
  quotes against a re-run when in doubt). Never report a result you have not seen.
- Follow `CLAUDE.md`, `docs/ci-learnings.md` and the project memory; they override this command
  where they are more specific.
- Keep the user-visible output lean: the status update below at each step, not per tool call.

## Status updates — every step, and every 15 minutes

The maintainer checks in from a phone, so every update reads on its own. Post one **whenever a step
completes** (a DELIVER step, a wave, a gate, a fix round) **and every 15 minutes when nothing else has
been posted**. On entry, schedule the heartbeat with `CronCreate` (`*/15 * * * *`, recurring, prompt:
"AFK heartbeat: post the AFK status update"); on a heartbeat, skip it if an update went out in the last
10 minutes. Delete the job (`CronDelete`) at the hold, on a stop, and on exit; recreate it on resume.

The update is only this, nothing more:

```
🌙 AFK MODE · <feature-id> · <HH:MM>
Now:  <slice / Story> · <step id> — <what it does, in a few words> (<agent running | gate running | …>)
Next: <the next step>, then <what follows it>
```

`<HH:MM>` is the local time the update is sent — run `date +%H:%M` for it, never estimate it. A stop
message and the hold summary carry the same time stamp in their first line.

Add one `Done:` line only when a step just finished (its commit and key numbers). A stop or the hold
replaces the update with its own message.

**The `Now:` line names something observed, not just who is busy.** "agent running" or "gate running"
alone says nothing: add what you saw since the last update (tests done out of total, the last commit, the
log's last step, the agent's last report). When a long job shows no change for 5 minutes, look at it right
away (its log, its processes, `git log`) instead of waiting for its notice. When checking processes, never
`pgrep -f` a pattern that also matches the checking command's own line: it counts itself and reports a job
that is not there.

## At the hold — what the summary contains

1. Waves and gates completed, with the key numbers (tests, mutation score per file, review verdict).
2. Decisions taken autonomously that the maintainer may want to revisit, each in one line.
3. Anything deferred or found in passing (flaky tests, stale docs, follow-up tickets worth raising).
4. `N commits ahead of origin, not pushed` (with per-slice pushes, which slices were pushed and their
   CI results) — and the exact next action on their word ("push", or "finalize").
