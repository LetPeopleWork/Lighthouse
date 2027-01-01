---
name: sleepy-time
description: Wind the day down safely. Wrap up and push the work in flight, watch its CI, start the next work item while CI runs, and stop at the next safe position (a slice or a feature fully wrapped up, or a clean point inside the next slice) with a short end-of-day summary. Use when the maintainer says "sleepy-time", "wrap up for today", "let's stop for today", "find a good place to stop", or "wrap up, push, start the next one and then we're done".
---

# Sleepy-time

The maintainer wants to end the day without leaving anything half-done. The run keeps working until it reaches a
**safe position**, then stops and says where everything stands. It is usually used inside an AFK run (`/afk`), but it
also works without one.

Sleepy-time changes the *end* of the run, not its rules: every gate, review, rigor profile and push rule of `/afk`,
`CLAUDE.md` and the project's skills still holds. It never skips a gate to stop sooner.

## 1. Record the decision

- In AFK mode, append the maintainer's words to the marker's `decisions` and set `hold_after` to "next safe position
  after sleepy-time". Do not leave AFK mode.
- Post one short plan: what gets wrapped up, what gets pushed, what starts next, where you expect to stop.

## 2. Wrap up and push the work in flight

Finish the current slice or feature the normal way. Do not cut corners.

1. The slice wrap-up (refactor, review, mutation as chosen at AFK entry), or, at a feature's end, the final gates
   (whole-candidate review, EXAMINE, mutation on files changed since their slice's run) and the finalize checklist
   (`feature-checklists`).
2. The full local gates once on the finished work. Small fixes after that get only the tests they affect plus both
   builds (CLAUDE.md). Run E2E as `CLAUDE.md` and the memory ask for API or page
   changes, on a throwaway instance with the premium licence loaded and CI's environment (OAuth stub, base URL).
3. `git fetch`. Rebase only this run's own unpushed commits, under the AFK rule; after a rebase, rebuild and run the
   tests it affects. A non-trivial conflict is a stop.
4. Push, move the Story to Resolved (`/board-sync`), and start the silent CI watch (`/clean-ci` Step 3).

## 3. Start the next work while CI runs

Watching CI is never the work. Start the next ready item in the same turn:

- Move its Story to Active and settle what only the maintainer can decide **now, while they are still there**: open
  decisions recorded for it (e.g. in `feature-delta.md`), sketches still to review, a rigor profile still to agree.
  Ask these first, in one `AskUserQuestion` call where possible.
- Then run its first steps (for nwdes: the acceptance designer's oracle, its review).

## 4. Find the safe position and stop

Stop at the first of these that is reached **after the pushed work's CI is green** (Story moved to Closed):

| Safe position | Why it is safe |
|---|---|
| The next slice's oracle is approved (RED observed, review accepted, record committed) | Nothing is half-crafted; tomorrow starts at craft |
| A slice is GREEN, wrapped up and pushed | The usual slice boundary |
| A feature's final gates are done and pushed | The usual feature boundary |

Not safe: mid-craft with uncommitted or red code, a review or EXAMINE still open, a push not yet watched to green, a
Stryker run that could leave mutants in `src/`, a throwaway server or watcher still running.

If CI goes red, fix it the `/clean-ci` way first; a CI failure still red after one fix is a stop, reported as such.

Before stopping:

- Stop every process this run started (throwaway backend, watchers), delete the CI and heartbeat crons, and check
  `git status` is clean.
- In AFK mode, set the marker's `status` to `holding` and `position` to the exact next step.
- Write resume notes where the repo keeps them (for nwdes, the next step is the next role prompt for the next slice).

## 5. The end-of-day summary

One message, readable on a phone:

1. What shipped today, pushed and green, with Story ids.
2. Where it stopped, and the exact first step for tomorrow.
3. Decisions taken that the maintainer may want to revisit, one line each.
4. Anything waiting on the maintainer (open questions, a review instance to look at, a job to re-run).
