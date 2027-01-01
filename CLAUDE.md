<!-- lean-ctx -->
<!-- lean-ctx-claude-v3 -->
## lean-ctx — Context Runtime

Canonical lean-ctx tool-mapping lives in the **global** `~/.claude/CLAUDE.md` (applies to every
project) and the `lean-ctx` skill (loads on demand). Not duplicated here — one place to update.
<!-- /lean-ctx -->

# Lighthouse — Claude Code Project Instructions

## Development Paradigm

This project follows the **object-oriented** paradigm. Use @nw-software-crafter for implementation.

- Backend: C# .NET 11 ASP.NET Core (OOP, ports-and-adapters / hexagonal architecture)
- Frontend: React 19 + MUI 9 + TypeScript (functional-leaning hooks, but overall OOP project)
- E2E Tests: Playwright with Page Object Model pattern
- Test Framework (backend): NUnit 4.6 + Moq + Microsoft.EntityFrameworkCore.InMemory + Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory)
- Test Framework (frontend): Vitest + React Testing Library
- Test Framework (E2E): Playwright

## Mutation Testing Strategy

`per-feature` — Run Stryker.NET for backend C# mutations after each feature delivery. Run Stryker for TypeScript/React frontend mutations. Minimum kill rate: 80%.

## Architecture

Ports-and-adapters (hexagonal) on the backend. All RBAC business logic flows through `IRbacAdministrationService`. No component may fetch `/api/latest/authorization/my-summary` directly — all UI gating derives from the `useRbac()` hook.

See `docs/product/architecture/brief.md` for full architecture documentation.

## CI Learnings

Most CI and SonarCloud rules are enforced locally: Biome runs in `pnpm build`'s `prebuild` (with
`Lighthouse.Frontend/biome.json` mirroring the Sonar TS profile, plus GritQL plugins for Sonar rules Biome
lacks), and `dotnet build` fails on the SonarAnalyzer and promoted Roslyn/NUnit rules via
`TreatWarningsAsErrors`. **So run `pnpm build` and `dotnet build` before pushing, and treat a clean run as the
real check.**

`docs/ci-learnings.md` holds only the rules no tool can enforce (judgement, test design, pipeline behaviour),
each with the reason it cannot be automated. **Before writing or changing code, read the section for the
stack you are touching and apply it.** When CI or Sonar catches something new, `/clean-ci` turns it into an
automated check first and writes a ledger rule only as a last resort.

## Board Sync

Source of truth for "what's in flight" is the Azure DevOps board at `dev.azure.com/letpeoplework` (project `Lighthouse`). The `/board-sync` slash command encodes the full sync workflow (Epic → child Stories/Bugs, Story/Bug state auto-transitions, Epic states left to the maintainer, pause-before-push, confirm-before-create/remove/Release-Notes-tag) — apply its rules proactively, not only when invoked. The same items are also kept as Kanban as Code cards in the private repository `lighthouse-backlog`; the cards follow ADO, and the command says how.

## Wave Sequence

The waves run **DISCOVER → DIVERGE → DISCUSS → DESIGN → DEVOPS → DELIVER**, and they run in that order.
A request to "go on with X" means *carry on through the sequence as far as X*, not *jump to X*. If a wave
between the current state and the one asked for has no artifacts, say so and run it first.

**DISTILL is not a wave of its own in nWave 4.** `nw-distill` is not a command: the acceptance designer
writes each slice's oracle inside the `nwdes` route that `/nw-deliver` runs, with its RED observed before
any craft. What Lighthouse used to do at the start of DISTILL (the UI sketch review, the architecture
review a feature still owes) now happens at the **start of DELIVER**, before the first acceptance-designer
dispatch. Wherever this file says "the acceptance designer", that is the work DISTILL used to name.

**DEVOPS always runs here.** nWave 4's `nw-devops` applies the platform lens only when platform risk is
material. Lighthouse runs the wave for every feature anyway, because it carries the usage-data question
below; when there is no platform risk, say so in one line and the wave is just that question.

Skipping is allowed, but only when the user says so in as many words — "skip design", "no devops for
this one". Anything less explicit, including a request that merely names a later wave, is a request for
the full sequence. A typo is the common case; a deliberate skip is the rare one, so resolve the
ambiguity towards running the wave.

Unblocking one narrow question from a skipped wave is **not** a substitute for running it. A wave's
own skill may hard-block on a missing predecessor and name one thing to ask for; answering that
question clears the block but leaves every other decision that wave would have made to be improvised
silently somewhere downstream. Run the wave.

## DISCUSS, DEVOPS & DELIVER Waves

The project skill `.claude/skills/feature-checklists/SKILL.md` holds Lighthouse's own checklists: one at the end of DISCUSS (RBAC impact, existing Lighthouse-Clients still working, website marketing surface, context map) and one to finalize a delivered feature (docs prose, screenshots, demo data, website assets, clients, context map, usage data, mutation). nWave 4 has no finalize step, so run that checklist yourself once the candidate is accepted and before the push. Apply both in full; the skill is the one place to update them.

### How DELIVER runs on nWave 4 (`nwdes`)

