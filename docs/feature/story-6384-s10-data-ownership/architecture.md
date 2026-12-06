# Architecture brief: story\-6384\-s10\-data\-ownership

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, settled by CLAUDE.md and the touched code (EF entities, NUnit fixtures). Rules (b) and (c) and the catalogue are test-side architecture code: they read compiled IL (Mono.Cecil through IlDependencies) and the EF model, start no host and change no production behaviour.
```

#### D2

```text
Logical ownership only (D-6264-13): database FKs, cascades, joins and the single store stay; no physical separation, no schema change, no migration, no API or DTO change, no new domain event.
```

#### D3

```text
Owner vocabulary: the ADR-270 contexts (Organisation set-up, Tracker integration, Work Items, Forecasting, Promises, Flow metrics, Access, Licensing, Refinement, Reports) plus the Platform lane, which owns only UsageDataConsents. Owners follow the S08 aggregates (Q4, Q5, Q8, Q11) as tabled in feature-delta.md section Ownership table. Every mapped entity type, including the 8 entity tables without a DbSet and the 2 join tables, has exactly one owner.
```

#### D4

```text
One authority for ownership: the test-side catalogue Lighthouse.Backend.Tests/Architecture/DataOwnership/TableOwnership.cs (entity CLR type or shared join name -> owning context -> aggregate), with the owning context a closed enum OwningContext in its own file. ARCHITECTURE.md section 8 sub-section Who owns each table is its human view; when they disagree the code wins and section 8 is fixed in the same change. No test reads the prose.
```

#### D5

```text
Rule (b) owner-only writes: IL walk through IlDependencies (lambdas and async state machines counted against their writer, as AccessTablesSingleReaderArchUnitTest does). A write of table T is a call to a DbSet<T> or Set<T>() mutator (Add*, Update*, Remove*, Attach*), ExecuteUpdate*/ExecuteDelete* over IQueryable<T>, a write member of IRepository<T>, or a property setter of T. Writer context = namespace Modules.<C>; a RepositoryBase<T> subclass is the adapter of T owner; LighthouseAppContext is exempt. Three lists by type and table, compared both ways: cross-context writers, Platform writes by design, writers not yet in a module. Ceiling stated in the test summary: raw SQL text is not parsed; a method on another context entity is not seen as a write. Existing per-table single-writer and port rules stay.
```

#### D6

```text
Rule (c) no navigation into another context entity: reads the EF model built the way NoPendingModelChangesTest builds it (no connection opened). Every navigation and skip navigation whose declaring and target entity types have different owners in TableOwnership is an offender named Type.Navigation; hidden (private or field-backed) navigations count because they are in the model. A reflection pass adds unmapped public properties of entity types that return another context entity or a collection of it. Same-owner navigations (Portfolio.OwningTeam, Portfolio.Teams, connection to its options) are not offenders by definition.
```

#### D7

```text
Ratchet lists follow ADR-268: inline C# lists naming each offender, compared both ways (a new offender is named, a listed entry that no longer offends is named), only shrink. Each list lives in its own crafter-owned file under Architecture/DataOwnership (not the oracle, not a support), and the oracle reaches it by its fully qualified type name, reading an absent type as an empty list. So the oracle compiles before craft, its RED run names every current offender, the crafter records that output as the list, and a later slice that shrinks the list edits only the list file, never an approved oracle. Each list position has a made-up offender in a fixture namespace (Lighthouse.Backend.Modules.DataOwnershipFixtures.*), as ContextContractsArchUnitTest plants Modules.ContextContractsFixtures.
```

#### D8

```text
S10-1 pins both join tables with UsingEntity before any skip navigation goes, because EF names join columns after navigations and a rename is not expand-only. Pins use the shared-type Dictionary<string, object> join entity (no join navigations, so rule (c) sees no new pair) with today names from both snapshots: FeaturePortfolio(FeaturesId -> Features.Id cascade, PortfoliosId -> Portfolios.Id cascade, key FeaturesId+PortfoliosId, index PortfoliosId); DeliveryFeature(DeliveryId -> Deliveries.Id cascade, FeaturesId -> Features.Id cascade, key DeliveryId+FeaturesId, index FeaturesId). ForecastFingerprint maps HasOne<Portfolio>().WithOne().HasForeignKey<ForecastFingerprint>(PortfolioId) cascade, with the Portfolio property removed from the entity.
```

#### D9

```text
No formal model. No model for rules (b), (c) and catalogue completeness: they are static facts about compiled IL and EF metadata with no shared mutable state, no multi-step protocol, no concurrency and no crash window; the checker is the architecture test itself. No model for schema equality (R1, R2, R3): EF model differ HasPendingModelChanges, run by NoPendingModelChangesTest on both providers and by start-up Migrate, is the checker; R1-R3 stay INDETERMINATE until S1 runs it. No liveness claim: nothing must eventually happen; every check is a single synchronous evaluation.
```

#### D10

```text
Spike R1-R3 is the S1 check. R1 (navigation-only removal leaves both relational models equal to their snapshots), R2 (UsingEntity pin equals today schema), R3 (start-up Migrate accepts the model): open, owner S1 acceptance designer and crafter, answered by NoPendingModelChangesTest green and unmodified on both providers plus the migration container tests; answers recorded in feature-delta.md. If R1 or R2 fails the Story stops at (a)+(b), keeps rule (c) as a list with no removals and records why (product exit).
```

#### D11

```text
Open item W2 (Team deletion deleting FeatureWork rows) is not decided here: owner feature B (story-6384-s10-data-ownership-shrink, slice S10-7), settled by whether a unit-deleted event exists. In feature A TeamRepository -> FeatureWork is a listed cross-context writer.
```

#### D12

```text
The new ADR for the ownership rules is a product document written in S2 at docs/product/architecture with the next number on origin/main at write time (292 on origin/main f54f52524 today), not folded into ADR-291; ADR-270 gains one pointer line to the section 8 table. That file is the ADR authority; nwdes records no second ADR body for it.
```

#### D13

```text
S5 keeps DefaultSizeGuess.Portfolio: DefaultSizeGuess.ForNewPortfolio (Modules/WorkItems/Domain/DefaultSizeGuess.cs:34-36) sets Portfolio on an unsaved Portfolio so EF fills PortfolioId at insert, called by DefaultSizeGuessStore.StageForNewPortfolio from PortfoliosController create. That is insert-time fix-up, the condition under which the design keeps it, like LeafCapacity.Team. It stays on the rule (c) baseline.
```

#### D14

```text
S5 removes Team.WorkItems only; WorkItem.Team stays (mapping becomes Entity<WorkItem>().HasOne(wi => wi.Team).WithMany(), keeping FK TeamId, required-ness and delete behaviour). TeamUpdater logs the count of the team items tracked in that scope today (team.WorkItems.Count on the skip path and after UpdateTeamData); the replacement reads the same tracked count without the navigation, never the stored count. A characterisation oracle written before the edit pins both paths.
```

#### D15

```text
Carriers and owners: OwningContext (closed enum, test project, Architecture/DataOwnership) owns the context vocabulary; TableOwnership owns entity-to-owner facts; each ratchet list file owns its offender names; rule failures are NUnit assertion messages naming the offender (writer type and table, or Type.Navigation) and the direction (new or stale). No production carrier, effect, error type or per-process state is added; production edits are mapping and navigation removals only.
```

#### D16

```text
S5 seam for the logged item count: a Work Items role port ITrackedWorkItemCount (Modules/WorkItems/Contracts, one query OfTeam(int teamId) -> int) implemented by TrackedWorkItemCount in Modules/WorkItems/Adapters/Persistence over the scoped LighthouseAppContext, counting ChangeTracker.Entries<WorkItem>() whose TeamId equals the team id (Added, Unchanged, Modified and not-yet-saved Deleted; Entries runs DetectChanges first), registered scoped in WorkItemsModule. TeamUpdater resolves it from the same scope and calls it at the two places it reads team.WorkItems.Count today (skip path; after UpdateTeamData and the write-back stage). Measured why this equals today: TeamUpdater loads the team tracked through IUnitReader.FindTeam -> TeamRepository.GetById (no AsNoTracking, no Include of WorkItems), so team.WorkItems holds only what EF relationship fix-up adds: every WorkItem tracked in that scope context with that TeamId, from WorkItemService.UpdateWorkItemsForTeam (workItemRepository.ItemsOfTeam, new items, removals detached at Save) and from any TeamDataRefreshed handler that loads the team items tracked in the same scope. Rejected: UpdateTeamData outcome carrying the count (TeamDataService cannot see what the event handlers track after it, and the skip path never calls it; it would also put a persistence fact in an application result); counting stored rows through IWorkItemRepository (gives the stored count, a different number). The count is a persistence-tracking fact, so its owner is a Work Items persistence adapter; the port lives in Work Items Contracts because TeamUpdater is outside the module.
```
Governed slices: S5

### Constraints

#### K1

```text
NoPendingModelChangesTest green and unmodified on both providers after every mapping edit; build Lighthouse.Migrations.Sqlite and Lighthouse.Migrations.Postgres first (HintPath references) or the test answers about a missing assembly.
```

#### K2

```text
Behaviour-free: API routes, DTO shapes, responses, E2E, events, snapshot values, FKs, cascades (a Report still goes when its unit goes), single store and backup/restore unchanged; existing tests green unmodified except files declared as targets.
```

#### K3

```text
No schema change on either provider; a join-column rename is never allowed. Any unavoidable mapping change would be expand-only through Create-Migration.ps1 and ExpandOnlyMigrationGuard, which this feature does not expect.
```

#### K4

```text
No rule or list is loosened; existing per-table single-writer, port and ContextContracts rules stay unchanged; the Models-kernel exemption is unchanged.
```

#### K5

```text
One oracle file per slice, new, never shared; an earlier slice oracle or support of this feature is never edited; ratchet lists live in crafter-owned list files so a later slice shrinks them without touching an approved oracle.
```

#### K6

```text
Verification runs filtered to the slice oracle (plus NoPendingModelChangesTest where the mapping changes), never the whole Architecture namespace: its testhost needs about 13 GB. Live-connector categories never run.
```

#### K7

```text
Population bounds: today 45 DbSets, 8 entity tables without a DbSet, 2 join tables; the completeness test enumerates the EF model itself (no fixed count), so the bound is whatever the model maps. No input range applies: the rules read compiled code, not user input.
```

#### K8

```text
Test rules from .claude/skills/test-writing win over nWave defaults (no nine-run timing, no PBT density); no nWave scenario tags in code; comments only for a why, never internal ids. Default per-test budget; no derogation, no infrastructure suite.
```

#### K9

```text
Deviation from feature-delta.md rule (c) baseline: Portfolio.Teams is not an offender (Portfolio and Team are both Organisation set-up), and the S13 feature A navigations are gone; expected baseline at S4 is 12 entries, 11 after S5. The two-way check decides the exact list.
```

#### K10

```text
Logical ownership only; database FKs and cascades stay; no physical separation (Epic decision D-6264-13).
```

#### K11

```text
Eleven contexts are the owner vocabulary (D-6264-16); owners follow S08's aggregates (Q4, Q5, Q8, Q11) and ADR-270; every table has exactly one owner, the Platform lane holding only UsageDataConsents.
```

#### K12

```text
Two nwdes features because the Story needs more than five slices: this feature A (S10-1..5) and feature B (S10-6..9). Feature B runs after S13 feature B (maintainer, DESIGN hold 2026-12-05).
```

#### K13

```text
Pin both join tables with UsingEntity before any skip navigation goes, because EF names join columns after navigations and a rename is not expand-only; S10-1 lands before S13 feature B removes Portfolio.Features (maintainer, DESIGN hold).
```

#### K14

```text
Rules (b) and (c) are IL and EF-model architecture tests with inline lists compared both ways (ADR-268); repository-level and runtime enforcement are rejected. Rule (c) counts hidden navigations. No formal model: they are static facts about compiled code and EF metadata.
```

#### K15

```text
A new ADR (number from origin/main when written) records the ownership rules, not folded into ADR-291 (maintainer, DESIGN hold). W4 stays on the exception list with no separate follow-up Story.
```

#### K16

```text
Rigor per slice (maintainer, 2026-12-05): thorough for S10-1 and S10-5, standard for S10-2, S10-3, S10-4. AFK chain S13 A, S10 A, S13 B, S10 B. No review window: behaviour-free.
```

#### K17

```text
S13 feature A has shipped since the design measure (b354940a4): the Feature to WhenForecast/StartForecast navigations and the forecast rows' Team navigations are gone, so the rule (c) baseline starts shorter than the design's list of about 20; the two-way check yields the exact list and the delivering slices record the re-measured counts.
```

### Reuse

IlDependencies

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs\:14

Reuse

```text
Mono.Cecil IL walk (ReadModule, DependentsIn, MembersReferencingIn) already counts lambdas and async state machines against their writer; rule (b) reuses it rather than a second walker.
```

InlineBaseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InlineBaseline\.cs\:9

Reuse

```text
Existing two-way inline baseline comparison (ADR-268) used by the ratchets; rules (b) and (c) compare their lists through it rather than a new comparer.
```

NoPendingModelChangesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs\:17

Reuse

```text
The schema-equality checker for R1 and R2 on both providers, unmodified; rule (c) and the completeness test build the EF model the same way (no connection).
```

ContextContractsFixtures

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs\:2

Reuse

```text
Pattern only: planted offenders in a made-up Modules.<Fixture> namespace so a rule must name them; the new rules plant their own fixtures in Modules.DataOwnershipFixtures, no shared fixture file.
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Reuse

