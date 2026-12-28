# Feature: story-6380-s07d-no-s107-on-services

Story #6380 · S07d Remove the remaining S107 suppressions on services · Epic #6508 (Thin services and controllers) · catalogue Epic #6264

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-24-s07d-remove-s107-on-services.md`](../epic-6264-modular-monolith/slices/slice-24-s07d-remove-s107-on-services.md)

DISCUSS: covered at Epic level; waves start at DESIGN.

DESIGN prepared 2026-12-26 at `7934adef2`, in a worktree, documents only. The maintainer decided the open questions the same day.

## Before DELIVER

1. Story #6378 is done: its last slices change `ForecastService` and `WriteBackTriggerService` (the metrics contract they call).
2. Read "Baseline" again against the code of that day. Read `ForecastService`, `WriteBackTriggerService` and
   `DemoBlockedHistoryBackfillHandler` again in full: #6378 changes them or changed them last.
3. Move the Story to Active (it is Next).

## Wave: DESIGN / [REF] Maintainer decisions (2026-12-26)

| # | Decision |
|---|---|
| M1 | Two nwdes features, A (four slices) and B (five slices), with the rigor in "Slices" |
| M2 | `ConnectionHealthService` is split here. Only one of its three jobs answers a screen |
| M3 | `RefinementViewQuery` is split here too, not left to #6965: all suppressions on services go now. This replaces "Left to the GraphQL move" in the brief |
| M4 | The slow tests of `SkipUnchangedForecasts` move in a test lane beside slice B2, not inside it |
| M5 | The suppression of S6960 on `ConnectionHealthController` stays, because the GraphQL rework changes the controllers anyway (2026-12-27). "No suppression is kept" is about S107 |

**No suppression is kept.** So no type needs the maintainer's yes for keeping one.

## Wave: DESIGN / [REF] Baseline (2026-12-26)

| Measure | Brief (2026-12-25) | Today |
|---|---|---|
| Types in scope | 11 | **10**. `BlockedCountSnapshotRecordingHandler` has no suppression any more |
| Files with a suppression, API included | not in the brief | **18**, listed in `WorkItemRefreshShapeArchUnitTest` |
| `WorkTrackingAuthStrategyFactory` | needs a split | Has **6** parameters; the rule allows 7. Tried: the build is clean without the suppression. Counter-check: `ApiKeyService` without its suppression fails the build |

| Type | Parameters | Lines | In scope |
|---|---|---|---|
| `WorkTrackingAuthStrategyFactory` | 6 | 40 | A1 |
| `ForecastRunPlan` | 10 (private constructor) | 218 | A1 |
| `ApiKeyService` | 8 | 344 | A2 |
| `ConnectionHealthService` | 9 | 263 | A3 |
| `OAuthService` | 10 | 369 | A4 |
| `WriteBackTriggerService` | 8 | 384 | B1 |
| `ForecastService` | 11 | 466 | B2 |
| `DemoBlockedHistoryBackfillHandler` | 9 | 212 | B3 |
| `DemoDataService` | 13 | 561 | B4 |
| `RefinementViewQuery` | 8 | 100 | B5 |

## Wave: DESIGN / [REF] The splits

Names are proposals after ADR-270 "Role names". New names say unit and level, never Team or Portfolio. Numbers in brackets are
constructor parameters.

### A1 `WorkTrackingAuthStrategyFactory` and `ForecastRunPlan`

- Factory: delete the suppression and the comment about where it has to stand. Nothing else.
- `ForecastRunPlan`: the private constructor takes the four inputs of `For(...)` and works the arrays out itself (4). No new
  type and no parameter object. The arrays read during a run stay as they are, so the run costs the same.

### A2 `ApiKeyService`: manage keys, check a key

- **Manage** (create, list, delete, read an asked limit): key repository, user profiles, permission store, database context,
  units, logger, time (7). Caller: `ApiKeyController`.
- **Check** a key that was sent: key repository, user profiles, logger, time, limit on slow checks (5). Caller:
  `ApiKeyAuthenticationHandler`.
- Who owns a key is one rule that both use: a function without dependencies in `Modules/Access/Domain`.
- `IApiKeyService` splits the same way.
- **Trap:** a key and its permissions are stored in one transaction. A limited key stored without its rows would be a full key.
  That code moves as one piece, with `ForgetWhatTheFailedCreateAdded`.

### A3 `ConnectionHealthService`: show, check, keep fresh

- **Show** the health of the connections: connections, verdicts, OAuth credentials (3). This is the part #6967 replaces.
- **Check** one connection and record the verdict: verdicts, connector factory, crypto, clock (4). It stays the only writer of
  verdicts (`ConnectionHealthSingleWriterArchUnitTest`).
- **Keep fresh**: the pass over stale connections: connections, cadence, clock, scope factory, logger (5).
- **Trap:** each connection in the pass gets a database context of its own, and the claim is taken inside the same guard as the
  check. One failed save must not end the pass for the others. What the scope resolves today is `ConnectionHealthService` itself;
  afterwards it is the class that claims and checks.

### A4 `OAuthService`: sign in, hand out a fresh token

- **Sign in**: start and complete: provider registry, connections, crypto, state token issuer, callback address, stored grant,
  logger (7). Caller: `OAuthController`.
- **Callback address**: service configuration, HTTP context (2).
- **Stored grant**: save a new grant, disconnect: credential store, time, logger (3).
- **Fresh token**: provider registry, connections, credential store, crypto, time, logger, refresh options (7). Caller:
  `OAuthBearerAuthStrategy`.
- **Trap:** the lock per connection is a field of the instance, and the instance is scoped. It protects the shared database context
  of that scope against parallel callers. The lock stays in the fresh-token class, and that class stays scoped.
- **Trap:** two constructors exist today, one without the refresh options. Keep the default options when nothing else is registered.
- **Trap:** tokens are handed to the store as plain text, because saving encrypts them.

### B1 `WriteBackTriggerService`: which mappings, which value

- **The value of a field** for one item (age, Cycle Time, size, forecast and start dates, format): blackout periods, clock (2).
- **Which mappings write**: license, items, SLE risk, forecasts, logger, structure, the value class (7).
- Rejected: one class per level. Nothing new may differ by level.
- **Trap:** one bad mapping is skipped and logged, and the others still write. The two catch blocks stay where they are.

### B2 `ForecastService`: how many, inputs, runs, the forecast of a unit

- **How many** (also the prediction of new items): created items, simulation, time, logger (4).
- **Inputs**: samples, Feature WIP and waits, and their fingerprint: leaf capacity, throughput, waits, simulation, logger (5).
- **Runs** of the simulation and their reports: simulation, time, logger (3).
- **The forecast of a unit**: Features, stored forecasts, fingerprints, units, inputs, runs, logger (7). `When` needs only inputs and runs.
- **Trap:** the order "mark the run, then save the forecasts" is what keeps an unfinished run from counting as current.
- **Trap:** the runs start on `TaskScheduler.Current` (`ForecastLaneTest`). A round in the background keeps its own threads.
- **Trap:** the same draws must give the same numbers. The recorded numbers (`NumbersStayTheSameTest`) stay untouched.

### B3 `DemoBlockedHistoryBackfillHandler`: which items, the history

- **Handler**: is it a demo unit, which items are blocked: leaf items, upper items, units, connections, blocked rule, history (6).
- **History**: spread the days, write spells and snapshots once: backdated spells, snapshots, clock, logger (4).
- **Trap:** the spells of an upper unit are written before the check for old snapshots, on purpose.
- The order of the event handlers stays (`DomainEventHandlerOrderPinTest`).

### B4 `DemoDataService`: scenarios, clearing, units, deliveries, votes

- **Scenario list**: no dependencies; a plain list.
- **Clear**: units, unit store, connections, connection store, levels (5).
- **Demo units**: unit store, demo factory, leaf capacity, size guess, refinement settings, levels (6).
- **Demo deliveries** with their history: deliveries, snapshots, clock (3).
- **Demo votes**: sizing log, clock (2).
- **Loading**: connection store, demo factory and the parts above (7), in today's order.
- Its rows in `WritesIntoAnotherContextsTable` and `PlatformLaneMembership` move to the new classes; the lists do not get longer
  in what they allow.

### B5 `RefinementViewQuery`: the view, the log of one item

- **The view** of a unit's refinement, and whether the unit refines at all: list, yardstick, sizing log, voter, stage rules, need,
  settings (7).
- **The log of one item**: units, settings, list, sizing log, voter (5). Caller: one action of `RefinementController`.
- `IRefinementViewQuery` splits the same way. #6965 later finds two questions, one per class.
- **Trap:** the log answers nothing for an item that is not on the unit's list. That check goes with the log.

## Wave: DESIGN / [REF] Slices

| Slice | What | Rigor (proposal) | Why |
|---|---|---|---|
| A1 | Auth factory, forecast run plan | standard | Small, no contract changes |
| A2 | API keys: manage, check | thorough | Security: sign-in and limited keys |
| A3 | Connection health: show, check, keep fresh | standard | Three clear groups of callers |
| A4 | OAuth: sign in, fresh token | thorough | Security, and a lock that depends on the lifetime |
| B1 | Write-back: which mappings, which value | standard | One class out of another |
| B2 | Forecast: how many, inputs, runs, a unit's forecast | thorough | The numbers users rely on, and threads |
| B3 | Demo blocked history | standard | Demo data only |
| B4 | Demo data | standard | Demo data only |
| B5 | Refinement: the view, the log of one item | standard | One method with its own caller moves out |

Each slice takes its file off `FilesSilencingTheParameterCountRule`. Taking the line off first is the failing test of the slice.
At the end the list holds the eight API files only.

Commits: a pure move and an edit are separate commits, and so are the test moves.

**Registrations:** the demo classes are registered in `Program.cs`. A change there makes the full integration suite run in CI, so
B3 and B4 are best pushed together.

## Wave: DESIGN / [REF] Slow tests to move

Costs from CI run 51981531690 (2026-12-26). "To move" means the class is on `HostUsersStillToMove`.

| Slice | Test class | Cost | Plan |
|---|---|---|---|
| A2 | `Slice17ClientVotesWithAnApiKeyTest` (4), `Slice09ClientNeedWithAnApiKeyTest` (1) | 3.0 s, 1.2 s | To move, only if the slice touches them; their subject is Refinement |
| A2 | `AccessTableStoresParityOnBothProvidersTests` (14, containers) | 26.2 s | Keep the transaction row; drop find-by-id and read-all rows once a cheaper test proves them |
| A3 | `Slice08HealthThatChecksItselfTest` (23) | 13.4 s | To move to the port |
| A4 | `OAuthControllerIntegrationTest` (12), `OAuthCallbackCsrfIntegrationTest`, `OAuthProviderAbstractionIntegrationTest` | 1.3 s for the first | To move; one wire contract stays for the callback |
| A4 | `OAuthCredentialReadsParityOnBothProvidersTests` (14, containers) | 53.2 s | Keep how tokens are stored; drop the plain lookups once a cheaper test proves them |
| B1 | `Slice01WriteBackCollectionTest` (9), `Slice04QuietWriteBackTest` (5) | 12.3 s, 6.7 s | To move to the port |
| B2 | `SkipUnchangedForecasts`, six classes (36) | about 140 s | To move in a test lane (M4); one skeleton stays |
| B2 | `Slice00OneForecastPerBatchScenarios` (7) | 20.1 s | To move in the same lane |
| B3 | `Slice05DemoPortfolioBlockedHistoryTest` (7), `Slice01DemoBackfillTeamHistoryTest` (5) | 9.7 s, 8.9 s | To move to the port |
| B4 | `DemoDataStateEnteredSeamIntegrationTest` (2) | 1.7 s | To move |
| B5 | `Slice02RefinementListTest` (15) | 9.2 s | To move to the port, with the rows of other Refinement classes that read the log of an item. The rest of those classes (settings, votes, cadence) is not this slice's subject |

Order inside a slice: the existing tests stay unmodified until the split is green, because they prove that nothing changed. The
moves follow in commits of their own. #6378 moves the metrics tests; they are not on this list.

## Wave: DESIGN / [REF] Overlap with other work

| Work | Overlap | What to do |
|---|---|---|
| #6378 (part B, running) | `ForecastService`, `WriteBackTriggerService`, and the tests of `RefinementViewQuery`, in its slice B3; it changed `DemoBlockedHistoryBackfillHandler` in B2 | Start after it. Feature A touches none of these |
| Epic #6707 (on `main`) | **No shared production file.** Its record says reports leave nothing for this Story | Its record also says this Story comes after the Epic; the files do not need that |
| Epic #6707, shared places | The lock for heavy runs, pushes to `main` | Ask on entry which session has priority |

## Wave: DESIGN / [REF] Cross-cutting answers

| Point | Answer |
|---|---|
| Behaviour | Unchanged: routes, answers, stored data, log texts |
| Contexts (ADR-270) | Access, Tracker connections, Forecasting, Flow metrics and the platform's demo data. No new concept, event or edge |
| RBAC | N/A: no gate changes; checking a key keeps its rules |
| UI, sketches, loading and failure looks | N/A: nothing visible changes |
| Database | N/A: no migration |
| Clients, website, docs prose, screenshots, release notes | N/A: behaviour-free |
| Architecture documents | `ARCHITECTURE.md` and ADR-270 where they name a class that is split |
| Mutation | Per slice, on the new classes; the score of the area does not drop |

## Wave: DELIVER / Maintainer decisions (2026-12-27)

| # | Decision |
|---|---|
| D1 | Start now, beside Story #6963 |
| D2 | Each slice is pushed once its full gates are green. B3 and B4 go up together |
| D3 | When `origin/main` moved before a push: merge it and build both stacks again. A conflict that is not trivial is a stop |
| D4 | Heavy runs of Story #6963 go first while ours wait. A run that is going is never stopped |
| D5 | Rigor as in "Slices", mutation testing after each slice |

Baseline counted again on 2026-12-27 at `05fc18cc9`: the same 10 types and 18 files. Since the design, only imports and calls
to the new metrics contract changed in `ForecastService` and `WriteBackTriggerService`.

## Wave: DELIVER / Maintainer decisions for part B (2026-12-28)

| # | Decision |
|---|---|
| D6 | Part B is pushed once, after its last slice, instead of per slice (replaces D2 for part B). The full gates run once, beside EXAMINE. A slice ends with the build, the fast and architecture tests, its declared commands, the review and mutation testing |
| D7 | After each slice, look whether `origin/main` changed a file we split. It is merged once, before the push (D3) |
| D8 | Frontend tests that fail under load: only the failed files run again, never the full suite |
| D9 | Slice B3 is merged although its review record says rejected. The maintainer waived the last open point on 2026-12-28: commit `a6c98b9a2` is typed `docs` and also changes one failure message in a test. The other open point, a missing command line, is in the craft record since. The whole-candidate review looks at B3 again |
| D10 | Slice B5 adds a narrow suppression of S6960 on `RefinementController` (maintainer, 2026-12-28), for the reason of M5: the view and the log of one item are one resource, and the GraphQL rework changes the controllers anyway |
| D11 | The fast tests are not run a second time for slice B4 (maintainer, 2026-12-28). On `6922c8e5d` 18133 of 18134 passed. The one failure was a forecast test with fresh random draws, missed by chance (about 1 run in 400); its draws are pinned since, and the classes concerned pass. An exception to D6 for B4 only |
| D12 | The fast tests are not run a second time for slice B5 either (maintainer, 2026-12-28). On `03b90f9b8` 18147 of 18148 passed, slice B4 included. The one failure was a guard: a new port test set up its unit without the shared builder. The fix changes tests only, the classes concerned run again, and the full `dotnet test` before the push covers the rest. An exception to D6 for B5 only |
| D13 | The renewed oracle approval of slice B2 stays rejected, and the maintainer waived it on 2026-12-28. Its reviewer found that no test checks that the forecast code is split by job (promise P5), and that the promises carry no numbers. No assertion was lost since the first approval, which was accepted. The design leaves the split by job to the reviewers, so the whole-candidate review judges it explicitly |

## Wave: DEVOPS / [REF] Answers

- Platform risk: none. No configuration, deployment or start-up change.
- Usage data: N/A, because nothing a user can do changes.

## Checklist

- [x] Baseline counted again at the start
- [x] No parameter object and no `[FromServices]`
- [x] The list in `WorkItemRefreshShapeArchUnitTest` is shorter by one or two files per slice and never longer
- [x] Existing tests unmodified until each split is green, apart from set-up code that builds the split class
- [x] Every row of "Slow tests to move" has an outcome (evolution records of part A and part B)
- [x] Mutation recorded per slice
- [x] Architecture documents updated in the same change
- [x] Improvement log of the catalogue written at the close

## Wave: DELIVER / Part A is done, how to go on with part B (2026-12-27)

Part A (A1 to A4) is on `main`. The maintainer stopped before part B on 2026-12-27 ("only A"), so the Story stays Active.
Record of part A: `docs/evolution/story-6380-a-no-s107-access-and-connections/evolution.md`.

**Part B starts from here:**

1. Decided already: the splits B1 to B5 above, M1 to M5, the rigor per slice, B3 and B4 pushed together. No question is open.
2. The nwdes feature `story-6380-b-no-s107-forecast-and-demo` has its promises, five slices and ten fixed expectations. It lies in this
   repository under `docs/feature/`. Its design is **not** recorded yet: the solution architect is the next role.
3. Count the baseline again: the list `FilesSilencingTheParameterCountRule` holds 13 files, five of them services.

**What part A taught, for the slices of part B:**

- All slices change one line of the same list file, so each slice renews the approval of the earlier oracles before the candidate review.
- A support file that is approved is never edited again: it names neither the old class nor a new one.
- A law must not be proven by a test file that its own slice renames.
- Name a shared test set-up file as a target in the design, or the slice review refuses it.
- Record the craft runs on the commit, not on uncommitted changes.
- Compare each moved method with the original line by line before the commit; it took minutes and showed every split to be a pure move.