nwave-ai is pinned at 4.12.0. DES (`des-commit`, `roadmap.json`, `execution-log.json`, `nw-execute`, `nw-finalize`) is
gone. `/nw-deliver` and `/nw-bugfix` run the host-led `nwdes` route (skill `nw-nwdes`, `nwdes --help`): one
`docs/feature/<feature>/handoff.json` per feature, at most 5 slices, a public oracle with an observed RED before
any craft, a plain `git commit` of each GREEN slice with hooks on, then one whole-candidate review and one
source-blind EXAMINE. nwdes runs no tests and enforces no RED/GREEN ledger: the crafter's fast loop, the reviewer
and EXAMINE carry the TDD discipline, so no reviewer may approve a slice whose RED it did not see recorded.

- **No lanes by default.** A single Story or bug runs in the main checkout on `main` (nwdes allows it). Open a
  lane (`nwdes lane open`) only to run several features in parallel, e.g. an AFK chain.
- **Jev is refused** (`"jev": "unauthorized"` in `~/.nwave/config.json`): no code goes to the remote Jev service.
  Never pass `--jev` to override it.
- **More than 5 slices means more than one nwdes feature.** Split along the Story boundaries in ADO.
- **Our test rules reach the roles through `--root-context`.** In nWave 4, DISTILL is the acceptance
  designer writing each slice's oracle inside the nwdes route, and its prompt is passed verbatim. So every
  `nwdes prompt` for the acceptance designer, the crafter and the reviewers carries a `--root-context` that
  says: read the test-writing skill and the half for the stack in full and quote the last line of each back;
  scenarios drive the application-service port; no nWave scenario tags; the sketch and loading/failure
  decisions from `feature-delta.md`; the fast loop; the long-command rule under "Quality Gates" (copy it in
  verbatim, because a subagent ignores it when it is only referenced). Where nWave's own test rules disagree (its nine-run
  per-test timing, its PBT density), the test-writing skill wins; say so in the context.
- **An approved oracle file that changes later refuses the close** with `OracleChanged`. Renew its approval before the
  whole-candidate review closes. Tests of a mutation kill round go into classes that are not declared oracle files.
- **Run an examine command through `Scripts/examine/examine-feature <command> [arguments]`**, never by its own name. It
  runs only what `.nwave/examine.json` declares and builds the commands when needed, so the maintainer allows one
  entry once. A new command is declared there and never needs its own allowlist entry. The examiner itself keeps
  using `nwdes examine probe`.
- **An examine command that drives the browser uses the E2E page objects** (`Lighthouse.EndToEndTests/tests/models`), so a screen's
  buttons and fields are described in one place. What a page object lacks is added there, where the E2E tests gain from it too. Say this in the
  brief of whoever builds the command, and have it built beside the last slice, not after it. An older command moves over when a feature
  touches it.
- **Before every EXAMINE:** run `pnpm build` after the last frontend change, then `Scripts/examine/build-examine-commands`, then
  each topic of the command once. An examiner who meets stale pages or a command that cannot show a row uses up a whole round.
- **The examiner never repeats the full suite.** The host's full run on the same commit is the evidence for it. Every EXAMINE dispatch says:
  no `backend-tests` without a name fragment, nothing that takes the heavy-run lock, no own build or driver where a declared command exists. If
  a run like that shows up anyway, stop it at once.
- **Tell the examiner how to classify.** A waiver applies only to a row judged unmet with class `observation_gap`. A row
  with class `expectation_defect` is removed after the first EXAMINE, and a `not_examined` row makes the outcome
  indeterminate.
- Features delivered before 2026-11-08 keep their `deliver/roadmap.json`; they are history, not something
  to resume.

- **The maintainer's decisions bind every later step, whichever wave or conversation they came from.**
  A decision is recorded where the feature keeps its decisions (`feature-delta.md`, the AFK marker in AFK
  mode) the moment it is made, and from then on it is tracked and followed:
  - every dispatch's `--root-context` (designer, acceptance designer, crafter, reviewers, examiner) carries
    the feature's recorded maintainer decisions that bear on its work;
  - every reviewer checks the work against those decisions, not only against the design it was built
    from, and names any departure as a blocker;
  - when a general rule, a skill or a later wave disagrees with a decision, the agent raises it with the
    maintainer and keeps the decision until they change it; it never overrides it quietly;
  - the finalize checklist checks each recorded decision of the feature against what shipped.
  Example of what this prevents: DO5 of Epic 6455 decided the level's place travels as a plain number; the
  feature B design swapped it for closed words under the general usage-data rule, and every later step
  followed the design until the finalize caught it.

Two standing principles worth keeping visible here because they're easy to skip silently:

- **Use the project's command or skill for a step it covers, and improve it there.** Mutation testing runs
  through `/mutation-testing`, CI through `/clean-ci`, tracker moves through `/board-sync`, tests through the
  `test-writing` skill. Never re-improvise a step from an old config or from memory. What a run teaches
  about the step goes into that command or skill file, version-controlled, in the same session; memory
  is not the place for how-to.
- **No silent N/A.** Every checklist item gets an explicit answer, including "N/A, because …" — never an implicit skip.
- **Per-feature, not batched.** Docs and screenshot updates happen at feature finalization, not deferred to `/release`. If `/release`'s `update-docs` pass finds a lot of drift, that's a signal the per-feature discipline was skipped — fix it at the feature level.
- **The Lighthouse-Clients (CLI and MCP) are being retired: keep them working, add nothing.** No feature adds a command, a tool or a field
  there, and no API is shaped around them. If a change breaks an existing command or tool, make the smallest fix that keeps it working.