```text
Namespace-to-context mapping (ContractsOf, module namespaces) reused to derive a writer context from Modules.<C>; no second namespace table.
```

TableOwnership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs\:1

CreateNew

```text
No existing owner of entity-to-context facts: ContextContractsMembership maps namespaces, KernelCatalogue lists kernel types, ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest names a few moved types; none says which context owns a table, and kernel entities in Models have no namespace owner.
```

EachCrossContextEdgeHasOneOwningRuleArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EachCrossContextEdgeHasOneOwningRuleArchUnitTest\.cs\:1

Reuse

```text
Left unchanged: it owns namespace edges between contexts; rules (b) and (c) are about tables and entity navigations, which it cannot see because entities live in the Models kernel; no edge list is duplicated.
```

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
No parties that change apart: every touched type is in the one Lighthouse.Backend deployable or its test project and changes in the same commit; no wire, DTO or persisted format changes (schema equality is checked by NoPendingModelChangesTest).
```

agreement

```text
No shared contract changes: no DTO, route, wire format, event or schema; the join-table pin and navigation removals keep the relational model equal on both providers, and the catalogue is read only by this feature tests.
```

### Boundaries

```text
Developer and CI architecture-test run: dotnet test of Lighthouse.Backend.Tests filtered to Architecture.DataOwnership and NoPendingModelChangesTest (in-process boundary)
```

#### Driven ports

```text
Compiled Lighthouse.Backend assembly read as IL through IlDependencies
```

```text
EF Core model of LighthouseAppContext (Sqlite and Postgres providers), built without a connection
```

```text
Test project -> production assembly and EF model, read-only; production code never references the catalogue or the rules.
```

#### Failures

None.

### Observations

```text
Catalogue completeness verdict: the set of mapped entity types without an owner, owner entries without a mapped type, and module entities whose namespace context differs from their owner
```

NUnit outcome with named entities

```text
whether an owner assignment is semantically right; that is the S08 authority, reviewed by humans
```

```text
Rule (b) verdict: (writer type, table) pairs where the writer context differs from the table owner, split into new offenders and stale list entries
```

NUnit outcome naming writer and table

```text
writes through raw SQL text, and writes through a method of another context entity (stated ceiling)
```

```text
Rule (c) verdict: Type.Navigation entries whose declaring and target owners differ, split into new and stale
```

NUnit outcome naming Type\.Navigation

```text
in-memory non-entity types (SimulationResult) and FK-only edges, which are allowed
```

```text
Schema equality per provider: HasPendingModelChanges against the provider migration snapshot
```

NoPendingModelChangesTest pass or fail

```text
navigation names left stale in the snapshot text, which EF does not compare
```

### Equality

relational model

```text
Two mappings are equal when EF model differ reports no pending change on both providers: same tables, columns, keys, indexes, FKs and delete behaviour; navigation names are not part of equality.
```

ratchet list

```text
A list equals the measurement when the set of offenders the rule finds equals the set of names listed (order-free set equality, both directions).
```

### Constructors

None.

### Laws

#### L1

```text
Completeness: owners(TableOwnership) = mappedEntities(EF model) as sets, and each mapped entity has exactly one owner.
```

Invariant

Infrastructure

TableOwnership

##### Treatment

Finite

###### Cases

```text
today model: no unowned entity, no orphan entry
```

```text
planted: catalogue entry for a type not in the model is named
```

```text
planted: module entity in Modules.<C>.Domain with owner other than C is named
```

```text
Finite domain: the mapped entity set of one compiled model.
```

##### Evidence

None.

#### L2

```text
Ratchet two-way law: verdict passes iff found offenders = listed offenders; a new offender and a stale entry are each named.
```

Invariant

Infrastructure

InlineBaseline

##### Treatment

Finite

###### Cases

```text
listed set equals found set: pass
```

```text
planted fixture offender not listed: named as new
```

```text
listed entry no longer found: named as stale
```

```text
Finite set comparison over one compiled assembly and model; each direction has a planted witness.
```

##### Evidence

None.

#### L3

```text
Navigation-only removal and an explicit UsingEntity pin with today names leave the relational model equal on both providers (R1, R2).
```

Refinement

Infrastructure

LighthouseAppContext

##### Treatment

Finite

###### Cases

```text
Sqlite: no pending model changes after S1 and after S5
```

```text
Postgres: no pending model changes after S1 and after S5
```

```text
Two providers, checked by the EF differ, not generated input.
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
Every mapped table has exactly one owner context
```

```text
A context split later must guess ownership; a table could be claimed twice or by none
```

TableOwnership

```text
EF model entity types of LighthouseAppContext
```

TableOwnership catalogue entries

completeness test\, rule \(b\)\, rule \(c\)

```text
completeness test names unowned or orphan entries
```

```text
tables written only by raw SQL with no mapped entity are outside the EF model; none known today
```

#### C2

```text
No new cross-context write or navigation passes CI unnamed
```

```text
Silent coupling across contexts that blocks a later split
```

rule \(b\) and rule \(c\) tests

```text
compiled IL and EF model
```

IL walk and model walk

CI build

```text
test failure naming writer and table or Type.Navigation
```

```text
raw SQL text; methods on another context entity; reflection or dynamic writes; code outside the Lighthouse.Backend assembly
```

### States

Admitted

```text
listed cross-context writer, Platform writer or not-yet-in-module writer; listed cross-context navigation
```

None.

Excluded

```text
unlisted cross-context write or navigation; stale list entry; mapped entity with no owner or two owners; join column renamed
```

None.

Unknown

```text
writes by raw SQL text or through another context entity method
```

rule \(b\) ceiling\; shrinks as entities move into modules

### Models

None.

### Closure

```text
ownership catalogue and rules
```

Safety

Pass

DesignedNotBuilt

```text
Rules fail on any unlisted offender, planted fixtures prove each direction; not yet built.
```

##### Evidence

None.

```text
ownership catalogue and rules
```

Inhabitation

Pass

DesignedNotBuilt

```text
Today model admits a complete owner assignment (ownership table covers 45 DbSets, 8 no-DbSet tables, 2 joins); lists are produced from the RED run.
```

##### Evidence

None.

```text
ownership catalogue and rules
```

PublicReachability

Pass

DesignedNotBuilt

```text
Reached through the filtered dotnet test argv each slice declares.
```

##### Evidence

None.

```text
schema unchanged (R1-R3)
```

Safety

Pass

Indeterminate

```text
FK properties exist for every removed navigation and join names are read from both snapshots; EF differ not yet run (S1).
```

##### Evidence

None.

```text
ownership catalogue and rules
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: each check is one synchronous evaluation with nothing that must eventually happen.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: EF names join columns only from configuration once pinned. Negation: a later skip-navigation removal still renames a join column.
```

```text
FeaturePortfolio and DeliveryFeature columns
```

```text
none
```

```text
non-expand-only rename
```

```text
NoPendingModelChangesTest catches any rename on both providers
```

S1 crafter\; S13 feature B

#### Y2

Stressor

```text
Assumption: navigation removal changes no schema. Negation: R1 fails on a provider.
```

```text
schema
```

```text
stop at (a)+(b), rule (c) as list with no removals
```

```text
generating a migration to make it pass
```

```text
product exit recorded in feature-delta.md
```

S1 crafter\, host

#### Y3

Stressor

```text
Assumption: TeamUpdater logged count equals tracked count. Negation: replacement reads the stored count.
```

```text
logged item count on skip and update paths
```

```text
none
```

```text
a different logged number
```

```text
S5 characterisation oracle written before the edit
```

S5 crafter

#### Y4

Bypass

```text
Raw SQL, reflection, dynamic writes and entity methods of another context are invisible to rule (b)
```

```text
existing per-table single-writer and port rules
```

```text
stated ceiling in the test summary
```

```text
claiming full write coverage
```

```text
raw insert listed by type; entity-method writes shrink as S13 and module moves land
```

Epic 6511

#### Y5

SinglePointOfFailure

```text
TableOwnership is the one owner authority; a wrong assignment makes both rules judge wrongly
```

```text
S08 aggregate ownership
```

```text
none
```

```text
section 8 and catalogue disagreeing
```

```text
human review against S08 session-decisions; completeness test catches missing or orphan entries only
```

S2 reviewer\, maintainer

#### Y6

Stressor

```text
Second stressor set (walkthrough, not executed): baseline type renamed or moved so the oracle reads it as empty.
```

```text
rule strictness
```

```text
build goes red naming every offender
```

```text
silent pass
```

```text
fails safe: an empty list can only add failures
```

S3 and S4 crafters

#### Y7

Stressor

```text
Second stressor set (walkthrough): S13 feature B removes Portfolio.Features before S1 lands.
```

```text
join column FeaturesId
```

```text
none
```

```text
rename
```

```text
ordering fixed by maintainer: S10 A before S13 B; S1 is the first slice
```

host

### Architectural tests

#### T1

```text
Every mapped table has one owner; module entity namespace agrees with owner (S2)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.EveryTableHasOneOwnerArchUnitTest
```

#### T2

```text
Only the owner context writes its tables, three lists both ways (S3)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.OnlyTheOwnerWritesItsTablesArchUnitTest
```

#### T3

```text
No navigation into another context entity, hidden ones included, baseline both ways (S4)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.NoNavigationIntoAnotherContextsEntityArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
UsingEntity pins for FeaturePortfolio (line 311-313) and DeliveryFeature (line 602-604) with today names; ForecastFingerprint mapping (line 351) by Portfolio id without navigation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastFingerprint\.cs

