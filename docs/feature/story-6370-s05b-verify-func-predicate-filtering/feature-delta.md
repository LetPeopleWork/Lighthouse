# Feature: story-6370-s05b-verify-func-predicate-filtering

Story #6370 · S05b Verify in-memory filtering via `Func` predicates; fix if confirmed · Epic #6507 (Narrow
persistence access: repositories by role)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-14-s05b-verify-func-predicate-filtering.md`](../epic-6264-modular-monolith/slices/slice-14-s05b-verify-func-predicate-filtering.md)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-3, D-6264-4); waves start at DESIGN.

**Maintainer, 2026-11-29:** Epic #6507 is the next improvement Epic. All its open Stories go to Next, S05b first.
Because Epic 6474 is in flight (feature A, slice 03 parked on `wip/epic-6474-feature-a-s3`) and changes the Team
and Portfolio repositories, S05b runs **measure first** and **stops before any signature change**. The maintainer
then decides: fix now (and rebase the 6474 branch onto it, with their OK) or after 6474 feature A has landed.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (dependency graph `S05a ==> S05b..S05f ==> S05g`) · How to pick up a Story · Stories → S05b,
  S05c–e, S05g · Cross-Cutting Impact Checklist · Outcome KPIs + guardrails (KPI 4, KPI 12) · Wave Decisions ·
  Risks 2, 4, **6** (S05b may change runtime cost; results must stay identical) · Improvement log (S05a: the
  `GetAllByPredicate` guard; S05f: parity classes proving reads equal on SQLite and Postgres).
- ADR-163 (repository conventions; S05g generalises it). ADR-268 (ratchet convention).
- Epic 6474 DESIGN, `docs/feature/epic-6474-one-structure/feature-delta.md` "Domain Model — Epic 6264 re-cut":
  S05c/S05d collapse into `IUnitReader`/`IUnitStore` (slice 03).
- Prior art: `IUsageDataConsentRepository` stays off `IRepository<T>` partly because `GetByPredicate` filters in
  memory (its summary says so).

## Wave: DESIGN / [REF] DoR re-run (2026-11-29)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | `GetByPredicate(Func<T,bool>)` calls `DbSet.SingleOrDefault(predicate)`; a `Func` binds to `Enumerable.SingleOrDefault`, which suggests every row is loaded. `Exists(Func)` goes through it. `FeatureRepository` overrides it with `AsEnumerable()` over its includes. |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | Real call sites in the re-count below (credentials, features, snapshots, verdicts, Team/Portfolio `Exists`). |
| 4 UAT | PASS (catalogue) | Three AC in the brief, all observable (generated SQL or row counts). |
| 5 AC from UAT | PASS | AC map to the brief's hypothesis and its "disproved if". |
| 6 Right-sized | PASS | Size S for the measurement; the fix is sized at the hold (verify first, fix second). |
| 7 Technical notes and cross-cutting | PASS | Catalogue checklist; re-answered at DESIGN. |
| 8 Dependencies | PASS | Soft: S05a #6369 Closed. Overlap: Epic 6474 slice 03 (Unit ports), handled by the measure-first stop. |
| 9 Outcome KPIs | PASS | KPI 12 (mutation) if code changes; the evidence record otherwise. |

## Wave: DESIGN / [REF] Baseline re-count (old → new, 2026-11-29)

| Measure | Brief / catalogue | Today |
|---|---|---|
| `Func` members on `IRepository<T>` | `GetByPredicate`, `Exists` | Same two (`Services/Interfaces/Repositories/IRepository.cs:16`, `:30`) |
| Implementation | — | `RepositoryBase.GetByPredicate` → `DbSet.SingleOrDefault(predicate)`; `Exists(Func)` → `GetByPredicate(...) != null`; `FeatureRepository.GetByPredicate` → `GetFeatures().AsEnumerable().SingleOrDefault(predicate)` |
| `.GetByPredicate(` call sites (production) | — | **35** in **19** files (grep) |
| `.Exists(x => …)` call sites (production) | — | ≤ **32** in ≤ 17 files (grep; includes `List<T>.Exists`, DESIGN counts the repository ones exactly) |
| Callers named after a repository variable | — | credentials 5, features 4, snapshots 2, process-behaviour snapshots 1, verdicts 1, optional features 1, `teamRepository.Exists` 1, `portfolioRepository.Exists` 1 (the rest use other variable names) |
| `GetAllByPredicate` allow-list (KPI 4, for context) | 13 (S05f) | **13** files, unchanged |
| Test files naming `GetByPredicate` or `.Exists(` | — | 197 (mostly Moq set-ups; a signature change rewrites them, which matters for the 6474 conflict) |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTO shapes, serialized responses, UI pixels and topologies unchanged. Existing API, E2E and response tests stay green unmodified, apart from tests that move along with their code. Same rows and order for every caller.
- [ ] **Ratchet in the same change**: if a fix lands, a rule stops new `Func` predicates on repositories (inline list, never loosened).
- [ ] **Moves separate from edits**.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code** (only if code changes).
- [ ] **Architecture docs in the same change**: `ARCHITECTURE.md` §8 records the finding (confirmed or refuted).
- [ ] **Payoff measured where claimed**: if confirmed and fixed, measured before and after on the restored production-like dev database.
- [ ] **No user-facing release notes** unless the maintainer says so.
- [ ] **Terminology**: names follow ADR-270's glossary.
- [ ] **Cross-cutting re-check**: RBAC, Lighthouse-Clients, Website, usage-data event, UI sketch, each answered with no silent N/A.
- [ ] **Evidence on both providers**: SQLite and Postgres (shared container, fresh database per case); EF InMemory translates nothing.
- [ ] **Stop before any signature change** and hand the fix-or-wait decision to the maintainer (Epic 6474 overlap).
- [ ] **ADR number from `origin/main`** at write time, if an ADR is added.

## Wave: DESIGN / [REF] Context-map placement (2026-11-29)

- **Contexts touched**: none change. Slice 1 adds one test and no production code. The `Func` members live in the
  shared persistence layer (`Services/Interfaces/Repositories`, `Services/Implementation/Repositories`). Their callers
  sit in Flow metrics (snapshots, blocked transitions), Work items (Features, blocked transitions), Tracker integration
  (credentials, verdicts), Organisation set-up (settings, terminology, optional features) and Platform (usage-data switch).
- **New terms / concepts**: none. No new glossary word.
- **Domain events**: publishes none, reacts to none differently.
- **UI surface**: none.
- **ADR-270 / `ARCHITECTURE.md` edits**: ADR-270 stays as it is. `ARCHITECTURE.md` §8 gets one finding line at finalize
  (see "SSOT edits pending").
- **Improvement backlog check**: this Story is itself an improvement item under #6507, not a new feature Epic: N/A, stated.

## Wave: DESIGN / [REF] Evidence from the design-time measurements (2026-11-29, ROOT = this worktree)

Code facts: `code-fact` is refused by this session's shell allowlist, so the counts come from `grep` and a small Python
script over the worktree (lexical, `noisy` grade). Limits of the count method: it finds a call written as
`<name>.GetByPredicate(`; it maps `<name>` to a type by the nearest declaration `<Type> <name>` in the same file. It
would miss a call through a delegate, through reflection or through a property chain. All 35 sites mapped to a type,
none stayed unmapped.

| # | Finding | Consequence |
|---|---|---|
| E1 | **Confirmed at the compiler level.** The call shape of `RepositoryBase.GetByPredicate` (a `DbSet<T>` and a `Func<T,bool>` argument, `.SingleOrDefault(predicate)`) compiles to a call of `System.Linq.Enumerable::SingleOrDefault(IEnumerable<T>, Func<T,bool>)`. The IL was read with `System.Reflection` (`Module.ResolveMethod` on the call token). `Queryable.SingleOrDefault` takes an `Expression<Func<>>`, and a `Func` value cannot become one, so `Queryable` is not applicable. | The hypothesis is true by the language rules, not by an SQL trace alone. |
| E2 | **Confirmed by SQL, SQLite, EF Core 11.0.0.** Probe `Func` form: one statement `SELECT "r"."Id", "r"."Key" FROM "Rows" AS "r"`, no `WHERE`, and **5 of 5 rows tracked** by the change tracker. Probe expression form: `... WHERE "r"."Key" = 'k3' LIMIT 2`, **1 row tracked**. | Every lookup also puts the whole table into the change tracker. Nothing was seen on Postgres at design time. The binding is a compile-time fact and does not depend on the provider (E1); slice 1 observes it on both providers. |
| E3 | The versions in the S05f record (EF Core 10.0.14, Npgsql 10.0.3) are old. `Lighthouse.Backend.csproj` now pins EF Core 11.0.0 and `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0. | The probe used 11.0.0. |
| E4 | `FeatureRepository.GetByPredicate` = `GetFeatures().AsEnumerable().SingleOrDefault(predicate)`. `AsEnumerable()` ends the query before the filter, so all Features are read with Portfolios, FeatureWork→Team, Forecasts→SimulationResults, StartForecasts→SimulationResults and DependsOnReferences (split queries), and tracked. `GetAllByPredicate` of the same class already uses `Expression` and translates. | The override is the most expensive case: whole table, whole graph, then one row is kept. |
| E5 | `Exists(Func)` = `GetByPredicate(predicate) != null`, so it takes the same path, on `FeatureRepository` too. | Evidence for `GetByPredicate` also covers `Exists(Func)`. |
| E6 | **Exact call-site counts** (production project `Lighthouse.Backend` only). `.GetByPredicate(`: **35 sites in 19 files**. `Exists(Func)` on a repository: **2 sites in 1 file**, both in `API/WorkTrackingSystemConnectionController.cs` (line 168 `teamRepository`, line 169 `portfolioRepository`). The other `.Exists(` hits in production are `List<T>.Exists`, `File.Exists`, `Directory.Exists`, and the `Exists(int id)` overload (9 sites, not a `Func`). | The earlier "up to 32" was mostly `List<T>.Exists`. The real total is 37 repository `Func` sites. |
| E7 | **By repository type** (the 35): `IRepository<AppSetting>` 7, `IRepository<OptionalFeature>` 5, `IRepository<OAuthCredential>` 5, `IBlockedCountSnapshotRepository` 4, `IFeatureRepository` 4, `IWorkItemBlockedTransitionRepository` 3, `IProcessBehaviorSnapshotRepository` 2, `IPercentilesOverTimeSnapshotRepository` 2, `IWithinSleSnapshotRepository` 1, `IRepository<TerminologyEntry>` 1, `ConnectionHealthVerdictRepository` 1. **By table size**: tables that grow with usage (Feature graph 4, four snapshot tables 9, blocked transitions 3) = **16 sites**; small settings-like tables (AppSetting 7, OptionalFeature 5, OAuthCredential 5, TerminologyEntry 1, verdict 1) = **19 sites**; Team and Portfolio `Exists` = 2 sites. | The 16 growing-table sites are where a fix pays. The other 21 are small tables. |
| E8 | Only one repository overrides the members: `FeatureRepository.GetByPredicate`. No repository overrides `Exists(Func)`. Implementations of the members: `RepositoryBase<T>` and that override. | Two code paths to observe: the base and the override. |
| E9 | **Translatability of the 37 predicates**: all are inline lambdas that compare mapped columns with `==` to a captured value or `null` (`Key`, `ReferenceId`, `WorkTrackingSystemConnectionId`, `OwnerId`, `OwnerType` enum, `MetricType` enum, `Horizon`, `RecordedAt` as `DateOnly`, `WorkItemId`, `LeftAt == null`), joined by `&&`. **No call site was found that would not translate.** No site passes a `Func` variable. `GetAllByPredicate` already translates the same shapes (`GetLatestAtOrBefore` uses `RecordedAt <= date`). No `HasQueryFilter` and no collation setting exists in the model; the only `HasConversion` calls are on collection and settings columns, none on a predicate column. | The expression signature should compile at every call site without edits. Slice 1 does not prove translation of each predicate; a fix would need a per-site parity test (see F1). |
| E10 | Tests: **43 test files** name `GetByPredicate` (93 mentions); 1 file stubs `Exists(It.IsAny<Func<...>>())` and 1 more calls `repository.Exists(lambda)`; the union is **44 files**. The "197 files" of the baseline counted every `.Exists(` and so included `List<T>.Exists`. | A signature change touches about 44 test files, not 197. Moq set-ups that name `It.IsAny<Func<T,bool>>()` change type; stubs that run the predicate need `.Compile()`. |
| E11 | **6474 overlap, measured.** The branch name `wip/epic-6474-feature-a-s3` is not a ref in this clone; its commit `6ed82215f` is contained in local `main`. Local `main` is **20 commits ahead of `origin/main`** (81 files, unpushed). Of the 81 files, **none** is `IRepository.cs`, `RepositoryBase.cs`, `FeatureRepository.cs`, `TeamRepository.cs`, `PortfolioRepository.cs` or `WorkTrackingSystemConnectionController.cs`. Ten files that name `GetByPredicate` or `IRepository<Team|Portfolio>` do change there (four controllers, `Program.cs`, five tests), none of them as a `GetByPredicate` edit. | Today the conflict surface is small. The risk is the slice 03 work still to come, which is expected to edit the Team and Portfolio repositories. The numbers are for local `main` at 2026-11-29. |
| E11b | **Correction to E11 (host, 2026-11-29).** The 20 commits on local `main` are Epic 6474 slice 3 (merged from `wip/epic-6474-feature-a-s3`, then continued; the remote branch is gone). They also change the four Flow metrics snapshot repositories and their ports (`BlockedCountSnapshotRepository`, `PercentilesOverTimeSnapshotRepository`, `ProcessBehaviorSnapshotRepository`, `WithinSleSnapshotRepository`): one added remove-by-owner member each, additions only. | Slice 1 only calls the existing `GetByPredicate` on `BlockedCountSnapshotRepository`, so it does not collide. **F2 would**: its snapshot reads go into the same eight files, so F2's conflict rating is medium, not low, until slice 3 is pushed. F1 is unchanged. |
| E12 | Provider-test precedent: `Integration/Containers/FeatureListParityOnPostgresTests` (SQLite file plus `SharedPostgresContainer`, `IntegrationFixture`) and `Services/Implementation/Repositories/FeaturesWithReferenceIdsRelationalTest` (SQLite in memory, a `DbCommandInterceptor` that records statement text). Eight other test classes each hold a private copy of a command-recording interceptor. | Slice 1 reuses these shapes. The duplicated interceptor is a follow-up for the maintainer, not part of this Story. |

### Probe record (throwaway, outside the repository)

- Files: `/tmp/claude-1000/-storage-repos-Lighthouse/fce420d1-4f7e-403d-8c53-2f1b99a78f46/scratchpad/s05b-probe/s05b-probe.csproj` and `.../Program.cs`. Nothing was added to ROOT.
- Argv: `dotnet run --project /tmp/claude-1000/-storage-repos-Lighthouse/fce420d1-4f7e-403d-8c53-2f1b99a78f46/scratchpad/s05b-probe/s05b-probe.csproj 2>&1 | tail -25`
- Exit code: not captured (the output was piped to `tail`); the program ran to its last line, so it did not fail.
- Output (statement text shortened to the SQL):

```text
FUNC  tracked=5
  SELECT "r"."Id", "r"."Key" FROM "Rows" AS "r"
EXPR  tracked=1
  SELECT "r"."Id", "r"."Key" FROM "Rows" AS "r" WHERE "r"."Key" = 'k3' LIMIT 2
IL call: System.Linq.Enumerable::SingleOrDefault params=IEnumerable`1,Func`2
```

- Limits: SQLite only; a toy entity, not the Lighthouse model; EF Core 11.0.0. Not run: Postgres, `FeatureRepository`, the real call sites. Slice 1 closes those.
- No production file or test was built or run in ROOT. `dotnet build` was not run on the test project.

## Wave: DESIGN / [REF] Decisions

| # | Decision | Reason |
|---|---|---|
| D-1 | **Slice 1 is evidence only: one new test class, no production change, no signature change.** | The maintainer decided: measure first, stop before any signature change (Epic 6474 is in flight). E1 and E2 already confirm the hypothesis; slice 1 records it on both providers in a test that lives on `main`. |
| D-2 | **Slice 1 pins today's behaviour (the whole-table read) as recorded evidence. It does not pin the desired translated behaviour as a RED.** | (a) The project rule is green before push and no oracle left red on `main`; a RED kept for a fix the maintainer may postpone would sit on `main` for weeks. (b) An ignored or explicit test cannot fail, so it proves nothing. (c) An oracle for behaviour that already exists is correctly green (test mandate 4.2: already-satisfied behaviour stays green; there is no production change to make it red). (d) The pin is a tripwire: whoever changes the signature (this Story's fix, or Epic 6474 slice 03) turns it red in the same change and must flip it into the translated-form regression test, which is exactly the desired follow-up. Cost: the test records a defect, so a reader may take it as approval; the class summary says it records a known cost. |
| D-3 | **The test asserts observations, not a code shape**: the statements sent (text), the rows tracked afterwards, and the row returned. It asserts no mock call and no private member. | Observable through the public repository members; the same asserts hold on both providers. |
| D-4 | **A positive control in the same class**: `GetAllByPredicate(Expression)` on the same table must send a `WHERE` and track one row, on both providers. | Without it "no `WHERE`" could pass because the capture is broken. |
| D-5 | **The test layer is the repository adapter against a real provider**, not the application-service port. | The test-writing skill puts a business outcome at the port; this slice asserts no business outcome. It asserts what SQL an adapter sends, which a port scenario cannot see. EF InMemory translates nothing, so it cannot answer either. Starting no web host also keeps `TestHostUseGuardTest` untouched. |
| D-6 | **The fix is not designed to a decision here.** Three options are sketched below for the maintainer. | The maintainer decides at the hold. |
| D-7 | **No ratchet now** (see "Ratchet design"). | Nothing changes in production, so there is no number that went down. |
| D-8 | **Paradigm: object-oriented**, the repository's settled authority (`CLAUDE.md`, ports and adapters). The test class is a fixture class on NUnit, as its siblings are. | Preserved, not chosen anew. |
| D-9 | **Formal verification: not applicable, with reasons** (see "Formal verification"). | |

## Wave: DESIGN / [REF] Slice 1 design: the provider-backed evidence test

| Item | Design |
|---|---|
| Class | `RepositoryFuncPredicateReadsOnBothProvidersTests`, `[TestFixture]`, derives from `IntegrationFixture` (category `Integration`). |
| Location | `Lighthouse.Backend/Lighthouse.Backend.Tests/Integration/Containers/RepositoryFuncPredicateReadsOnBothProvidersTests.cs`, namespace `Lighthouse.Backend.Tests.Integration.Containers`. One type per file. |
| Reuses | `SharedPostgresContainer` (one container per class, `ConnectionStringToANewCreatedDatabaseAsync()` for a fresh database per case, `[OneTimeTearDown]` disposes it, as `FeatureListParityOnPostgresTests` does); `FeatureOrderingTestHelper.FollowingTheTracker()`; `FakeCryptoService`. SQLite: in-memory connection plus `EnsureCreated`, as `FeaturesWithReferenceIdsRelationalTest` does. Postgres: `EnsureCreated` on the fresh database (the parity class uses `MigrateAsync`; the crafter falls back to it if `EnsureCreated` is refused). |
| New | One private nested `DbCommandInterceptor` that records each statement text (`ReaderExecuting`). It is the ninth private copy of this idea; extracting the copies into one shared helper is a separate refactor and is listed as a question for the maintainer. |
| Parameter | `[TestCase(DatabaseProvider.Sqlite)]` and `[TestCase(DatabaseProvider.Postgres)]` on every test (a private enum), so each case reports on both providers. |
| Seeding, per case | At least 3 rows and the looked-up row is not the first or the last, so "read the whole table" and "read the matching row" give different counts. Snapshots: 5 `BlockedCountSnapshot` rows (distinct `OwnerId`). Teams: 3 `Team` rows (each with a connection). Features: 3 `Feature` rows with a Portfolio, a Team and forecasts, as the parity class seeds them. A fresh database per case; no state shared across cases. |
| Statements are cleared after seeding and after the tracker is cleared, so only the lookup is observed. | |

**The four cases (each runs on SQLite and on Postgres, so 8 test results):**

| Case | Stimulus (public member) | Observed, pins today | Falsifier: the test goes red when |
|---|---|---|---|
| 1 `Looking_up_one_snapshot_by_predicate_reads_and_tracks_every_snapshot_of_the_table` | `BlockedCountSnapshotRepository.GetByPredicate(s => s.OwnerId == 3 ...)` through `RepositoryBase` | returned row has `OwnerId` 3; exactly one statement; its text has no `WHERE`; tracked `BlockedCountSnapshot` entries = 5 (all rows) | the signature takes an `Expression` (a `WHERE` appears and 1 row is tracked), or the repository adds its own filter |
| 2 `Asking_whether_a_Team_exists_by_predicate_reads_and_tracks_every_Team` | `TeamRepository.Exists(t => t.WorkTrackingSystemConnectionId == id)` (the real call shape of the two production sites) | answer is `true`; no statement has a `WHERE`; tracked `Team` entries = 3 | same as case 1 |
| 3 `Looking_up_one_Feature_by_predicate_reads_and_tracks_every_Feature_with_its_whole_graph` | `FeatureRepository.GetByPredicate(f => f.ReferenceId == "SEARCH-1")` (the override) | returned Feature is `SEARCH-1`; no statement has a `WHERE`; tracked `Feature` entries = 3; the Portfolios and forecasts of the **other** two Features are tracked too (the graph, not only the root) | the override stops using `AsEnumerable()` (a `WHERE` appears) |
| 4 `Looking_up_snapshots_by_an_expression_sends_the_condition_to_the_database` (control) | `BlockedCountSnapshotRepository.GetAllByPredicate(s => s.OwnerId == 3)`, then `.ToList()` | one statement whose text contains `WHERE`; tracked entries = 1 | the capture stops seeing the filter (this guards the three pins) |

Assertion messages say WHAT (expected and actual), WHY and HOW. The one for cases 1–3, in plain words: "The lookup now
filters in the database. This test records the old read of the whole table. Turn its expectations into the
filtered form (`WHERE` present, one row tracked) and keep it as the regression test." The failure message names no ADO
item and no feature document.

- **Test layer and fit with the skill**: adapter layer, real provider, no host. No new web host starts, so
  `TestHostUseGuardTest.HostUsersStillToMove` is not touched.
- **Fast loop**: `Test-Fast.ps1` excludes container tests by design, so it does not run this class. The class runs
  by name (below).
- **Literal argv** (needs Docker for the Postgres cases, like its siblings):
  `dotnet test /storage/repos/Lighthouse/.claude/worktrees/precious-honking-creek/Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Integration.Containers.RepositoryFuncPredicateReadsOnBothProvidersTests"`
  (no live-connector category is selected, so the live-connector exclusion in `CLAUDE.md` is not needed).
- **Time budget** (design target, **not measured**; the crafter measures it): each SQLite case at most 0.5 s; the
  container starts once for the class, at most about 10 s; each Postgres case at most 2 s; the whole class at most
  20 s, under the 34 s backend per-class budget in `Scripts/test-timings/test-time-budget.json`. No allow-list entry is
  planned. If the measured class exceeds 34 s, the Postgres cases drop to one shared seeded database per case group,
  never a longer timeout.
- **Deliberate break at craft** (skill rule 9): in a scratch copy, change `RepositoryBase.GetByPredicate` and `Exists`
  to `Expression<Func<T,bool>>`, see cases 1 and 2 go red for the reason in their name, restore, and check `git diff`
  shows the file as it was. Same for the `FeatureRepository` override and case 3. Case 4 goes red if `GetAllByPredicate`
  is changed to materialise first.
- **Property tests**: none. The domain is finite (four lookups, two providers); a table of examples is right. No broad
  law is claimed.

## Wave: DESIGN / [REF] Fix options (design only, nothing built, the maintainer chooses at the hold)

| | F1: `Expression<Func<T,bool>>` on `GetByPredicate` and `Exists` | F2: intention-revealing reads on the 16 growing-table callers | F3: ratchet only, fix later with S05c–e |
|---|---|---|---|
| Change | Two members of `IRepository<T>`, `RepositoryBase`, the `FeatureRepository` override (keep the includes, drop `AsEnumerable()`). | About 8 to 10 named reads on `IFeatureRepository` (by reference id), the snapshot ports (one snapshot of an owner and a day) and the blocked-transition port (the open transition of a work item). The 21 small-table sites stay on `Func`. | An inline list of the 19 files that may call the `Func` members; it never grows. No runtime change. |
| Runtime effect | All 37 sites read one row. Feature lookups read one graph instead of all. The change tracker no longer fills with the table. | Same gain for the 16 sites; the 21 small sites keep reading whole small tables. | None. |
| Source cost | Call sites compile unchanged (inline lambdas, E9). 44 test files change: Moq `It.IsAny<Func<…>>` becomes `It.IsAny<Expression<Func<…>>>`, predicate-running stubs need `.Compile()`. | New port members and their EF implementations; callers and their Moq set-ups change at 16 sites. Matches the direction of S05c–e (ports by role). | One test. |
| Risk | A predicate that does not translate throws at run time. None found (E9), so the risk is a future one. The tracked set shrinks: code that leaned on a row tracked by accident behaves differently. A same-scope lookup after an unsaved edit of a predicate column sees the stored value, not the edited one (no such site found; the close handler saves at once). Needs a per-site parity test on both providers. | Smaller blast radius; leaves the trap in the interface for new callers. | The cost stays. |
| Conflict with 6474 | Edits `IRepository.cs`, `RepositoryBase.cs`, `FeatureRepository.cs`, `WorkTrackingSystemConnectionController.cs` (2 lines); none of these changes on local `main` today (E11). Slice 03 will edit the Team and Portfolio repositories and will add Moq set-ups; any new `It.IsAny<Func<…>>` there breaks at compile time after a rebase, in test files only. **Low to medium.** | Edits Feature, snapshot and transition ports and their callers; Team and Portfolio are untouched (their 2 `Exists` sites are small tables). **Low.** | None. |
| Size | S to M. | M. | XS. |
| Needed with it | A ratchet in the same change (inline list, never loosened); slice-1 test flipped to the translated form; `ARCHITECTURE.md` §8; mutation on the changed repository files; a before and after measurement on the restored dev database. | Same, per new read. | The ratchet is the whole change. |

**Lean (a recommendation, not a decision):** F1 after Epic 6474 feature A has landed, as one mechanical change with its
ratchet. Reason: it is the only option that removes the trap for every caller, the source change is small, and the
44 test files are the part that would collide with the 6474 branch. Run F2 instead if the maintainer wants the
gain on Features and snapshots before 6474 lands: it avoids the Team and Portfolio files entirely. To size the gain
before deciding, the maintainer can restore the production-like dev database and the crafter counts the rows of the
Feature and the four snapshot tables; no such count was taken at design time.

## Wave: DESIGN / [REF] Ratchet design

No ratchet applies now. ADR-268's ratchet lists offenders and only ever shrinks; slice 1 changes no production
behaviour and removes no offender, so there is no number that went down, and a list frozen today would only be a second
copy of the 19-file count in this record. The slice-1 test is the tripwire for the signature itself. When a fix lands
(F1 or F2), the same change adds the ratchet: an inline list of the files that may still call the `Func` members
(`Has.Length.EqualTo(n).And.Unique`, in the style of `RepositoryLeakRatchetArchUnitTest.FilesThatCallGetAllByPredicate`).
If the maintainer wants growth stopped during the hold, a one-test ratchet of the 19 files is the F3 option and costs
about one small commit; it is not in slice 1.

## Wave: DESIGN / [REF] Formal verification (no model, with reasons)

The formal-verification skill was read. Claim by claim:

| Claim | Checker | Reason |
|---|---|---|
| `GetByPredicate(Func)` binds to `Enumerable.SingleOrDefault` | IL read with `System.Reflection` (executed, see the probe) | A compile-time fact of one method; no state. |
| The members read the whole table and track every row, on both providers | Slice 1 test (not yet written or run: **DESIGNED_NOT_BUILT**, runtime `INDETERMINATE` for Postgres) | A provider-dependent observation. |
| `Expression` form returns the same row as the `Func` form (fix) | Not claimed now; a per-site provider parity test at the fix | |
| No model for the repository lookups: they hold no shared mutable state, run no multi-step protocol, and have no concurrency or crash window (each is one read in one scope). Quint or TLA+ would model EF's translation, which is what the provider test observes directly. No liveness claim: each lookup returns or throws in one call. | none | |

Type strength: the fix would make the wrong state unrepresentable at the interface (a `Func` parameter cannot be
translated, an `Expression` parameter must be); slice 1 changes no type. Property-based testing: not applicable (finite
domain, above). Jev: refused by configuration (`"jev": "unauthorized"`); no judgement was sent; recorded as a limitation.

## Wave: DESIGN / [REF] Cross-cutting (no silent N/A)

| Item | Answer |
|---|---|
| Behaviour-free | Yes for slice 1: no production file changes. A fix (F1 or F2) must keep rows and order for every caller; the order of a `SingleOrDefault` lookup is not observable (one row or an exception). |
| RBAC | N/A, because no route, permission or guard is added or changed. `IRbacAdministrationService` and `useRbac()` are not touched. |
| Lighthouse-Clients (CLI and MCP) | N/A, because the API shape does not change (no route, no DTO). |
| Website marketing surface | N/A, because no user-visible capability changes and no screenshot is affected. |
| Usage-data event | N/A, because no feature becomes usable or used differently. Nothing is added to `UsageDataEventName` or `docs/settings/usagedata.md`. |
| UI sketch, loading look, failure look | N/A, because nothing user-facing is built or changed. |
| Terminology | Test names use Feature and Team, the seeded defaults of `TerminologySeeder.cs`; "Epic" and "Story" do not appear in code. |
| Context map and ADR-270 | See "Context-map placement". |
| Release notes | None (checklist). |
| Mutation | N/A for slice 1, because it adds a test and changes no production line, so there is nothing to mutate. A fix would run Stryker on the changed repository files, last, on frozen code. |
| Documentation | `docs/` prose: none for slice 1. `ARCHITECTURE.md` §8: see below. |
| Deployment and rollback | No migration, no config key, no Docker or installer change; a revert of one file. |
| CI cost | One container class; the touched path is the test project only. No `Program.cs` edit. |
| Impact closure | Targets: one new test file (the crafter's). Production targets: none (`UNCHANGED_COMPATIBLE` for `IRepository.cs`, `RepositoryBase.cs`, `FeatureRepository.cs` and all 19 caller files). Consumers of the members are not changed. |

## Wave: DESIGN / [REF] Self-falsification (concrete counterexamples, 2026-11-29)

| # | Attack | Result |
|---|---|---|
| C1 | **SQLite and Postgres differ**: could one provider send a `WHERE` for the same `Func` call? | No. The `Func` is bound to `Enumerable` at compile time (E1), before any provider is chosen, so no provider can see a predicate. What can differ is the capture: Npgsql may batch or use a different execute path. The control case (4) fails on a provider where the capture misses a `WHERE`, so a silent "no `WHERE`" cannot pass there. |
| C2 | **The pin passes for a wrong reason**: a one-row table makes "read all" equal "read one". | Seeding rule: at least 3 rows and the looked-up row is in the middle; tracked counts are compared with the seeded count. |
| C3 | **A stray `WHERE` breaks the pin**: a global query filter or a skip-navigation include could put `WHERE` in a Feature statement. | No `HasQueryFilter` in the model (E9) and `GetFeatures()` has no filtered include, so the pin's "no `WHERE`" holds for case 3. If a future include adds a filtered include, case 3 fails with a message that names the statement; the tracked-count assertion is the primary observation, the text check the second. |
| C4 | **The tracked count is wrong under `AsNoTracking`**: a repository that reads untracked would show 0 and look "good". | The three pinned paths use tracking queries (E2, E4). The expected count is the seeded count, so 0 fails the pin and says so. |
| C5 | **A fix changes behaviour**: a predicate on a string column with a different collation, or a duplicate match. | No collation is set (E9); duplicate match throws `InvalidOperationException` in both forms (`LIMIT 2` in SQL). Not pinned in slice 1; the parity test of a fix must include a duplicate-row case on both providers. |
| C6 | **Unsaved edit of a predicate column in the same scope**: the `Func` form sees the edited tracked value, the translated form sees the stored one. | No site found: the handlers that edit a predicate column (`LeftAt` in the close handler) save at once. Open for the fix's parity tests; named so it is not forgotten. |
| C7 | **Count error**: the 35 and 2 are lexical. | Method limit stated in E-block; a delegate or reflection call would be missed, none seen. Cross-check: every one of the 35 mapped to a declared type; the sum of the by-type counts is 35. |
| C8 | **The test blocks the fix**: a green pin on `main` makes the fix commit fail. | Intended (D-2); the fix flips the test in the same commit. Recorded as a handoff duty of the fix. |
| C9 | **Docker is missing**: the Postgres cases fail like their siblings. | Same behaviour as `FeatureListParityOnPostgresTests`; the SQLite cases still run. Not a new risk. |

Second stressor walk (not used to derive the design): the case where `IRepository<T>` gets a third implementer
(a fake in tests) — the pin does not care, because it observes real repositories only. A walkthrough, not an execution.

## Wave: DESIGN / [REF] Slices

| Slice | Delivers | Production targets | Oracle | Status |
|---|---|---|---|---|
| 1 | The two members' read behaviour is recorded on SQLite and Postgres (8 test results, 4 cases); AC 1 of the brief | none | `RepositoryFuncPredicateReadsOnBothProvidersTests` (acceptance designer writes it; it is green on first run because the behaviour already exists) | to build now; then **stop** |
| 2 (not built) | The fix chosen by the maintainer (F1, F2 or F3), the flipped test, the ratchet, §8, the measurement | per option | provider parity per site | after the hold |

Route for slice 1: no production target, so no crafter. The acceptance designer writes and runs the one test; a
reviewer reads it; the host decides whether to run the full nwdes route or a direct commit (the work is a test-only
change).

## Wave: DESIGN / [REF] SSOT edits pending (finalize checklist)

- `ARCHITECTURE.md` §8 (Persistence): one bullet that says `GetByPredicate(Func)` and `Exists(Func)` read the whole
  table and track every row (the `FeatureRepository` override reads its whole graph); recorded by a provider test; fix
  status as the maintainer decides. Written at finalize, after the test is green.
- ADR-163 and ADR-268: unchanged by slice 1; a fix updates the repository conventions and adds the ratchet entry.
- ADR-270 and the context map: unchanged.
- The brief (`slice-14`): AC 1 ticks when the test is green; AC 2 and 3 depend on the hold.

## Wave: DESIGN / [REF] Open questions (for the maintainer)

1. **Fix timing.** After slice 1, fix now (F1 or F2) or after 6474 feature A (lean: F1 after)? E11 shows no overlap on local `main` today.
2. **Branch name.** `wip/epic-6474-feature-a-s3` is not a ref in this clone, and commit `6ed82215f` is inside local `main` (20 commits ahead of `origin/main`). Is that branch merged into local `main` and the "parked" state outdated?
3. **Interceptor copies.** Eight test classes carry private copies of a statement-recording interceptor (a ninth would join them). Extract one shared helper as a separate improvement item, or leave it?
4. **Gain sizing.** Count the rows of the Feature and snapshot tables on the restored dev database before choosing, or choose from the design alone?

## Wave: DESIGN / [REF] Architecture summary

**Shape in hexagonal terms (slice 1 changes the tests only):**

- Driving adapters: controllers (`TeamMetricsController`, `PortfolioMetricsController`, `OptionalFeaturesController`, `WorkTrackingSystemConnectionController`) and the domain-event handlers: **unchanged**.
- Application services: `WorkItemService`, `AppSettingService`, `OAuthService`, `ConnectionHealthService`, the snapshot writers, `WriteBackService`, `TerminologyService`, `FeatureOrderingPolicyProvider`, `UsageDataMasterSwitch`: **unchanged**.
- Driven ports: `IRepository<T>` (`GetByPredicate(Func)`, `Exists(Func)`) and the role ports that extend it: **unchanged**. F1 would modify two members.
- Domain (`Models`): **unchanged**.
- Driven adapters: `RepositoryBase<T>` and `FeatureRepository` (the override): **unchanged** now; modified by F1; `BlockedCountSnapshotRepository`, `TeamRepository` and the others: unchanged.
- New: one integration test class that observes SQL and the change tracker on SQLite and Postgres. No new external call.

```text
BEFORE and AFTER slice 1 (production identical; only the test row is new)

  callers (35 + 2 sites)            driven port                    adapter                     database
  ----------------------            -----------                    -------                     --------
  services / handlers  --Func-->  IRepository<T>.GetByPredicate --> RepositoryBase  --Enumerable--> SELECT * FROM T   (no WHERE)
                                  IRepository<T>.Exists(Func)   --> (via GetByPredicate)             tracks every row
  WorkItemService      --Func-->  IFeatureRepository (same)     --> FeatureRepository (AsEnumerable) SELECT whole Feature graph

  NEW  Tests/Integration/Containers/RepositoryFuncPredicateReadsOnBothProvidersTests
       -> reads SQL text + tracked rows through the real repositories on SQLite and Postgres (pin, plus a WHERE control)

AFTER a fix (not built):  ...--Expression--> RepositoryBase --Queryable--> SELECT ... WHERE ... LIMIT 2   (1 row tracked)
```

**Patterns weighed:**

- **Characterisation test that pins today's behaviour (chosen for slice 1)**: green on `main`, fails when the behaviour changes, flipped by the fix.
- **A RED test for the desired translated form (rejected)**: it would sit red on `main` for the whole hold, against the green-before-push rule.
- **Ignored or explicit test (rejected)**: it cannot fail, so it proves nothing.
- **Positive control (chosen)**: the `GetAllByPredicate(Expression)` case proves the capture can see a `WHERE`.
- **`Expression<Func<>>` signature (F1, option)**: the type system then refuses a non-translatable predicate at the call site rather than at run time.
- **Specification / named-read methods (F2, option)**: intention-revealing reads fit the repositories-by-role direction of S05c–e; they leave the trap in the shared interface.
- **Ratchet (F3 and part of F1/F2)**: stops growth with an inline list; kept out of slice 1 because no offender is removed.
- **Spy on the EF logger versus a `DbCommandInterceptor` (interceptor chosen)**: the interceptor is the shape the repository already uses and gives exact statement text per command.
- **Unit-of-work and identity-map view**: the finding is also an identity-map effect (the whole table enters the change tracker); a fix shrinks that, which is why the parity test of a fix looks at tracked rows too.

## Wave: DESIGN / [REF] Maintainer decision: parked (2026-11-29)

- **Parked after DESIGN, option A.** Slice 1 (a test that pins today's whole-table read) is **not built**: the IL
  read and the SQLite probe already answer the question, and the test would be flipped by the fix's first commit.
- **Resume as one delivery: the fix and its test together, after Epic 6474 feature A is pushed** (slices 01, 02,
  03, 04, 07). The fix most likely is F1 (`Expression<Func<T,bool>>` on `GetByPredicate` and `Exists`, the
  `FeatureRepository` override without `AsEnumerable()`), with a provider test on SQLite and Postgres written in the
  translated form, per-site parity (duplicate row and unsaved-edit cases, C5 and C6), the ratchet, `ARCHITECTURE.md`
  §8 and a before/after measurement on the restored dev database. Re-count E6, E7 and E10 at resume.
- Why: 6474 slice 3 adds Moq set-ups and changes the four snapshot repositories (E11b), so a signature change now
  would collide with its 44 test files; the measurement alone has little value.
- ADO #6370 goes back to Next. Next in parallel with 6474: #6723.

## Wave: DEVOPS (2026-12-01, AFK)

- **Platform risk**: none. No new workflow, environment, deployment or observability need. The change is internal to the
  persistence adapters; CI already runs both providers (SQLite and the shared Postgres container).
- **Usage-data event**: N/A, because the change is behaviour-free for users: no screen, route or workflow is added, and
  nothing new could be counted as "used".

## Wave: DELIVER / [REF] Start (2026-12-01, AFK)

**Resumed after the park** (Epic 6474 features A and B are on `origin/main`, finalize `0ac5b22a1`). The fix is **F1**
as the parked decision names it. Maintainer entry options: per-slice wrap-up refactor + review + mutation, per-slice
push with CI watched, rigor **standard** (builders `sonnet`, reviewers and examiner `haiku`), rebase before a push
allowed when trunk moved.

**Re-count at resume (E6, E7, E10; production project, grep):**

| Measure | 2026-11-29 | 2026-12-01 | Why it changed |
|---|---|---|---|
| `.GetByPredicate(` sites | 35 in 19 files | **18 in 13 files** | S05h moved AppSetting, OptionalFeature, OAuthCredential (and the licence store) onto their own ports |
| `Exists(Func)` on a repository | 2 in 1 file | **2** in 1 file (`WorkTrackingSystemConnectionController.cs:168-169`) | unchanged |
| By type | — | blocked-count snapshots 4, Feature 4, blocked transitions 3, process-behaviour snapshots 2, percentile snapshots 2, within-SLE snapshots 1, terminology 1, verdicts 1; Team 1, Portfolio 1 (`Exists`) | 16 of 20 sites are on tables that grow with usage |
| Test files naming the members | 44 | **30** | same reason |
| Overrides | `FeatureRepository.GetByPredicate` | same (`FeatureRepository.cs:51`) | — |

**UI sketch walk-through**: N/A, because nothing a user sees changes.

**Slices (one nwdes feature, `story-6370-s05b-verify-func-predicate-filtering`):**

| Slice | Delivers |
|---|---|
| S1 | A lookup of one row by a condition (and "does any row match") asks the database for that row only, on SQLite and Postgres, instead of reading and tracking the whole table; the Feature lookup reads one Feature's graph, not all of them. A guard stops a `Func` condition coming back on the shared repository members. |

One slice: the signature change, its provider test and the guard are one behaviour and cannot ship apart (the guard
has nothing to guard before the change; the change without its provider test is unproven).

**Leave-it-better rule for the ~30 test files**: the edit there is mechanical (Moq matcher type, `.Compile()` in
stubs). The crafter applies the rule to the rows it actually rewrites (a stub row that can move to the port or unit
level does), not to whole classes it only retypes. Recorded here so a reviewer does not read it as a silent skip.

## Wave: DELIVER / [REF] Payoff measured (2026-12-01, dev database backup, read-only copy)

Row counts in the curated dev database (`DB_Backup/LighthouseAppContext.db`, months of recorded history), which is
what one lookup read and tracked **before** F1, against one row (or one graph) **after**:

| Lookup | Before: rows read and tracked per call | After |
|---|---|---|
| Feature by reference (`WorkItemService`, 4 sites, run per Feature during a refresh) | all 121 Features with their graph: 121 FeaturePortfolio, 116 FeatureWork, 180 forecasts with 4,820 simulation results, 23 dependency references | 1 Feature and its own graph |
| Process-behaviour snapshot (2 sites) | 1,100 | 1 |
| Percentiles-over-time snapshot (2 sites) | 763 | 1 |
| Blocked-count snapshot (4 sites) | 37 | 1 |
| Terminology entry, connection verdict | 23, 3 | 1 |

A refresh that looks up each of the 121 Features by reference used to read the whole Feature graph 121 times; it now
reads one graph per Feature. No wall-clock timing was taken: the row counts are the claim, and the provider test pins
them.