- **Every feature is placed on the context map, at DISCUSS or at the latest at DESIGN.**
  `docs/product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md` holds the bounded
  contexts, the context map and the glossary per context. It describes the **target** the code moves towards,
  not today's layout. DISCUSS (or DESIGN, if DISCUSS did not) answers explicitly:
  - which contexts the feature touches;
  - which new terms it introduces, named after the glossary, and which concepts are new;
  - which domain events it publishes or reacts to. Domain events are the default way one context reacts to
    another;
  - if it shows anything to a user, which **UI surface** it lives on, after
    `docs/product/architecture/adr-271-ui-surfaces-follow-units-and-levels-and-settings-split-by-audience.md`:
    a tab of a unit's page, or Organisation, Access or System. The UI moves towards that target **step by
    step**: put new things in their target surface, move what the feature touches one step closer where it is
    cheap, and say so in the UI sketch. No big-bang reorganisation.

  If the feature adds a concept, a context or an edge, or changes one, update ADR-270 (map, glossary, the
  "target only" marks) and `ARCHITECTURE.md` §4 in the same feature, not later. The finalize checklist checks
  that they match what shipped.
- **DEVOPS asks which usage-data event, if any, would show the feature is used.** We are building
  the opt-in usage-data catalog (PostHog, via the backend-forwarded pipe) up one feature at a time, so
  every DEVOPS wave answers this explicitly — an event design, or "N/A, because …". Prefer a name-only
  event; add a property only when an outcome KPI cannot be counted without it, and only as a closed
  enum, never free text, ids or counts. Append to `UsageDataEventName` with the next integer, never
  renumber. Emitting it belongs to the slice that first makes the feature usable, and that slice also
  lists the event in `docs/settings/usagedata.md`.
- **Write the configurable term, not one tracker's word for it.** Everything a user can rename under Settings → Terminology (feature, work item, team, portfolio, delivery, cycle time, throughput, WIP, blocked, SLE) renders as *their* word. Docs, release notes and UI fallback defaults use the seeded default from `TerminologySeeder.cs` — `Feature`/`Features`, `Work Item`/`Work Items`, … — never "Epic", "Initiative" or "Story", which name a heading a Jira or Linear reader never sees. A literal work-tracking-system **value** (a filter matching type `Epic` in ADO) is the exception and stays as written.
- **Say unit and level, never "Teams and Portfolios".** An organisation has levels, and units on each level; the leaf unit
  generates throughput (glossary in ADR-270). This holds in documents and in code: name no new type, member, route, field or
  test after Team or Portfolio, and build nothing that differs for the two. What a user reads shows the organisation's own
  word for the level. Existing names are cited as they are; code you touch moves towards unit and level.
- **Anything that shows data is designed with the `visualization` skill.** A chart, widget, metric tile,
  forecast view, report page, or the help text and docs that explain one: load
  `.claude/skills/visualization/SKILL.md` before sketching, and answer its review checklist in the
  sketch. It holds what we took from Storytelling with Data, The Big Book of Dashboards and #MakeoverMonday,
  and the Lighthouse decisions that override them, such as every axis being labelled.
- **Sketch any UI before building it, and ask.** Before a DELIVER slice (or a fix) that adds or changes
  something a user sees, show the maintainer a sketch of it (an ASCII mock of the layout, columns, controls
  and copy) and get a yes first. This holds in AFK mode too: collect the sketches up front while the
  maintainer is there, rather than shipping UI they have not seen. Prefer reusing an existing control or
  table style (`DataGridBase`, `ItemListManager`, the feature-list columns) over a new one, and say which
  one the sketch reuses.
  **When:** if the feature's slices touch anything a user sees, walk through the sketches with the
  maintainer at the **start of DELIVER**, one decision at a time with options, before the first
  acceptance designer is dispatched. The oracles pin copy and layout in tests, so a sketch reviewed later
  means rewriting the tests too, and the review tends to change more than the layout (it has merged and
  dropped slices, which changes what nwdes records). Record the outcome in `feature-delta.md` as a
  maintainer-decision block; a later slice then only re-sketches what that review left open.
- **Design for a slow connection: every new view has a loading look and a failure look.** At the
  **DESIGN** wave, any new or changed screen, chart or widget that fetches data answers two questions:
  what does it show while its data is on its way, and what does it show when the data cannot be loaded?
  Its sketches cover both states alongside the loaded one. Never show the previous answer as if it were
  current, an empty area that looks like "no data", or a value the reader cannot tell is stale. Reuse
  what exists rather than inventing a new look: `WidgetShell`'s `status` (dimmed under a small spinner
  when there is something to dim, a lone spinner when there is not, and the could-not-load message) for
  dashboard widgets, and keyed TanStack queries so a late answer for an old request never lands. The
  acceptance designer then pins both states, and E2E page objects wait for `data-widget-status="ready"` rather than mere
  visibility. Check it by hand with the browser throttled to a slow connection.