Extend

```text
Remove the Portfolio navigation property (line 14); its only reader is the mapping line.
```

docs\/feature\/story\-6384\-s10\-data\-ownership\/feature\-delta\.md

Extend

```text
Record the R1, R2, R3 answers in the spike table.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

#### Verification

```text
dotnet build Lighthouse.Backend/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
dotnet build Lighthouse.Backend/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Data.JoinTablesArePinnedTest|FullyQualifiedName~NoPendingModelChangesTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Build both migration projects, then run JoinTablesArePinnedTest and NoPendingModelChangesTest on the EF model of LighthouseAppContext (Sqlite relational model, no host).
```

```text
FeaturePortfolio has columns FeaturesId and PortfoliosId, key (FeaturesId, PortfoliosId), FKs to Features and Portfolios with cascade, configured explicitly; DeliveryFeature has DeliveryId and FeaturesId, key (DeliveryId, FeaturesId), FKs cascade, configured explicitly; ForecastFingerprint has an FK PortfolioId to Portfolio with cascade and no navigation; NoPendingModelChangesTest green unmodified on both providers.
```

```text
Before the edit ForecastFingerprint still navigates to Portfolio, so the oracle fails naming ForecastFingerprint.Portfolio; a pin with a wrong column name or delete behaviour fails the oracle and NoPendingModelChangesTest; a join left to convention fails the explicit-configuration check.
```

##### Promises

P4

P6

#### Prefactoring

```text
None: per touched file, LighthouseAppContext.cs holds one top-level type (not-applicable, nothing moves); ForecastFingerprint.cs holds one type (not-applicable); feature-delta.md is a document (not-applicable).
```

```text
All behaviour; no move is made
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~NoPendingModelChangesTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

