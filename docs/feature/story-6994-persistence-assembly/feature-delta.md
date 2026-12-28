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