- **The acceptance designer writes no nWave scenario tags into the code.** The acceptance-designer's mandate tags every
  scenario (`@us-02b`, `@slice-02b`, `@kpi-OUT-…`, `@contract-shape:…`, `@walking_skeleton`,
  `@driving_port`, `@error`, `@real-io`, `@US-01`, `@BUG-…`). That assumes Gherkin files a runner filters
  on; here they would be comments or title prefixes on Vitest, NUnit and Playwright tests that no tool
  reads, and the story and slice ids point at feature documents that get archived. Keep any such
  classification in the feature workspace, and tell every acceptance-designer dispatch so, and every
  reviewer that an untagged scenario is correct here. The Playwright title tags the package scripts
  filter on (`@screenshot`, `@auth`, `@rbac`, `@proxyauth`) are real and stay.
- **New backend acceptance scenarios drive the application-service port.** A test starts a host only as a named
  skeleton or a wire contract; `TestHostUseGuardTest` names any other type that does, and says what to do instead.
- **Test-writing guidance.** How Lighthouse writes tests, on both stacks, is the skill
  `.claude/skills/test-writing/SKILL.md`, with one half per stack in its `references/` folder.
- **The acceptance designer, the crafter and reviewers load the test-writing skill first.** Every DELIVER dispatch,
  the acceptance designer's and every reviewer's included, tells the agent to read that skill and the half for its stack with `ctx_read` in full mode and
  `fresh=true`, and to quote the last line of each file back. Tell every acceptance-designer dispatch so.
- **Improve the tests you touch.** When a change touches a test class, on either stack, it leaves the class better
  than it found it. On the backend, the rows it touches move down to the service port or to unit level, so a line
  comes off `HostUsersStillToMove`. On the frontend, a test moves down a layer the frontend half allows. The skill
  carries the how.
  **Container tests too:** when a change touches a store or its "same on both databases" test, drop the rows whose
  answer cannot differ between SQLite and Postgres (find by id, exists, read all) once a cheaper test proves them. Keep
  what can differ: sorting, text comparison, dates, limits, concurrency and migrations. A new store gets only those rows.
- **A feature starts by looking at the expensive tests in its area.** "Tests you touch" only fires when a test file
  is edited; a feature that changes a subject without editing its slow tests would never look at them. So at DESIGN
  (at the start of DELIVER at the latest), list the slow tests whose subject the feature will change and plan their
  move down. Record the list and the plan in `feature-delta.md`; the finalize checklist checks every entry.
  - **Backend:** the host-starting test classes, with their cost from the latest CI `test-timings-backend` artifact.
    They move inside the slice that changes the subject when it is cheap, otherwise in a test lane beside the next
    slice (one class per dispatch, in its own worktree, one writer).
    No new timings appear while the repository variable `LIGHTHOUSE_TEST_TIMINGS` is `off`; use the last run that has them.
  - **Frontend:** the slowest component test files (`.test.tsx`) of the screens the feature changes, with their cost
    from the latest CI `test-timings-frontend` artifact. The rules a slice touches move onto a function or hook, their
    tests move with them into a `.test.ts`, and one or two component tests stay to prove the wiring. Only what the
    slice touches: a feature is not a test clean-up.
- **Every test earns its place, and the fast lane comes first.** No test that cannot fail or adds nothing: each new
  test, or row of one, must be able to fail for a real defect, shown by a deliberate break that makes it fail (then
  restored) or by the mutant it kills. A row that only repeats what another test or rule already proves is not added,
  and an existing one found like that is deleted. New tests start no web host and no container (unit, model, IL rule,
  or the in-process SQLite harness); the long-term goal is to move as much as possible into the fast lane and retire
  the integration tests. Put this in every DELIVER dispatch's `--root-context`, and have every reviewer name any test
  that cannot fail or adds nothing, and any touched host test that could have moved down.
- **DESIGN ends with an architecture summary for the maintainer.** When a DESIGN wave finishes (in AFK
  mode too, as part of the wave-done update), post a short, high-level summary in chat, so the maintainer
  can learn from it and keep up:
  1. **The feature's shape in hexagonal terms.** Cover the driving adapters, the application services and
     ports, the domain (Models) pieces, and the driven adapters (trackers, persistence). Mark each one new or
     modified, name any new external call, and say what stays unchanged. Include a small ASCII diagram.
  2. **The design patterns that were weighed.** Examples: the SOLID principles at play, domain events,
     outbox, unit of work, value objects, strategy, optimistic concurrency, a JSON column versus a child
     table. Say which were chosen and which were rejected, with one line of why for each.

  It is a learning aid, not a replacement for `brief.md` or the ADRs.
- **DELIVER starts by agreeing the rigor profile, and every dispatch honours it.** nWave 4 dropped its
  profiles (`nw-rigor` now only records models); Lighthouse keeps its own names. At the start of DELIVER,
  propose one per slice and get the maintainer's yes, and record it in `feature-delta.md`:

  | Profile | Crafter, acceptance designer, architect | Reviewers |
  |---|---|---|
  | `standard` (most frontend and plain backend work) | `sonnet` | `haiku` |
  | `thorough` | `opus` | `sonnet` |
  | `exhaustive` (very little) | `opus` | `opus` |

  Pass `model` explicitly on every agent dispatch. nWave 4's agents pin `model: claude-opus-5`, so a dispatch
  without `model` runs on Opus whatever the profile says. EXAMINE (`nw-user-examiner`) uses the reviewer model.
  The project's own gates (mutation testing per feature, the AFK reviews) run under every profile.