OnModelCreating

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:311

Extend

```text
The one owner of the EF mapping; pins and the id-only mapping go where the relationships are configured today.
```

ForecastFingerprint

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastFingerprint\.cs\:14

Extend

```text
Forecasting entity loses its navigation; id-only shape already used by ConnectionMappingRecord (HasOne<T>().WithMany().HasForeignKey).
```

JoinTablesArePinnedTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs\:1

CreateNew

```text
No test today pins join-table names or explicit configuration; NoPendingModelChangesTest checks equality but not that the join is configured independently of navigations.
```

R1

docs\/feature\/story\-6384\-s10\-data\-ownership\/feature\-delta\.md\:126

Extend

```text
The spike table already holds R1-R3 with INDETERMINATE; S1 fills the result column.
```

##### Impact

ef\-mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:311

UnchangedCompatible

```text
Relational model equal on both providers (checked by NoPendingModelChangesTest); only configuration explicitness changes.
```

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastFingerprint\.cs\:14

Changed

```text
Navigation property removed; no code reads it except the mapping line (grep of .Portfolio near ForecastFingerprint).
```

migration\-snapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:40

UnchangedCompatible

```text
Snapshots unchanged in both assemblies; no migration generated.
```

document

docs\/feature\/story\-6384\-s10\-data\-ownership\/feature\-delta\.md\:126

