# Feature: story-6994-persistence-assembly

Story #6994 · Experiment: move persistence into its own assembly and decide whether to split further · no parent
Epic · tagged `Continuous Improvement`

- Decision it tests: [ADR-289](../../product/architecture/adr-289-module-boundaries-stay-in-one-assembly.md)
- Earlier decision Story: [#6383](../story-6383-s09b-assembly-per-context/feature-delta.md)
- Module layout and contexts: [ADR-270](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)
- DISCUSS runs here because no Epic covers it. Size: **L**, as two features (see Slices); feature A alone is M.

## Wave: DISCUSS / [REF] Request

Copied unchanged from ADO on 2026-12-28 (formatting only):

> **As the** maintainer, **I want** to move one part of the backend, most likely persistence, into its own assembly as
> an experiment, **so that** we decide with numbers whether to split the backend further.
>
> ADR-289 (Story 6383) said "not now" and named a persistence assembly (the database context and the entities) as the
> first candidate. This Story tries it.
>
> **Why persistence first**: the migration projects could use an ordinary project reference, and the committed copies
> of the migration DLLs would disappear. That is worth having even if nothing else is ever split.
>
> **What is in the way** (text search, 2026-12-26; measure again from the compiled code first): `Data` still names
> `Services.Interfaces`, `Platform` (Encryption, Seeding, DatabaseManagement), the persistence folders of the
> Refinement and OrganisationSetup modules, and `Forecasting.Domain`. `Models` names nothing outside itself in its
> `using` lines.
>
> **Measure before and after**
> - Rebuild time after a small edit, inside and outside the new assembly.
> - Time from an edit to the first test result.
> - Mutation testing time for a change inside the assembly.
> - What the split cost: files moved, visibility changes, new workarounds.
>
> **Must keep working**: the single-file Standalone on Windows, Linux and macOS, Docker, Helm, migrations on SQLite and
> Postgres through the existing script, and the architecture rules, which must load the new assembly too. Users see no
> change.
>
> **Result**: a clear go or no-go with the numbers, written into ADR-289.
> - **Go:** this is the start, not the end. We want to modularise further, one assembly at a time, as we touch the code
>   anyway. The result proposes the next candidates and their order, and probably an Epic to hold them.
> - **No-go:** the experiment is taken back and ADR-289 says why. Removing the blockers above stays, where it is worth
>   it by itself.
>
> ADR-289 also says that the data must follow if modules become assemblies: each module then owns its tables. The
> experiment does not do that, but its result says what it would take.

## Wave: DISCUSS / [REF] Correction to the request

**The migration DLLs are not committed.** They are ignored by git (`.gitignore:419`) and no DLL is tracked. Each
migration project copies its own output into `Lighthouse.Backend/Migrations/` after its build, and the backend
references that copy by `HintPath`.

The real cost is the **build order trap**. The backend references an output of projects that themselves reference the
backend. Both migration projects must be built first. Otherwise the backend compiles against a missing or an old DLL,
and the error at start-up or in `dotnet ef` does not name the cause. The Dockerfile, `Create-Migration.ps1`,
`Start-DevServer.ps1` and the examine scripts, among others, carry the order by hand. DESIGN lists every place.

So "the committed copies would disappear" becomes "the copies and the build order would disappear". ADR-289 carries the
same wrong word and is corrected when the result is written (P6). The Story in ADO carries this correction since
2026-12-28.

## Wave: DISCUSS / [REF] Wave Decisions

| Id | Decision | Status |
|---|---|---|
| D1 | **Go rule.** Go if the build order trap is gone and none of the three times (rebuild, edit to first test result, mutation) gets more than 10 % slower. A speed gain is not required. | Confirmed by the maintainer, 2026-12-28 |
| D2 | **The experiment also answers feasibility.** In the maintainer's words: "it's also about feasability as we may start breaking out each module into it's own assembly, helping us control coupling and reduce load on arch tests". | Confirmed by the maintainer, 2026-12-28 |
| D3 | **Scope of the move:** the `Data` and `Models` folders. The modules' `Adapters/Persistence` folders stay. | Confirmed by the maintainer, 2026-12-28 |
| D4 | **Everything goes to main**, slice by slice, through the usual gates. A no-go reverts the move on main. | Confirmed by the maintainer, 2026-12-28 |
| D5 | The experiment runs although ADR-289's conditions for reopening are not met. It is a deliberate try-out, and ADR-289 stays in force until the result is written. | Follows from the Story |
| D8 | If the persistence assembly passes D1 but the modules are not feasible, it is still a go. The assembly stays for its own gain, and ADR-289 says no to a further split. | Confirmed by the maintainer, 2026-12-28 |
| D9 | **A real module is tried as a second feature of this Story**, only if the persistence assembly is a go, so that the follow-up starts from real experience. | Confirmed by the maintainer, 2026-12-28 |
| D10 | The module is **Reports**. See "Which module". | Confirmed by the maintainer, 2026-12-28 |
| D11 | **Go rule for Reports:** the same as D1, and everything in P4 works, in particular Docker and the Standalone binary. A no-go on B reverts B only, and A stays. | Confirmed by the maintainer, 2026-12-28 |
| D12 | **Follow-up after two goes:** Epic #6808 holds it, Story by Story. It does not start at once. It happens as the code is touched, and at the latest once all GraphQL work (Epic #6959) is done. | Confirmed by the maintainer, 2026-12-28 |
| D6 | The assembly move is its own commit range with nothing else in it, so that D4's revert stays cheap. | Proposed; owner: DESIGN |
| D7 | How the times of P1 are taken: ten runs each on an idle machine, the first dropped, the median of the other nine; mutation time is the median of three. The same two files are edited every time, one that moves and one that does not, both named before the move. If the runs of one time spread by more than 10 %, it is measured again, and if it stays that noisy it is reported as undecided and put to the maintainer. | Proposed; owner: DESIGN |

## Wave: DISCUSS / [REF] Promises

The actor is the maintainer, or a contributor building Lighthouse. No Lighthouse user sees a change.

| Id | Promise | How it is seen |
|---|---|---|
| P1 | The numbers before and after are comparable. | One recorded table, taken in one idle session on the move commit and on its parent. **Counts for D1:** rebuild after an edit inside and outside the assembly, edit to first test result inside and outside, mutation time for a change inside. **Recorded, does not count for D1:** the architecture tests' time and peak memory (D2), and what the split cost: files moved, visibility changes, new workarounds. |
| P2 | `Data` and `Models` name nothing outside themselves, and cannot start to again. | Until the move, an architecture rule over the compiled code plus a check of the source, because constants and `nameof` leave no trace in the compiled code. After the move the compiler enforces it. |
| P3 | The build order trap is gone. | A fresh checkout builds with one `dotnet build Lighthouse.sln` and starts on an empty database. After a migration is added, one solution build and a start apply it. No `HintPath` to a migration DLL and no copy step is left. |
| P4 | Everything in "Must keep working" still works. | The published single file starts on an empty database on Windows, Linux and macOS. The Docker image starts. The Helm install becomes ready. All migrations apply on SQLite and Postgres. `Create-Migration.ps1` on the unchanged model produces an empty migration for both. |
| P5 | No architecture rule goes blind. | Every rule about production code reads all production assemblies through one shared entry. A check fails when a rule reads only one of them, or finds nothing to check. |
| P6 | ADR-289 holds a go or a no-go with the numbers. | The result also holds the answers listed under "What the result must answer". |
| P7 | (feature B) One module is its own assembly, and what it took is written down. | The same table and the same checks as P1, P4 and P5, plus: another module's internals can no longer be named from it, shown by a build that fails. |

### Sad paths the request states

| Id | Case | Outcome |
|---|---|---|
| X1 | No-go | The move is reverted on main and ADR-289 says why. The clean-up of P2 is gone through item by item, and the maintainer decides which parts are worth keeping by themselves. Feature B is not started. |

The build order trap (a missing or old DLL) is the failing state of today, and P3 is its removal. Quint exploration is
skipped: the values have no state, ordering or concurrency between actors to explore.

### What the result must answer (D2)

1. Per module: what stops it from becoming an assembly today, read from the compiled code. Each blocker is sorted into
   one of three kinds: a **reaction** ("this happened", which can become a domain event), a **question** (needs a
   contract), or **shared code** (needs a home below both). See "Link to Epic #6808".
2. Which architecture rules the compiler would take over, and which must stay as tests.
3. What happened to the architecture tests' time and memory, and what more assemblies would do to it.
4. The next candidates and their order, as proposed Stories for Epic #6808 (on two goes, D12).
5. What it would take for each module to own its tables.

## Wave: DISCUSS / [REF] Scope

**In:** the measurements, the removal of the outside references in `Data`, the new assembly, ordinary project
references for the migration projects, the architecture rules that must see it, and the result in ADR-289.

**In, as feature B, only after a go on A (D9):** Reports as its own assembly.

**Out:** an assembly for any other module, moving the repositories of modules that stay, splitting the tables, sorting the wire types out of
`Models`, any schema change, and anything a user sees.

## Wave: DISCUSS / [REF] Baseline (`11ee6f95a`, text search, 2026-12-28)

DESIGN measures these again from the compiled code.

| Item | Value |
|---|---|
| C# files in `Data` / `Models` / `Modules` | 9 / 263 / 984 |
| Files in `Data` that name something outside `Data` and `Models` | 3: `LighthouseAppContext`, `LighthouseAppContextFactory`, `DatabaseConfigurator` |
| Outside namespaces they name | `Services.Interfaces`, `Platform.Encryption`, `Platform.Seeding`, `Platform.DatabaseManagement`, `Forecasting.Domain`, `OrganisationSetup.Domain`, and the persistence folders of `Refinement` and `OrganisationSetup` |
| Module-owned types the database context stores or configures | `LeafCapacity`, `ForecastFingerprint` (Forecasting), `UnitTypeLossNotice` and the structure, level, connection mapping, upgrade note and moved item records (OrganisationSetup), `UnitRefinementSettingsRecord` (Refinement), and `MappingOrigin` by name only |
| Entity configurations found by scanning the context's own assembly (`LighthouseAppContext.cs:385`) | 2, both in the Work Items module: `DefaultSizeGuessConfiguration`, `UnitFetchStateConfiguration` |
| Outside references from `Models` | 1 in code: the constant `Forecasting.Domain.FeatureWip.Least` (`Team.cs:14`). 1 in a documentation comment (`RuleOperators.cs:6`) |
| Cross-context edges outside `Contracts` (the third precondition of ADR-289) | 8 |
| Test files that read a compiled assembly through `IlDependencies.ReadModule` | 147 |
| Test files that find "the" assembly through `Team`, `Feature`, `Delivery`, `WorkItem` or the database context, which all move | 126 |

## Wave: DISCUSS / [REF] Which module (feature B)

Text search, 2026-12-28.

| | Reports (chosen) | Forecasting |
|---|---|---|
| On GraphQL | Yes, Story #6970 is closed; the replaced REST controllers still exist | Not yet: Story #6964 is designed and in `Next` |
| Modules that use it | none | 3: Promises, Refinement, Work Items |
| Older folders it names | `Data` and `Platform.Host` | `Data`, `Platform` (four parts), `Services.Interfaces`, `Services.Implementation` |
| Its own entities in the database context | none outside `Models` | `LeafCapacity`, `ForecastFingerprint` |
| What it proves | A module that only uses others can leave | A module that others depend on can leave |

**Reports (D10).** Nothing depends on it, so it is the smallest honest trial, and it needs no GraphQL work first.
Forecasting would add #6964 as a prerequisite and make a failure hard to read, because several hard things are tried at
once. It is the natural first candidate for the follow-up.

**What Reports already teaches.** It uses the `Contracts` of Access, Flow metrics, Licensing and Organisation set-up,
which live in the backend, while the backend must reference Reports. That is a cycle. So the first module needs a place
below both for the contracts it uses and for the parts of `Platform.Host` it names. Every later module needs the same,
so this is the main thing feature B finds out.
Contracts alone are not enough: `DailySeriesSummary` also calls `FlowMetrics.Domain.PercentileCalculator`, which is one
of the 8 listed edges. It has to move below too, or be offered through a contract.

**Why not wait until every module is on GraphQL?** Reports is there already, and what the trial finds out about shared
contracts helps every module that moves later.

## Wave: DISCUSS / [REF] Slices

Proposed. DESIGN settles the cut. Each feature is its own nwdes feature.

**Feature A: the persistence assembly**

| Slice | What the maintainer sees | Depends on | Size |
|---|---|---|---|
| A1 | The first "before" table, produced by commands that can be run again | none | S |
| A2 | `Data` and `Models` stand alone, the modules configure their own tables, and a check keeps it so | A1 | M |
| A3 | Every architecture rule reads all production assemblies through one shared entry | none | M |
| A4 | The persistence assembly: a fresh checkout builds and starts in one go, everywhere Lighthouse runs | A2, A3 | M |
| A5 | The before and after table and the go or no-go in ADR-289; on a no-go, the revert | A4 | S |

A1 is the reference from before the clean-up. The comparison that decides D1 is taken in A5, on the move commit and its
parent, because other work reaches main in between. A4 is the thinnest end-to-end path through the real build and
start. A1 to A3 are groundwork kept apart, so that a no-go reverts A4 only.

**Feature B: Reports as an assembly** (only after a go on A). DESIGN of B starts after A5 and uses what
A found. Size M to L, not sliced yet. It ends with the result for modules in ADR-289 and the proposal for the
follow-up.

## Wave: DISCUSS / [REF] Link to Epic #6808

Epic #6808 ("Event-based communication instead of direct calls") replaces direct calls between contexts with domain
events, where the call is really a reaction.

- **It helps the module split.** An assembly cannot be part of a cycle. An event turns a dependency around: the
  publisher no longer knows who reacts.
- **It is not enough by itself.** Events do not replace questions or shared code. The 8 listed cross-context edges
  look mostly like those (`PercentileCalculator`, `RuleEvaluator`, `WeeklyRecurrence`). To be confirmed in the result.
- **So the order is per module:** first remove what blocks the module, by event, contract or move, then make it an
  assembly. Cases of #6808 that block no module can run at any time.
- The sorted list of this Story is the starting point for the investigation Story that #6808 asks for.
- The Epic's goal today covers events only. Holding the module Stories as well (D12) needs a wider goal, which the
  maintainer sets or approves when the follow-up is created.

## Wave: DISCUSS / [REF] Risks

| Risk | Answer |
|---|---|
| `Models` is large and widely used, so an edit in it still rebuilds everything that uses it. | D1 does not ask for a speed gain. The numbers say what it costs. |
| The database context stores types that modules own, and the new assembly cannot reference the backend. | D3 keeps the modules' persistence folders where they are, so the dependency is turned around: each module brings its own table configuration. If DESIGN finds that this does not work, it comes back to the maintainer instead of moving the types quietly. ADR-270 follows if a type does move. |
| The two entity configurations found by assembly scan are silently skipped after the move, and the tables change. | P4's empty migration check catches it. |
| An unnoticed assembly drop: rules, embedded resources or version lookups that ask "this assembly" get the wrong one. | P5, and DESIGN lists every such lookup. |
| A large move on main conflicts with other sessions' open work. | D6, and A4 is pushed soon after it starts. |
| A release falls between A4 and the decision. | Harmless if P4 holds, because users see no change. |

## Wave: DISCUSS / [REF] Open questions

| Id | Question | Owner | Proposal |
|---|---|---|---|
| Q2 | Do namespaces change with the move? | DESIGN | No. The migration snapshots store full type names. |

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | N/A, because no action, page or data is added. |
| Lighthouse-Clients CLI / MCP | N/A, because no route or DTO changes. |
| Website marketing surface | N/A, because users see no change. |
| Context map | No context, edge, term or domain event is added. `Data` and `Models` are not contexts. If A2 moves a type between a module and `Models`, ADR-270 and `ARCHITECTURE.md` §4 follow in that slice. UI surface: none. |
| Improvement backlog | N/A, because this is an improvement item itself, not a feature Epic. |

## Wave: DESIGN / [REF] What was tried (feature A, 2026-12-28)

A throwaway copy of `b35cea8a3` was split for real, outside the repository, to replace the text search with the
compiler. Linux, Debug build, analyzers off. It is evidence, not code to keep.

| Question | Result |
|---|---|
| What does the compiler miss when `Data` and `Models` stand alone? | Only the 3 known files in `Data`, and `Team.cs` for one constant. The text search had missed two types: `UnitNumberGenerator` and `UnitCounter` (Organisation set-up), so the context names **12** module-owned types it stores or configures, not 10. |
| Can the modules bring their own tables? | Yes. All 12 moved into configurations outside the context. |
| Do the migration projects work with an ordinary reference to the new assembly? | Yes. One `dotnet build` of the backend builds all four projects from nothing. No copies, no order. |
| Does the database stay the same? | Yes, on SQLite and Postgres (`dotnet ef migrations has-pending-model-changes`). **The first try did not:** `LeafCapacities` and `ForecastFingerprints` got their table names from the context's properties, and would have been renamed. The check caught it. |
| Does it start? | Yes, on an empty SQLite database: 174 migrations, and the version route answers 200. |
| Does the Standalone file work? | The linux-x64 single file builds with the new assembly inside, starts on an empty database and answers 200. Windows, macOS, Docker and Helm were not tried. |
| What breaks in the tests? | 12 compile errors in 5 files, all from removed table properties. The test suite was not run. |
| Visibility | `InternalsVisibleTo` is enough for the backend. No type had to become public for it. |

**What it does not prove.** All module tables sat in one file and were found through a static field, which DD3 rejects.
So DD3's option, one configuration per module, the split of DD6 and Stryker on the new project are untried. The tests
did not compile, so whether `InternalsVisibleTo` is enough for them and for the mocking proxy is still open.

Two parts of the context were stubbed in the copy and are real work for A2: the lost race on a connection's first
type list, and the rule that a stale level mapping is not retried.

## Wave: DESIGN / [REF] Decisions (feature A)

| Id | Decision | Why, and what was rejected |
|---|---|---|
| DD1 | The assembly is `Lighthouse.Persistence`, in `Lighthouse.Backend/Lighthouse.Persistence/`, with the folders `Data` and `Models`. **Namespaces do not change** (answers Q2). | The migration snapshots store full type names. New namespaces would touch nearly every file for no gain in the experiment. |
| DD2 | **Each module configures its own tables**, as an `IEntityTypeConfiguration<T>` in its `Adapters/Persistence`. Organisation set-up also takes the whole `Units` mapping, because its numbers come from `UnitCounter`. The configurations are applied at the point where the context scans its own assembly today, and replace that scan. | The pattern exists already (`UnitFetchStateConfiguration`). Rejected: moving the 12 types into `Models`, because it departs from D3 and takes ownership away from the modules. |
| DD3 | The context is told which assemblies hold module tables, through its options (`UseModuleTables(...)`). **Its constructor refuses to run without them.** The option also makes EF keep a separate model per set of assemblies, by being part of what EF uses to tell its internal service providers apart. | A forgotten assembly must fail loudly instead of silently dropping tables. By default EF keeps one model per context type, so a check made only while the model is built would be skipped by the second context. Rejected: scanning everything loaded (depends on load order) and a static field (hidden, shared between tests). |
| DD4 | Every module configuration names its table with `ToTable`, **as its first statement**. A test fails if one names no table. | Table names taken from context properties change when the property goes; the try-out hit exactly this. `UnitLevelColumn` builds constraint names from the table name at the moment it is called, so the order matters. The model check covers the order. |
| DD5 | The table properties of module-owned types leave the context. Their owners use `Set<T>()`. | The context cannot name them any more. |
| DD6 | **`DatabaseConfigurator` is split by job.** Setting up SQLite or Postgres and applying the migrations go to `Lighthouse.Persistence`. Running the seeders goes to `Startup`, and picking the backup provider goes to `Platform/DatabaseManagement`. The moved half takes the service collection and a development flag instead of the web application builder, and gets its logger passed in, so the log lines stay the same. `LighthouseAppContextFactory` stays in the backend, in `Startup`, and uses the shared Postgres and SQLite setup instead of its own copy. Confirmed by the maintainer, 2026-12-28. | Everything about the database moves, only wiring stays. The factory must name the modules' assembly, which persistence cannot. Rejected: leaving both files whole in the backend (database setup outside the persistence assembly), and deleting the factory (`dotnet ef` would run the normal start-up code). |
| DD7 | `ICryptoService` moves beside its types and takes their namespace, `Models.Encryption`. This is the one exception to DD1. Its implementation stays in Platform. | The context needs the port, and it names nothing but `Models`. With its old namespace, the rule of A2b would flag it. |
| DD8 | The two special cases for connection mappings go behind **two markers** in `Data`, carried by the module's records. One says "a refused first row means another save was first" and supplies the message; the context asks the store with `GetDatabaseValuesAsync` and keeps today's fallback when the store cannot answer. The other says "a stale save is not retried". Neither is `IConcurrencyTokenEntity`. | The behaviour must stay the same, and the context must not know the types. `IConcurrencyTokenEntity` would also give the record a new token on insert, which it does not get today. |
| DD9 | The least Feature WIP becomes a constant in `Models`, which `FeatureWip` uses. | One owner of the number, below both. |
| DD10 | Dependencies point one way: migrations → persistence; backend → persistence and migrations; tests → all. | The compiler refuses the opposite. |
| DD11 | D6 and D7 of DISCUSS are accepted as written. | |

```
before                                     after
backend  <--reference--  migrations        backend --> migrations --> persistence (Data, Models)
backend  --copied DLL--> migrations           |                             ^
   (a loop, broken by build order)            +-----------------------------+
```

**Notes for the crafter.** DD3: the option compares its set of assemblies by value; compared by instance, every context
would get its own EF service provider, and EF fails after about 20. DD8: one save can add several mappings. The context
asks the store for each added one, stops at the first that is already stored and uses that one's message. The fallback
covers the whole loop.

## Wave: DESIGN / [REF] What else has to follow the move

| Place | What happens if it is forgotten |
|---|---|
| `Scripts/test-selection/path-classifier.sh` names files under `Models` | Connector tests are silently skipped for changes to shared models |
| 126 test files that find "the" assembly through a moving type, and the source-reading rules (`ProductionSource`) | Rules check the wrong assembly, or nothing, and stay green |
| `LighthouseArchitecture` and every rule anchored on a type that stays (`Program`, `UnitMetricsCaches`) | They lose sight of `Data` and `Models` |
| Source rules with their own folder root, such as `CategoryListOwnershipGuardTest`, `DependencySingleDecisionArchUnitTest`, `CalendarDayAnchorSeamArchUnitTest`, `FastWithManyFeaturesArchUnitTest`, `OverTimeReconstructionSeamArchUnitTest` and `JiraRouteLiteralsTest` | They scan only the backend folder and stay green. A3 checks each. |
| `CalendarDayAnchorSeamArchUnitTest` finds snapshot tables through the context's properties | A later module-owned snapshot table is invisible to it. It reads the EF model instead (A2b). |
| `test-path-classifier.sh` holds old `Models/` paths as text; the classifier knows only two project files | Its tests stay green with an outdated classifier, and a package change in the new project skips the connector tests |
| Lockfile and `BannedSymbols.txt` for the new project | The CI restore fails (see DV1), or a banned call is allowed in it |
| `TestDatabaseTemplate` (Story 6995) reads `Lighthouse.Migrations.Sqlite.dll` from the test output folder to name the copied database | A4 checks that the file is still there and is the fresh one. A stale file would hand tests an old database. |
| Stryker configuration and the mutation command | Changes in `Models` are no longer mutated |
| `Dockerfile`, the CI build action, `Create-Migration.ps1`, `Start-DevServer.ps1`, `e2e-throwaway.sh`, the examine scripts | They keep working, but carry a build order nobody needs. It is removed in A4. |

Version and licence lookups (`GetExecutingAssembly`, `typeof(DatabaseManagementService).Assembly`) all sit in files
that stay in the backend, so they are not affected.

## Wave: DESIGN / [REF] Slices, final cut (feature A)

| Slice | What you get | How it is proven | Size |
|---|---|---|---|
| A1 | The "before" numbers from one script that can be run again | The script prints the table; a second run agrees within D7's limit | S |
| A2a | The ground is ready: `DatabaseConfigurator` split (DD6), the encryption port and the Feature WIP constant moved (DD7, DD9), and one shared place where tests build a context | All existing tests stay green, and no model change on either database | M |
| A2b | Modules own their tables, and `Data` and `Models` stand alone, still in one assembly (DD2 to DD5, DD8) | No model change on either database. Both checks of P2, the compiled-code rule and the source check, each fail on a deliberate break. A context without module tables is refused, whichever context is built first. The two cases of DD8 behave as before on SQLite and Postgres. | M |
| A3 | Every architecture rule reads all production assemblies through one shared entry | The entry is tested with two assemblies, the backend and a small made-up one. A guard fails when a rule picks its own assembly, whether its anchor moves or stays, or finds nothing to check. | M |
| A4 | The new assembly and ordinary references; no copies, no build order (P3, P4) | A fresh clone builds and starts with one build. `Create-Migration.ps1` gives an empty migration on both. The rest: see "What proves A4". | M |
| A5 | The after numbers and the go or no-go in ADR-289 | The table; ADR-289, ADR-270 and `ARCHITECTURE.md` §4 updated | S |

A1 to A4 are one nwdes feature of five slices. A5 changes no production code and runs after it, because it measures the
accepted result. "A2" in the DISCUSS part means A2a and A2b.

A3 does not depend on A2. A4 needs A2b and A3. **Every commit builds.** In A4 the move and the least wiring that makes it
build are one commit; everything else is separate. A5 compares the last commit of A4 with the commit before A4.

**What proves A4.** CI checks the Standalone on Windows, Linux and macOS and the Docker image only after a push to
`main`, and skips macOS when `MACOS_RUNNER=skip`. Those jobs must have run and be green before A5. The Docker check
starts the image on SQLite only. **Helm needs its own check:** by default the chart installs the last *released* image,
and its CI job does not run for backend changes. So the A4 image from `main` is installed by setting `image.tag`, the
pod is checked to run that tag, and it must become ready.

**On a no-go,** the A4 commits are reverted. Files that others added to `Lighthouse.Persistence` since then are listed
and moved back by hand. A2 and A3 are worth keeping by themselves in my view: modules own their tables, and the rules no
longer depend on one assembly. X1 still leaves that to the maintainer.

## Wave: DESIGN / [REF] Prefactoring, laws and tests

- **Reuse:** the module configuration pattern, `IlDependencies` and `LighthouseArchitecture` are extended. New: the
  project, the option that names the module assemblies, the two markers of DD8. `DatabaseConfigurator` is split (DD6) as a
  separate, behaviour-free commit in A2a.
- **Stress cases:** a module forgets its table name (DD4 fails); a test builds a context without modules (DD3 fails);
  two contexts with different module sets in one process (DD3, tested in both orders in A2b);
  another session adds a reference from `Models` to a module during the work (A2b's rule fails).
- **Formal model:** not applicable. The claims are which references exist and whether the database model is unchanged.
  The compiler and EF decide both exactly; there is no protocol, state or timing to model.
- **Expensive tests in the area:** the architecture tests. In CI run 52332002911 they are 3,094 of 20,645
  results and 403 s of 4,199 s summed test time; the slowest classes are `KernelCatalogueArchUnitTest` (46 s)
  and `AccessModuleBoundariesArchUnitTest` (29 s). A3 changes them, and their time and memory are part of A1
  and A5. The two cases of DD8 are tested on SQLite only today
  (`ConnectionMappingFirstWriteRaceTest`, `ConnectionMappingEditTest`, `CopyMappingTest`). How a refused save is reported
  differs by database, so A2b adds one Postgres row for each, green before the change. No host test is added.
- **Test edits:** 119 test files (after Story 6995, 2026-12-28) set up the context's options themselves. A2a gives them one shared helper as a purely
  mechanical commit, so A2b changes one place. The rule "improve the tests you touch"
  does not apply to that commit; it applies to the classes A2b and A3 really change (confirmed by the maintainer,
  2026-12-28).
- **Mutation:** per feature on the changed production code, after A4, on the frozen feature code and before the nwdes feature closes; none for the pure move.

## Wave: DESIGN / [REF] Outline for feature B (Reports)

Not designed yet. It only shows that A leaves room for it.

```
persistence (Data, Models)
   ^
shared contracts: every module's Contracts, the parts of Platform.Host that Reports names, PercentileCalculator
   ^                    ^
Reports              backend (all other modules, API, start-up) --> Reports
```

`Contracts` may name only `Models` and other `Contracts` (rule R-C2), so they can sit between the two. B's design
checks this with the compiler in the same way. DD2 and DD3 already let a module in another assembly bring its tables.

## Wave: DEVOPS / [REF] Decisions (feature A, 2026-12-28)

| Id | Decision | Why |
|---|---|---|
| DV1 | `Lighthouse.Persistence` and both migration projects declare the same `RuntimeIdentifiers` and `PublishSingleFile` as the backend, and their lockfiles are renewed in A4. | They become part of what is published. Without this, the Windows and macOS publishes **fail in CI and only there**, because CI restores in locked mode (`NU1004`). Tried both ways in the throwaway copy. |
| DV2 | A4's local gate includes the three publish commands of `.github/actions/build-backend/action.yml` with `CI=true`, in a clean copy. | A normal local build cannot show the failure of DV1. |
| DV3 | The path classifier learns the new folder in A4: the `Models` rules for Jira and for all connectors, and the new project file. Its own test gets the new paths. The backend rule already matches the new folder. | Otherwise connector tests are silently skipped. |
| DV4 | A4 is pushed on its own, not together with other work. | It changes the solution and project files, so CI runs every live connector suite once. A tracker that is down would then be easy to tell apart from the move. |
| DV5 | The order-only build steps go in A4: the two migration builds in the `Dockerfile`, and the same steps in `Create-Migration.ps1`, `Start-DevServer.ps1`, `e2e-throwaway.sh` and the examine scripts. The post-build copies and the `Lighthouse.Backend/Migrations/*.dll` line in `.gitignore` go too. | P3. |
| DV6 | The mutation command names the project to mutate, `Lighthouse.Backend.csproj` today. Changes in `Models` or `Data` need `Lighthouse.Persistence.csproj`. `/mutation-testing` says so, in A4. | A run against the wrong project finds nothing to mutate. |
| DV7 | No new environment, secret, setting, alert or service target. | The deployed application is the same, in one more file inside the same package. |

### Tried in CI's own way (throwaway copy, 2026-12-28)

| Publish | Result |
|---|---|
| win-x64 single file, locked restore | Builds. Not started, for lack of a Windows machine. |
| osx-arm64, locked restore | Builds. Not started. |
| The Dockerfile's restore and publish settings | Builds; `Lighthouse.Persistence.dll` lies beside `Lighthouse.dll`. The image itself was not built. |

### Before the go or no-go (A5)

All of these on the A4 commit or a later one on `main`:

| Check | Where |
|---|---|
| Backend tests, live connectors, Sonar, SBOM | `backend`, `sonar-gates`, `sbom` |
| Upgrade and use on SQLite and Postgres, and with sign-in | `verifysqlite`, `verifypostgres`, `verifyauth` |
| Standalone on Linux, Windows and macOS | `package-linux-standalone`, `verifywindows`, `verifymacos`. A skipped macOS job does not count as green. |
| Docker image starts | `docker` |
| Helm | By hand in a local cluster, with `image.tag` set to the image CI built from `main`. The pod runs that tag and becomes ready. No tenant is used for this. |
| The list of third-party packages is the same as before | Compare the backend SBOM of the A4 run with the one before it |

### Going back

- **No database step.** The model does not change, so an instance can move between a version with A4 and one without it
  in both directions.
- **How:** revert the A4 commits, renew the lockfiles, move back files added since, run the full gates, push.
- **When at once, without waiting for A5:** an upgrade, a Standalone or the Docker image fails because of the move and
  the fix is not clear quickly.
- **A release in between** is allowed once the CI rows above are green. If one is planned before that, A4 waits for it.

### Usage data

N/A, because users see no change and there is no feature whose use could be counted.

### Measuring (D7)

A1's script runs alone on an idle machine and takes the shared heavy-run lock for the architecture tests and Stryker.
It writes its table to this folder. No measuring is added to CI.