- **A first review is full; the review of a fix is focused.** The first review of an oracle, a slice or the whole
  candidate goes to a fresh reviewer and covers everything. After a rejection, continue the **same** reviewer
  (`SendMessage`) and have it judge only the diff since its last verdict, what that diff can affect, and its open
  findings. It does not read the skills again, and it runs again only the tests whose files or production code
  changed. In nwdes it repeats its earlier answers for the new commit and says that they come from the earlier round.
  Go back to a full review with a fresh reviewer when a fix changes the design or a large part of the tests or the
  code, or when the earlier reviewer cannot be continued. The whole-candidate review at the end stays full: it
  catches what a focused round cannot see.
- **Share the slice table once the slices are recorded.** As soon as the feature's slices are set in nwdes (in AFK
  mode too), post a short table in chat: one row per slice, with its id and what it delivers in plain words. No
  test names. If a slice is later split or added, say so and post the updated table.
- **Inside a slice, work on the fast loop; the full gates run later.** Red, green and refactor use
  `pnpm test:fast --changed` (`pnpm test --changed` after a component edit) and
  `Lighthouse.Backend/Test-Fast.ps1 -Changed`, which builds first, plus the slice's oracle test, whatever its tier. Ask
  with `-Changed -WhatIf` first: a run of the whole fast set or of `Architecture` takes the heavy-run lock, a run of a few
  classes does not. The full
  gates under "Quality Gates" run once per slice (or fix), when it is ready. A clean fast loop never
  replaces them.
  **After small fixes the full suite does not run again.** A fix from a review, a mutation round or a rebase gets the
  tests it affects plus `pnpm build` and `dotnet build`; CI runs the rest after the push. Run the full suite again only
  when a fix changes something widely shared or a large part of the slice, and say which of the two it is.
  **Run the pre-push gates beside EXAMINE.** Once the whole-candidate review has accepted the candidate, start
  the full gates (`dotnet build`, the filtered `dotnet test`, `pnpm test`) as a background job while the examiner
  works; do not wait for EXAMINE first. Do this when no other heavy run is going and no `pnpm build` is due during
  the backend run (it rewrites the backend `wwwroot`). Commit nothing while EXAMINE runs, not even docs: its
  verdicts hold only for the commit it was built on, and a moved HEAD refuses its close. If EXAMINE then changes
  code, re-run the gates it touches.
- **Each Epic ships on its own.** When DISCUSS splits a feature into several Epics, each one must be
  deliverable and releasable alone: finished, it adds something valuable to at least some users, even if
  no other Epic of the split ever ships. Order the slices Epic by Epic, so one Epic is completed before
  the next starts; do not interleave slices across Epics. A dependency between sibling Epics is allowed
  only in one direction (a later Epic builds on an earlier, finished one), never as a slice of one Epic
  waiting on a slice of another. If the value only appears once two Epics are both done, they are one Epic.
- **A new feature Epic first checks the improvement backlog.** At its DISCUSS (DESIGN at the latest), run
  `/continuous-improvement before <epic-id>`: it lists the open items of the Epics tagged `Continuous
  Improvement` that touch the same code and are worth doing before or during the feature (refactoring the
  structure the feature would otherwise build on). Present them to the maintainer with the recommendation;
  a chosen item runs as its own improvement item, not inside the feature's commits.

### Commits & Shared Contracts

- Conventional commits with scopes: `feat(payment): …`, `fix(user): …`, `refactor(order): …`, `test(payment): …`. Refactor commits separate from feature commits.
- Before editing a shared contract (DTO, API payload, cross-cutting interface): grep for usages and extend the relevant test factory/builder first to bound the blast radius.
- DRY = don't repeat *knowledge*, not code. Don't abstract structurally-similar code that represents different business concepts (e.g., `validatePaymentAmount` and `validateTransferAmount` may look identical but evolve independently).
- **Comments are rare, and they are written for a stranger.** Write one only when the *why* cannot be read off the code — then say the why itself, in plain language, in a line or two. The test is: someone opening this file cold, with no other tab open, must get the whole point from the comment alone.
  - **Never cite an internal reference as the explanation.** `A2`, `DT5-1`, `DDD-5`, `AC-5.2`, `SA-2`, `D8` and friends name sections of feature documents that get archived; `ADR-134` names a file nobody has open. A reader six months from now cannot resolve any of them, so a comment built on one explains nothing. Write the reason, not the pointer to it.
  - Never narrate what the code does, restate a decision already in the commit body, or leave a running commentary of alternatives considered.
  - **The one exception is a narrow suppression.** `#pragma warning disable <RULE>` must carry its justification inline, because that is where a reviewer reads it — still in plain language, and an ADO item number (`Bug #5567`) is fine there since it resolves to something a human can actually open.
  - Long rationale belongs in the commit message, where it is versioned, searchable, and attached to the change that needed it.
  - When you touch a file carrying comments that break these rules, fix them as you go; don't open a separate cleanup pass for it.

### EF Migrations

- Use the existing `CreateMigration` PowerShell script to generate EF migrations across all supported database providers — do not invoke `dotnet ef migrations add` directly.