Changed

```text
R1-R3 results recorded.
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T4

```text
Join tables configured explicitly with today names; ForecastFingerprint by id only; no pending model change on either provider
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Data.JoinTablesArePinnedTest|FullyQualifiedName~NoPendingModelChangesTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs

Create

```text
The catalogue: entity type or join name -> owning context -> aggregate, one entry per mapped table.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OwningContext\.cs

Create

```text
Closed enum of the ten contexts plus the Platform lane; one type per file.
```

ARCHITECTURE\.md

Extend

```text
Section 8 Persistence gains sub-section Who owns each table, the human view of TableOwnership.
```

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md

Create

```text
New ADR for the ownership rules; number re-read from origin/main at write time and the path renamed if it moved (then report to host).
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
One pointer line to the section 8 table as the per-table form of its Owns column.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnershipEntry\.cs

Create

```text
Record for one catalogue entry (entity, owning context, aggregate), split from TableOwnership.cs by the one-type-per-file rule.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.EveryTableHasOneOwnerArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnershipFixtures\.cs

None.

None.

#### Public oracle

```text
Run EveryTableHasOneOwnerArchUnitTest: it enumerates the entity types of the LighthouseAppContext EF model (no connection) and compares them with TableOwnership, which it reaches by fully qualified type name, and checks the planted fixture owner pairs.
```

```text
Pass with today model: every mapped entity type (45 DbSets, 8 without DbSet, 2 joins) has exactly one owner; no entry without a mapped type; every entity under Modules.<C>.Domain is owned by C. Fixture rows: an unowned planted entity, an orphan entry and a namespace-disagreeing pair are each named.
```

```text
Before craft TableOwnership is absent, so the test fails naming every mapped entity as unowned; deleting one catalogue entry names that entity; adding an entry for a type not in the model names it; owning LeafCapacity by Work Items names the namespace disagreement.
```

##### Promises

P1

P6

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

TableOwnership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs\:1

CreateNew

```text
No existing owner of table-to-context facts (see shared reuse); test-side because only architecture tests read it.
```

OwningContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OwningContext\.cs\:1

CreateNew

```text
No closed context vocabulary type exists; ContextContractsMembership uses strings per module namespace and has no Platform lane or non-module owners.
```

Persistence

ARCHITECTURE\.md\:345

Extend

```text
Section 8 Persistence is the existing home for table facts; it gains one sub-section, no new document.
```

Owns

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
ADR-270 owns the context map and its Owns column; one pointer line, no restated table.
```

Ownership

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md\:1

CreateNew

```text
Maintainer decision: a new ADR for the ownership rules, not folded into ADR-291 or ADR-270.
```

TableOwnershipEntry

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnershipEntry\.cs\:1

CreateNew

```text
Part of the new catalogue; no existing type describes one table-to-owner entry.
```

##### Impact

test\-catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs\:1

Changed

```text
New file.
```

test\-enum

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OwningContext\.cs\:1

Changed

```text
New file.
```

document

ARCHITECTURE\.md\:345

Changed

```text
Section 8 gains the ownership table.
```

document

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
One pointer line.
```

document

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md\:1

Changed

```text
New ADR.
```

test\-catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnershipEntry\.cs\:1

Changed

```text
New file, read only by TableOwnership and the ownership rules.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: TableOwnership.cs, OwningContext.cs and the new ADR are new files (not-applicable, nothing to move); ARCHITECTURE.md and adr-270 are documents with no types (not-applicable).
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Create

```text
The three inline lists (cross-context writers, Platform writes by design, writers not yet in a module), filled from the RED run output.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.OnlyTheOwnerWritesItsTablesArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OwnerOnlyWriteFixtures\.cs

None.

None.

#### Public oracle

```text
Run OnlyTheOwnerWritesItsTablesArchUnitTest: IL walk of Lighthouse.Backend through IlDependencies for writes of each TableOwnership table, writer context from its Modules.<C> namespace, compared both ways with the three lists it reaches by type name; plus planted fixtures in Modules.DataOwnershipFixtures.
```

```text
Pass with today code and the three lists. Cross-context list at HEAD (grep-measured, the RED run gives the exact list): FeatureRankingService -> Features; TeamRepository -> FeatureWork; DemoBlockedHistoryBackfillHandler -> WorkItemBlockedTransitions and -> FeatureBlockedTransitions; WorkItemService -> Teams and -> Portfolios (FetchFingerprint); ForecastInputFingerprintStore -> Portfolios: 7 entries. Platform list includes SecretCustodyService -> OAuthCredentials and -> WorkTrackingSystemConnectionOption, DemoDataService per table, Platform seeders; not-yet-in-module list includes writing API controllers, OrphanedFeatureCleanupService and the Services seeders; their counts are not measured until RED. Fixture rows: a planted writer of another context table is named with writer type and table; a planted stale entry is named. The test summary states the ceiling.
```

```text
Before craft the lists are absent, so the RED run names every current offender; removing one list entry names that writer and table; a planted fixture that adds or ExecuteUpdates another context table is named; a listed entry whose write is gone is named as stale.
```

##### Promises

P2

P6

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

None.

##### Impact

test\-baseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Changed

```text
New file.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: WritesIntoAnotherContextsTable.cs is new (not-applicable); no existing file is touched.
```

reuse

```text
The one S3 target, WritesIntoAnotherContextsTable.cs, is a new list file declared once as a Create target. Nothing existing could hold the list: per-table single-writer rules cover single tables only. The IlDependencies reuse row names a code owner that S3 reads, not a target.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Create