## Running Lighthouse Locally

Start the backend with `Lighthouse.Backend/Start-DevServer.ps1`. It keeps the dev key ring outside the
repository, where `git clean -xfd` and worktrees cannot throw it away — and a lost ring is what leaves
stored credentials unreadable. A bare `dotnet run` is fine too; it keeps its ring in `dev-keys/` inside
the project directory, which those destroy. Never point a key store at `data-protection-keys`: that name
is the legacy store the app carries over and compares against, and a ring there collides with the one the
test suite mints in `keys/`. `/run-dev` (`.claude/commands/run-dev.md`) carries the mechanism and the
recovery paths, including the `FATAL: Two key rings were found` signature a pre-2026-08-31 checkout still
triggers.

## Quality Gates (CI parity)

A change is **not done** until every gate below passes locally. CI enforces them; failing them wastes a CI cycle.

### Frontend (`Lighthouse.Frontend/`)

- `pnpm test` — must pass. This is the baseline prerequisite; nothing else counts as done while tests are red.
- `pnpm test:fast` runs only the logic tests (`.test.ts`), and `pnpm test:fast --changed` only those an edit
  affects. It cannot see a component's `.test.tsx`, so after a component edit run `pnpm test --changed` instead.
  Neither is a gate: they are for a quick answer while working, and `pnpm test` stays what "done" means.
- Run tests through the package scripts, for a few files too (`pnpm test src/pages/Settings`), never `pnpm vitest` directly.
  `src/generated` (the GraphQL types) is gitignored and the scripts generate it first. In a fresh worktree, after
  `pnpm install`, a bare `vitest` fails whole test files on the missing import, which looks like a broken baseline and is not.
- **Never link `node_modules` into a scratch copy of the frontend.** `pnpm test` there rewrites the links of the shared folder, and
  they break once the copy is deleted: hundreds of tests fail because `vi.mock` no longer applies, and `pnpm build` cannot resolve
  a package. Try a deliberate break in place and undo it. Repair: delete that checkout's `node_modules`, then
  `pnpm install --frozen-lockfile`. Say this in every dispatch that runs frontend tests, the reviewers' included.
- `pnpm build` — must complete with zero errors and zero warnings (runs `tsc -b` then `vite build`).
- Biome — zero errors and zero warnings on `./src`. `pnpm build`'s `prebuild` runs `pnpm biome check --write ./src`, so a clean `pnpm build` implies a clean Biome check (and may have rewritten files — check `git status` afterwards).

### Backend (`Lighthouse.Backend/`)

- `dotnet build` — must succeed with zero warnings (`TreatWarningsAsErrors` makes any warning a failure, but verify locally before pushing).
- `dotnet test` — all NUnit suites green. **Exclude the live-connector categories unless you are
  actually changing a connector:**

  ```
  dotnet test --filter "TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
  ```

  Those tests talk to **real** Jira, Linear, Azure DevOps, ServiceNow and GitHub instances over the network.
  They do **not** skip when a credential is missing — they `throw NotSupportedException`, so a bare
  `dotnet test` either makes real API calls or reports failures that look like regressions and are
  not. The Linear API key is shared with CI, so repeated local runs can rate-limit (429) the next CI
  build, and only one of the resulting failures ever names the 429. Run the connector categories
  deliberately, when the connector is what you changed.

  **Every backend filter you write yourself ends with these five exclusions, narrow ones included**, for example
  `(FullyQualifiedName~Tests.Architecture)&TestCategory!=JiraIntegration&...`. Without them a narrow filter can reach a real
  tracker, and the architecture tests took about 10 minutes instead of under 2. Put an `|` list in brackets first.

  Never narrow a run to a bare `TestCategory=Integration`. It also selects every live connector test,
  and NUnit may run an `[Explicit]` probe it selects directly, one of which rewrites a recorded baseline.

  Failure signatures that are **environmental, never regressions** — but check which one you have,
  they are not interchangeable:

  - In a git worktree, exactly **2 Licensing** tests fail on the gitignored
    `valid_not_expired_license.json`. Absent from every worktree; copy it from the main checkout.
  - **10 failures in `ReleaseServiceTest`** (the unit class) under a parallel or loaded run are
    contention — re-running that class alone goes green.
  - **8 failures in `LighthouseReleaseServiceIntegrationTest`** (`InstallUpdate_SupportedPlatform_*`,
    "the update process never reached exit within 10 s") are **NOT** contention. They reproduce when
    the class is run alone on unmodified `main`; the fixture spawns a real update process. Do not
    "re-run alone to confirm" this one — it confirms nothing. The filter above excludes them.
  - `GetAllReleases_*` / `GetLatestVersion_*` failing with `Octokit.RateLimitExceededException`
    (`Limit: 60, Remaining: 0`) means repeated full runs exhausted the **unauthenticated** GitHub API
    quota. Another reason not to run the suite unfiltered in a loop.