```text
The inline baseline of Type.Navigation offenders, filled from the RED run output.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.NoNavigationIntoAnotherContextsEntityArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/CrossContextNavigationFixtures\.cs

None.

None.

#### Public oracle

```text
Run NoNavigationIntoAnotherContextsEntityArchUnitTest: walk every navigation and skip navigation of the LighthouseAppContext EF model (no connection) plus a reflection pass over unmapped public properties of entity types, owners from TableOwnership, compared both ways with the baseline it reaches by type name; plus a planted fixture model in Modules.DataOwnershipFixtures.
```

```text
Pass with the baseline. Expected at HEAD after S1 (re-measured; S13 feature A removed the forecast navigations): FeatureWork.Team, Feature.Portfolios, Portfolio.Features, Team.WorkItems, WorkItem.Team, Team.WorkTrackingSystemConnection, Portfolio.WorkTrackingSystemConnection, Delivery.Portfolio, Delivery.Features, LeafCapacity.Team, DefaultSizeGuess.Portfolio, Feature.Teams: 12 entries. Fixture rows: a planted public navigation and a planted private field-backed navigation into another context entity are each named as Type.Navigation; a planted stale entry is named.
```

```text
Before craft the baseline is absent, so the RED run names all 12; removing one entry names it; a hidden navigation that the rule skipped would leave the private fixture unnamed and fail; a same-owner navigation (Portfolio.OwningTeam) reported as offender fails the exact-set comparison.
```

##### Promises

P3

P6

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

NoPendingModelChangesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs\:17

Reuse

```text
Model-building recipe without a connection reused to obtain the EF model.
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

CreateNew

```text
No navigation baseline exists; ContextContracts edges are namespace edges and exempt the Models kernel.
```

##### Impact

test\-baseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

Changed

```text
New file.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: NavigationsIntoAnotherContext.cs is new (not-applicable); no existing file is touched.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs

Extend

```text
Remove the WorkItems collection navigation (line 31).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
Mapping at line 431-433 becomes Entity<WorkItem>().HasOne(wi => wi.Team).WithMany(), FK and delete behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs

Extend

```text
Lines 76 and 89 read team.WorkItems.Count; replaced by the same tracked count without the navigation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

```text
Line 226 names nameof(Team.WorkItems) in WhatTheSyncOwnsRatherThanTheOperator; the entry goes with the property.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

```text
Team.WorkItems leaves the baseline (the S4 two-way check names it as stale otherwise).
```

docs\/feature\/story\-6384\-s10\-data\-ownership\/feature\-delta\.md

Extend

```text
Record that DefaultSizeGuess.Portfolio stays (insert-time fix-up) and the re-measured baseline count.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/ITrackedWorkItemCount\.cs

Create

```text
Role port: how many of a team items the current scope tracks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCount\.cs

Create

```text
Adapter counting tracked WorkItem entries by TeamId through the scoped context ChangeTracker.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
Scoped registration of ITrackedWorkItemCount in AddWorkItems beside ITeamDataService (line 25), the method that registers the TeamUpdater collaborators, so every container that builds AddWorkItems (Program.cs:1314, WorkItemsModuleTest:39, OneFreshnessValueTest:363, OneRefreshPerUnitTest:349) resolves it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCountTest\.cs

Create

```text
Unit-level adapter test on relational SQLite: Added, Unchanged, Modified and pending-Deleted items of the team counted; stored-but-untracked items, saved-deleted items and other teams items not counted.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
Its member list (line 41) names Work Items types; the two new types join it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

```text
Builds TeamUpdater over a service provider; supplies ITrackedWorkItemCount where TeamUpdater now resolves it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

```text
Constructs TeamUpdater; same provider supply if needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs

Extend

```text
Constructs TeamUpdater; same provider supply if needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
Constructs TeamUpdater; same provider supply if needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/WorkItemsModuleTest\.cs

Extend

```text
Constructs TeamUpdater and checks module registrations; the new scoped registration may be asserted here.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Constructs TeamUpdater at the port; same provider supply if needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
The WorkItem row loses HeldBy once no kept Models type references WorkItem.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

#### Verification

```text
dotnet build Lighthouse.Backend/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
dotnet build Lighthouse.Backend/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TeamUpdaterLogsTheTrackedItemCountTest|FullyQualifiedName~TrackedWorkItemCountTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~Architecture.DataOwnership.NoNavigationIntoAnotherContextsEntityArchUnitTest|FullyQualifiedName~FetchShapingPropertyGuardTest|FullyQualifiedName~WorkItemsMembershipArchUnitTest|FullyQualifiedName~Update.TeamUpdaterTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On relational SQLite through ServicePortHarness (no host): store N work items for a team; in the scope TeamUpdater runs in, track only a different set: load a subset of the stored items tracked and add one unsaved new item for that team (Added), so tracked k differs from stored N. Skip path: the team needs item types, TeamUpdater refreshes it, and the refresh log ItemCount is read. Update path: ITeamDataService is a test double that, inside the same scope, loads part of the team items tracked, adds one, removes one and saves, then returns a SyncOutcome; the refresh log ItemCount is read. Also read the EF model of Team.
```

```text
On both paths ItemCount equals the number of the team items tracked in that scope at the moment of the read (k on the skip path; the tracked number after the double runs on the update path), not the stored count N, written out as literal numbers that the pre-change code already logs; the EF model of Team has no WorkItems navigation; WorkItem keeps its Team navigation and TeamId FK; NoPendingModelChangesTest green unmodified; rule (c) passes with 11 entries.
```

```text
Before the edit Team.WorkItems exists, so the model row fails while the count rows pass (characterisation); a replacement counting stored rows logs N and fails; one counting only Unchanged entries misses the Added item and fails; one that ignores the team id counts another team tracked items (the scenario tracks one) and fails.
```

##### Promises

P5

P3

#### Prefactoring

```text
None: per touched file, Team.cs, LighthouseAppContext.cs, TeamUpdater.cs and FetchShapingPropertyGuardTest.cs each hold one top-level type (not-applicable, nothing moves); NavigationsIntoAnotherContext.cs holds one type (not-applicable); feature-delta.md is a document. The characterisation of the logged count is the S5 oracle, committed before the edit.
```

```text
Logged item count, schema and all behaviour
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~TeamUpdaterTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:76

Extend

```text
Owner of the logged count; only its source changes.
```

Team

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:31

Extend

```text
Organisation set-up entity loses its navigation into Work Items (Q11, non-loading half).
```

ForNewPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuess\.cs\:34

Reuse

```text
Kept unchanged: relies on the Portfolio navigation for insert-time key fix-up, so DefaultSizeGuess.Portfolio stays.
```

OnModelCreating

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:432

Extend

```text
The one owner of the Team to WorkItem relationship mapping.
```

WhatTheSyncOwnsRatherThanTheOperator

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:224

Extend

```text
The guard keeps its rule; its list loses the removed property.
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

CreateNew

```text
Created by S4 (absent at design time, so recorded as new here); S5 only removes the Team.WorkItems entry from it.
```

R1

docs\/feature\/story\-6384\-s10\-data\-ownership\/feature\-delta\.md\:126

Extend

```text
The design notes on DefaultSizeGuess.Portfolio and the baseline count are recorded where the design keeps them.
```

IDefaultSizeGuessStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IDefaultSizeGuessStore\.cs\:1

Reuse

```text
Shape precedent for a Work Items Contracts role port with a persistence adapter over LighthouseAppContext; no existing port reports a tracked count, so ITrackedWorkItemCount is new.
```

ITrackedWorkItemCount

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/ITrackedWorkItemCount\.cs\:1

CreateNew

```text
No port reports a scope-tracked count: IWorkItemRepository and the Work Items readers count or return stored rows, which differ from the tracked set on the skip path and after removals.
```

TrackedWorkItemCount

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCount\.cs\:1

CreateNew

```text
The only code allowed to hold the context ChangeTracker for this fact is a Work Items persistence adapter (DefaultSizeGuessStore precedent).
```

AddWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:25

Extend

```text
The module owns its registrations; AddWorkItems registers ITeamDataService and the TeamUpdater path, not AddDefaultSizeGuess.
```

TrackedWorkItemCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCountTest\.cs\:1

CreateNew

```text
Unit-level test of the new adapter beside DefaultSizeGuessStoreTest.
```

DefaultSizeGuessValues

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:41

Extend

```text
Membership list gains the two new types.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Extend

```text
Existing tests of TeamUpdater supply the new port.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:1

Extend

```text
Existing test of TeamUpdater supplies the new port if its provider needs it.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:1

Extend

```text
Existing test of TeamUpdater supplies the new port if its provider needs it.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Extend

```text
Existing test constructing TeamUpdater supplies the new port if its provider needs it.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/WorkItemsModuleTest\.cs\:1

Extend

```text
Module test covers the new registration.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Extend

```text
Port scenario constructing TeamUpdater supplies the new port.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:410

Extend

```text
The kernel catalogue owns the measured blockers per kernel type; KernelCatalogueArchUnitTest names WorkItem as claiming HeldBy after Team.WorkItems goes, so the row drops it (stricter, not loosened).
```

##### Impact

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:31

Changed

```text
Navigation removed; readers TeamUpdater:76,89, mapping :432 and FetchShapingPropertyGuardTest:226 are all targets (grep of team.WorkItems, nameof(Team.WorkItems), Include over WorkItems: no other reader).
```

ef\-mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:432

UnchangedCompatible

```text
Relational model equal on both providers; checked by NoPendingModelChangesTest.
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:76

UnchangedCompatible

```text
Same logged number; pinned by the characterisation oracle.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:226

Changed

```text
Entry removed with the property; the guard is otherwise unchanged.
```

test\-baseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

Changed

```text
One entry removed.
```

document

docs\/feature\/story\-6384\-s10\-data\-ownership\/feature\-delta\.md\:126

Changed

```text
Records DefaultSizeGuess.Portfolio kept and the re-measured baseline count.
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/ITrackedWorkItemCount\.cs\:1

Changed

```text
New port.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCount\.cs\:1

Changed

```text
New adapter.
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:25

Changed

```text
One scoped registration in AddWorkItems beside ITeamDataService.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCountTest\.cs\:1

Changed

```text
New adapter test.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:41

Changed

```text
Two names added to the membership list.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

UnchangedCompatible

```text
Assertions unchanged; only the provider supplies the port.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:1

UnchangedCompatible

```text
Assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:1

UnchangedCompatible

```text
Assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

UnchangedCompatible

```text
Assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/WorkItemsModuleTest\.cs\:1

UnchangedCompatible

```text
Assertions unchanged unless a registration row is added.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

UnchangedCompatible

```text
Assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:349

UnchangedCompatible

```text
Calls only AddWorkItems over ServicePortHarness, which supplies LighthouseAppContext, and runs the real TeamUpdater (:267, :387); the port is registered there, so no edit.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs\:363

UnchangedCompatible

```text
Builds AddWorkItems over ServicePortHarness, which supplies LighthouseAppContext; gets the port with no edit.
```

composition\-root

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1314

UnchangedCompatible

```text
Calls AddWorkItems; gets the port with no edit.
```

test\-catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:410

Changed

```text
KernelBlocker.HeldBy removed from the WorkItem row; KernelCatalogueArchUnitTest passes with it removed (crafter probe, then restored).
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T5

```text
Team.WorkItems absent from the model and from the rule (c) baseline
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Architecture.DataOwnership.NoNavigationIntoAnotherContextsEntityArchUnitTest
```

##### Contract tests

None.

## ADRs

None.