- `Lighthouse.Backend/Test-Fast.ps1` runs only the fast tests, the ones that start no web host and no
  container, so it needs neither Docker nor a token and cannot reach a real tracker. It builds first.
  `-NoBuild` skips that and runs the last Debug build, so after an edit it tests the old binary and can give a
  false green. Like `pnpm test:fast`, it is for a quick answer while working: neither
  command is a gate, and the `dotnet test` run above stays what "done" means. Its filter is fixed in the
  script; use the script rather than cutting a filter down by hand, because `JiraWriteBackTest` and
  `AzureDevOpsWriteBackTest` write to a real tracker in their set-up for any test selected from them.
  Verified under `pwsh` on Linux only; Windows is unverified.
  While working, use `-Changed` (`-Since <commit>` for a whole branch): it runs the changed test classes or
  their folder, the whole fast set when that is not enough, and no test when no backend file changed. `-Changed -WhatIf`
  prints the choice with its reasons and runs nothing. A chosen run leaves out the architecture rules.

### Coverage (opt-in, both stacks)

CI collects no coverage, and the Sonar quality gate has no coverage condition. `pnpm test` and `dotnet test` are the
normal commands, in CI and locally. Collect coverage only for a specific reason, such as checking that a behaviour-free
rewrite did not lose any: `pnpm test:coverage` on the frontend and `Lighthouse.Backend/Test-Coverage.ps1` on the backend,
which leaves out the live-connector categories unless you pass your own `-Filter`.

### Long commands: every shell dies at 120 seconds

lean-ctx kills **any** shell command after about 120 s with exit 137: a foreground Bash call, a Bash
`run_in_background` job and a `Monitor` script alike. It looks like a hang or an out-of-memory kill and is
neither. Any test run, build or Stryker run that may take longer than a minute therefore goes like this, for
the main session and for every subagent:

1. Start it as a `ctx_shell` call with `run_in_background: true` and a `timeout_ms` (up to 3600000). Redirect
   its output to a log in the scratchpad and append the exit code: `<command> > <log> 2>&1; echo "exit=$?" >> <log>`.
2. Wait for it in rounds of `bash .claude/scripts/wait-round.sh <log>`: from the main session as a `Monitor`
   with `timeout_ms: 115000`; from a subagent as a plain `ctx_shell` call. Each round prints `done: exit=N`
   or `still-waiting`; on `still-waiting`, start the next round. Never `sleep` longer than a round.
3. Read the log when it says `done`, and only then.

A run that ended with exit 137 and no `exit=` line was killed by this limit, not by the tests: start it again
this way rather than reporting it as a hang. The kill takes the shell but not always its children: an orphaned `testhost.dll`
or Stryker process can keep running and slow the next run, so check `ps` for one and stop it first. A `FATAL: Authentication is enabled but
Authentication:AllowedOrigins is empty` line in a backend test log is printed on purpose by a test of that
start-up check, and is not the cause of anything.

### One heavy run at a time on this machine

Two heavy runs side by side slow each other down several times over and produce failures that are only load. So a
heavy run waits for its turn, whichever session, subagent or checkout starts it. Put this in front of the command:

```bash
bash .claude/scripts/heavy-run.sh <command>
```

It takes the lock `/storage/repos/Lighthouse/.nwave/heavy-run.lock` with `flock -o`, and lets the checkouts that this
checkout's `.nwave/afk.json` lists under `priority` go first (`/afk` asks for them on entry). A checkout without the
script calls `flock -o <lock> <command>` itself. Never put one inside the other: the run would wait for itself.

- **Heavy:** `Test-Fast.ps1` (with `-Changed` only when `-WhatIf` says the whole fast set or `Architecture`), the architecture tests, any backend filter with more than a few hundred tests, the full
  `dotnet test`, `pnpm test`, `pnpm test --changed` and Stryker.
- **Not heavy:** a focused run of a few classes or files, `dotnet build`, `pnpm build`, E2E on a throwaway instance
  (one worker), a StrykerJS run of at most 100 mutants, and a StrykerJS
  rerun narrowed to the files and lines of the survivors, whatever its size (both with `concurrency: 2`). When E2E goes red on a time limit
  beside a heavy run, run the named spec again.
- The `-o` is required: without it the compiler server inherits the lock and keeps it long after the run.
- Time spent waiting for the lock is waiting, not a hang. Run a large set once per committed step, not after every edit.
- Every dispatch's `--root-context` carries this rule word for word when more than one agent is working.

### Local test worker cap (both stacks)

`LIGHTHOUSE_TEST_WORKERS` sets how many workers `pnpm test` and `dotnet test` use. Unset or empty and not CI, each
runs with half the cores (at least one), so a second session or an IDE still has room. In CI (`CI=true`, any case)
and unset, nothing is configured and each tool keeps its own default. An explicit value wins everywhere, and a value
that is not a positive whole number fails fast (the frontend resolver throws; the backend prints "LIGHTHOUSE_TEST_WORKERS
must be a positive whole number").

- Frontend: `LIGHTHOUSE_TEST_WORKERS=N pnpm test`. `VITEST_MAX_WORKERS` and the CLI `--maxWorkers` beat the cap.
- Backend: `LIGHTHOUSE_TEST_WORKERS=N dotnet test ...`. Arguments after `dotnet test --` replace the cap for that run.
- Vitest IDE runs are capped (they load `vitest.config.ts`); NUnit IDE runners (Rider, Visual Studio) stay uncapped.
- The fraction lives in two places, the `LOCAL_WORKER_FRACTION` constant in `src/tests/testWorkers.ts` and the csproj; change both together.
- The cap is sized for one session at a time. Two parallel full-suite sessions can still exhaust memory.
- `dotnet build-server shutdown` releases the resident compiler server between runs; the next build restarts it.

### SonarQube Cloud (both stacks)

- CI runs SonarQube Cloud analysis on every PR. Do not introduce new issues of any severity (bugs, vulnerabilities, code smells, security hotspots) — the gate fails on new violations even if existing debt remains.
- Sonar rules are mirrored locally where a tool exists: `Lighthouse.Frontend/biome.json` and
  `Lighthouse.EndToEndTests/biome.json` (with their GritQL plugins), and `Lighthouse.Backend/.editorconfig`
  plus `Directory.Build.props` and `BannedSymbols.txt` (backend). The Sonar rules with no local equivalent
  are listed in `docs/ci-learnings.md`. Neither this section nor the ledger lists rules that a build already
  enforces.
- **The static checks are part of the refactor gate.** There is no pre-push lint hook: the last refactor
  pass of a slice or fix ends with `pnpm build` (Biome + `tsc`) for the frontend and E2E projects and
  `dotnet build` for the backend, and its findings are fixed right there, before review and push.
- If a Sonar rule conflicts with a deliberate decision, suppress narrowly at the call site with a justification, not project-wide.

<!-- BEGIN nWave-beta-section (managed by nwave-ai; do not edit) -->

## nWave (beta) — How to Work in This Project

Four routes are open to a Request:
- Spine waves (whole-feature default): wave gates, independent review and
  source-blind EXAMINE where applicable; durable authorities. Evolution retains
  lasting facts; integration closes delivered work.
- Host-led nwdes steps: the root runs roles with generated prompts; roles record typed
  values with kind verbs and close; nwdes writes the records, launches no model, and
  the host keeps no role reply. Public oracle before code. See nw-nwdes, nwdes --help.
- Express: one executor, steps recorded by nwexpress, independent review always (nw-express).
- Working directly: fastest; nothing attests the result.

The LLM chooses the route by what survives and the cost of late refusal,
and invokes the applicable waves. The final whole-candidate review and integration happen once per Request; per-slice reviews give early feedback, not final approval.
Each Request opens with the LLM's working S/M/L assessment and why; it never decides the route.
The LLM revises it as evidence changes and suggests the fastest route that
keeps what must survive; the user decides scope and trade-offs.
Working directly remains open when little must survive.
Human WIP limit: 4. Finish open work before starting new work.
One close receipt closes only that invocation: keep ready work moving; a refused close is unfinished work.
When a review or EXAMINE rejects work, or new work is ready, the Lane flow
of the nw-throughput skill holds what comes next.
Whichever route this Request takes, say which one.

| User wants... | Load / run |
|---|---|
| Validate a problem, compare directions, clarify jobs and journeys | `/nw-discover`, `/nw-diverge`, `/nw-discuss` |
| Architecture and reuse, operational constraints | `/nw-design`, `/nw-devops` |
| Public oracle, dispatch one Request | `/nw-distill`, `/nw-deliver` |
| Fix one observed defect | `/nw-bugfix` |
| Review an artifact or diff, reduce test noise | `/nw-review`, `/nw-optimize-tests` |
| Resume after an interruption | `git worktree list`; per lane `nwdes document read --kind feature --feature NAME --name handoff.json`; skill `nw-nwdes` |
| Parallel lanes, thin slices | `nw-swarm`, `nw-throughput`, `nw-product-value-slicing` |
| S/M/L evidence, splitting a Request | skill `nw-auto` |
| Anything else (methodology, routing, upgrade) | skill `nw-buddy` |

**Batch independent tool calls in one turn (one per turn is a violation); sequence only when one result feeds the next.**

### Asking the User a Question

Fixed shape, every time: **context** -> **recommendation** -> **options** (each
with its consequence/risk) -> one direct question. Real section headers and
bold labels — never a wall of text. User-facing output follows **ASD-STE100**
(Simplified Technical English).

Owner answer pending: independent ready work continues; only dependent work waits. Boundary and durable record: `nw-auto` §4.

- Disk: scratch only in an ignored `.scratch/` folder in the lane or workspace; it goes with the lane once declared disposable.
- Evidence is source in git, a receipt and a verdict; never a binary, a cache or a copy of a tree.
- One owner per build directory. Detail: skill `nw-throughput`.

### Communication

<!-- GENERATED:communication-rules START — source of truth: nwave_ai.platform.effective_config() (ADR-CFG-001 Slice 2 -- ~/.nwave/config.json + .nwave/config.json); do not hand-edit (docgen renders this region) -->
- Communication verbosity: **standard**
- Commit attribution: **enabled**
<!-- GENERATED:communication-rules END -->

### Privacy — Non-Negotiable

nWave stores workflow data locally and collects no telemetry. Jev, a remote question service, is on by default for supported questions and sends only permitted data classes; switch it with `"jev": "authorized"` or `"jev": "unauthorized"` in `.nwave/config.json`. `TYPESAFE_API_KEY` is only Jev's technical prerequisite, not its authorization ([PRIVACY.md](../../PRIVACY.md)). Feedback via GitHub Issues is welcome, never required.

<!-- END nWave-beta-section -->

