# Architecture brief: epic\-6474\-c\-levels\-in\-organization

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm: object_oriented, as CLAUDE.md and the module evidence it (OrganisationStructure aggregate with Level entities, outcome sum types, application services behind ports). Each domain decision has a data owner in Modules/OrganisationSetup/Domain; controllers in API/ only translate outcomes to HTTP; services in Application/Structure load, ask the aggregate, save and publish.
```

#### D2

```text
Domain carrier (Modules/OrganisationSetup/Domain/Structure/OrganisationStructure.cs): the structure holds a required leaf Level (ordinal 1, key Team) and an optional level above it (ordinal 2, key Portfolio), replacing the list checked for exactly two levels. Levels yields one or two levels in ordinal order. Its decisions: Rename (exists, RenameOutcome), RemoveLevelAbove(int unitsOnIt) returning LevelRemovalOutcome {Removed, StillHoldsUnits(count), NoLevelAbove}, AddLevelAbove(TermPair unit, TermPair item, DataFreshness) returning LevelAddOutcome {Added, AlreadyThere}. The leaf can never be removed because no operation takes it away; a third level is out of scope (Epic 6455) so AddLevelAbove refuses when level 2 exists.
```
Governed slices: S1, S3, S4

#### D3

```text
One truth for the structure words: the stored levels (Levels table via IOrganisationStructureStore) own the eight structure words. GET /api/latest/levels answers LevelView names from them. TerminologyService.GetAll answers each of the eight keys so that its rendered word (Value, or DefaultValue where Value is empty, as getTerm reads it) is the level word: while the level exists, Value is empty when the level word equals the row DefaultValue (a word nobody changed keeps its empty answer, as feature A promised and the Terminology list shows) and is the level word otherwise, whatever the row holds (so a renamed level is never hidden by an empty or stale row); while the level is removed, the row is answered as stored. The frontend Levels box renders LevelView names; every other screen keeps getTerm from useTerminology(). Any level write invalidates both TanStack keys, the page-fresh levels key and terminology-database, so every screen shows the new words. The four Terminology rows of a level are still written on a rename and an add-back, so a previous release rolled back to shows the same words.
```
Governed slices: S1, S3, S4

#### D4

```text
Driving adapter: one new controller Lighthouse.Backend/API/LevelsController.cs (controllers live in API/ in this repository; no module has an Http controller folder). Routes under api/v1/levels and api/latest/levels: GET levels [SignedInOnly] (S1); GET levels/upgrade-notes and POST levels/upgrade-notes/dismissals [RbacGuard SystemAdmin] (S2); PUT levels/{level}/names [LicenseGuard RequirePremium][RbacGuard SystemAdmin], the same guards as PUT terminology (S3); DELETE levels/{level} and POST levels [RbacGuard SystemAdmin, any licence] (S4). {level} is the stored level key (Team, Portfolio) that LevelView.Level carries.
```
Governed slices: S1, S2, S3, S4

#### D5

```text
Application ports and carriers, all in Modules/OrganisationSetup: reads go through the existing contract IOrganisationStructureQuery (Contracts), extended with UpgradeNotes; writes go through a new application service LevelAdministration (Application/Structure/ILevelAdministration.cs, LevelAdministrationService.cs) with Rename(levelKey, LevelNames), RemoveLevelAbove(), AddLevelAbove() and DismissTypeOnBothLevels(connectionId, type), each returning a closed outcome record (Application/Structure/LevelWriteOutcome.cs: Done, NotFound, NameMissing(Fields), StillHoldsUnits(Count, UnitPlural), ChangedMeanwhile, AlreadyThere). The bottom level cannot be named by RemoveLevelAbove, so refusing it is the controller job (DELETE levels/Team answers 400 leaf-level-cannot-be-removed) and the port has no outcome for it. Effects (store writes, event publication) stay in the service and adapters; the aggregate decides. Per-process state: none; LevelAdministrationService is scoped and holds no cache.
```
Governed slices: S1, S2, S3, S4

#### D6

```text
Concurrency: every structure write that depends on what it read (rename, remove, add back, and a Portfolio create) commits by compare-and-set on the existing OrganisationStructureRecord.ConcurrencyToken: IOrganisationStructureStore gains LoadForChange returning StructureForChange(OrganisationStructure, Guid ReadToken) and SaveIfUnchanged(StructureForChange) returning bool, implemented as ExecuteUpdateAsync on OrganisationStructures where Id = 1 and ConcurrencyToken = read (one affected row or nothing is written), inside one transaction run by the execution strategy (Postgres retrying strategy), and Save deletes the LevelRecord of a level the structure no longer holds. On a lost compare-and-set: a rename, removal or add-back is refused at once with 409 level-changed-meanwhile (the admin decided on what they saw, so they must see the new state); a Portfolio create rolls back, reads the token and level 2 again and retries, at most 2 retries (3 attempts) within the same request, because it loses to any unrelated rename or create and the person creating it decided nothing about the structure; level 2 gone on the re-read refuses with 409 level-removed, retries used up refuse with 409 level-changed-meanwhile. The house CAS idiom (ExecuteUpdateAsync plus affected-row count) is reused; a database-wide lock or serializable isolation was rejected as provider-specific.
```
Governed slices: S3, S4

#### D7

```text
Domain events, declared in Modules/OrganisationSetup/Contracts as IDomainEvent records and published by LevelAdministrationService after the commit: LevelRenamed(string Level) once per saved rename (S3) and LevelRemoved(string Level) once per removal (S4). No backend reactor is needed in this feature: no backend cache holds the words (TerminologyService reads the store per request) and a removed level holds no unit to refresh or forecast. Epic 6455 and the clients react to them later. Adding level 2 back publishes nothing, as DEVOPS decided no outcome reads it.
```
Governed slices: S3, S4

#### D8

```text
Usage data: UsageDataEventName.LevelRenamed = 34 (S3) and LevelRemoved = 35 (S4), name-only, appended to Lighthouse.Backend/Lighthouse.Backend/Models/UsageData/UsageDataEventName.cs and to the frontend UsageDataService name map, reported by the frontend through reportUsage after the 204 of the write, as every other name-only event is; each listed in docs/settings/usagedata.md by its slice. If trunk has taken 34 or 35 by build time, the slice takes the next free integer.
```
Governed slices: S3, S4

#### D9

```text
Frontend: one LevelService (services/Api/LevelService.ts, zod-parsed) and one hook useLevels() (hooks/useLevels.ts) over usePageFreshQuery with key levels, the only way any component learns the levels; useRbac() decides who sees System Admin controls; isPremium comes from the existing licensing hook the Terminology list already uses. Components live in pages/Settings/Organization: LevelsBox.tsx (S1, extended in S3 and S4), UpgradeNotesBox.tsx (S2), RenameLevelDialog.tsx (S3), RemoveLevelDialog.tsx (S4). The tab keeps slug terminology and testId terminology-tab (no URL, docs link or page object breaks); only its label becomes Structure & terms.
```
Governed slices: S1, S2, S3, S4

#### D10

```text
Loading and failure looks: Levels box (S1) reuses WidgetBody from pages/Common/MetricsView/WidgetShell.tsx for loading (dimmed, small spinner, no names) and ready only; its failure look is its own, Could not load the levels. with a Try again button calling askAgain, so WidgetShell and the copy of every other widget stay unchanged (WidgetBody offers Retry). After the upgrade box (S2): nothing while loading, nothing with no lines, one line Could not load the upgrade notes. with Try again on failure. Rename dialog (S3): opens with the names the box already holds (no fetch), Save disabled while saving, a failed save keeps the dialog open with Could not save. Try again. Remove and Add (S4): disabled while the levels load or the write runs; a failed write shows Could not save. Try again. in the confirmation or under the box, and a refusal because the level holds units refetches the levels so the disabled reason shows the current count. Surfaces that hide Portfolios read useLevels() and keep their two-level look while it loads or fails, so an install with two levels never flashes a Teams-only screen.
```
Governed slices: S1, S2, S3, S4

#### D11

```text
Context map: all work is Organisation set-up (ADR-270) on its UI surface Organization, tab Structure & terms (ADR-271, unchanged: a tab of Organization). New glossary terms: level above (the level that groups the level below), upgrade notes, Structure & terms. New events published by Organisation set-up: LevelRenamed, LevelRemoved; no other context reacts yet. Units, Access and Licensing are read only. ADR-270 glossary and ARCHITECTURE.md section 4 are updated at finalize.
```
Governed slices: S1, S2, S3, S4

#### D12

```text
Claim-to-checker map: the safety claim that no Portfolio exists while level 2 is removed, under racing removes, creates, deletes and add-backs, is checked by Quint (docs/feature/epic-6474-c-levels-in-organization/models/level_removal.qnt; quint run 20000 samples and quint verify with Apalache to 8 steps, both no violation; two mutants that drop either compare-and-set are found violating by quint run). Quint suffices because the claim is a state invariant; TLA+/TLC and Agda are not needed. Rename, terminology refusal, upgrade-note derivation and dismissal are pure or single-transaction functions: they are covered by laws with native example and seeded-generator tests (backend has no PBT library; the frontend has fast-check), not by a model.
```
Governed slices: S2, S3, S4

#### D13

```text
The per-level Data Freshness values stay on Organization, Refresh & ordering in this feature (Proposed decision confirmed): the Levels box only shows, renames and removes; moving them waits for a level page (Epic 6476 or 6455). A level 2 added back gets DataFreshness.NewInstallDefault, which the Refresh & ordering tab shows and lets the admin change.
```
Governed slices: S4

#### D14

```text
Remove and add back keep the connection mappings: the Portfolio-level rows of ConnectionMapping stay stored while level 2 is removed (no unit reads them, Connection mapping is slice 08) and serve again when it is added back. A later start finding Portfolios without level 2 (a previous release created them after a rollback) adds level 2 back with the seeded names in OrganisationStructureMigrator and logs it, so no stored Portfolio is ever without its level.
```
Governed slices: S4

### Constraints

#### K1

```text
Level names: each of the four names (unit singular, unit plural, item singular, item plural) must be non-empty after trimming whitespace; the authority sets no maximum length and none is added (same as Terminology today, which stores unbounded text).
```

#### K2

```text
Exactly one leaf level always exists; at most one level above it in this feature (a third level is Epic 6455). Only the level above may be removed, and only while it holds 0 Portfolios; any non-zero count refuses.
```

#### K3

```text
Licences and roles: rename is Premium and System Admin; remove and add back are System Admin on every licence; GET levels is for any signed-in user; the upgrade notes and their dismissal are System Admin only. Free-tier unit limits are unchanged.
```

#### K4

```text
New backend code lives in Modules/OrganisationSetup (plus API/LevelsController.cs as driving adapter); no repository or DbContext outside the module adapters; migrations are expand-only and generated with the CreateMigration script; American spelling in new code and copy; configurable terms rendered through the configured words; no customer identifiers; design targets are files.
```

#### K5

```text
Usage events LevelRenamed and LevelRemoved are name-only (no property, no level key, no names).
```

#### K6

```text
Maintainer, 2026-12-01: a level 2 added back after removal gets the seeded names (Portfolio, Portfolios, Feature, Features), not the names it had before.
```

#### K7

```text
Maintainer, 2026-11-27: renaming levels stays Premium and System Admin only, like the rest of Terminology (reverses M7 and D16). Removing level 2 and adding it back are free on every licence, System Admin only.
```

#### K8

```text
Maintainer, 2026-11-27: Teams only is removing the empty level 2, not a switch; the hidden-level API of A-D17 (404 level-switched-off), refresh pauses for hidden units and the off-level row on Connection mapping fall away.
```

### Reuse

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:7

Extend

```text
Owns the levels and already decides Rename; removal and add-back are decisions about its own data, so they belong here. The exactly-two check is replaced by a required leaf plus optional level above.
```

IOrganisationStructureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IOrganisationStructureStore\.cs\:5

Extend

```text
The one store of the structure; gains LoadForChange/SaveIfUnchanged for compare-and-set and deletes a removed level record.
```

OrganisationStructureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:9

Extend

```text
Its record already carries the ConcurrencyToken the CAS needs; no new table for the structure.
```

IOrganisationStructureQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs\:3

Extend

```text
Already the published read of levels (LicenseGuard reads it); GET levels and the upgrade notes are reads of the same structure, so no second query port.
```

TerminologyWords

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/TerminologyWords\.cs\:10

Extend

```text
Already owns the eight structure keys (NamesALevel) and the mapping between keys and levels; gains the seeded names of the level above and tolerates a structure with one level. No frontend copy of the eight keys: GET terminology/all marks them.
```

TerminologyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:16

Extend

```text
Owns Terminology reads and writes; its in-place level renaming is replaced by a refusal of the eight keys (S3) and its answers come from the level (S1/S4).
```

TypesOnBothLevels

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:90

Reuse

```text
Already computes the types on both levels of a connection; the upgrade notes read it instead of recording the overlap at upgrade.
```

NeedsItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:30

Reuse

```text
Feature B stores the needs-item-types mark and every save clears it; the notes derive their needs-a-type lines from it, so a line leaves by itself without a second record.
```

LevelAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessService\.cs\:10

CreateNew

```text
LevelFreshnessService is the closest owner of level writes but answers freshness only and is also the scheduler policy (IDataFreshnessPolicy); folding naming and the level lifecycle into it would mix two reasons to change. No other service writes the structure.
```

UpgradeNoteDismissalStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/AppSettingStore\.cs\:1

CreateNew

```text
AppSettingStore holds one string per key; a set of (connection, type) pairs encoded into one string would need parsing and a read-modify-write race. A small table with a unique index makes a second dismissal a no-op.
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs\:16

CreateNew

```text
TerminologyController serves terms, not levels; levels are a resource of their own (GET, PUT names, DELETE, POST) and a separate controller keeps each under one route.
```

usePageFreshQuery

Lighthouse\.Frontend\/src\/hooks\/usePageFreshQuery\.ts\:1

Reuse

```text
The house keyed shared read with isFailed and askAgain; useLevels is one call to it, as useRbac is.
```

WidgetBody

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WidgetShell\.tsx\:223

Reuse

```text
Gives the dimmed-under-a-spinner and could-not-load looks CLAUDE.md asks to reuse.
```

CreatePortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:34

Extend

```text
The one writer of Portfolios (no other Add call site in the backend); the level-exists check and the CAS go here.
```

UnitsOn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitDirectory\.cs\:6

Reuse

```text
Lists the units of a level; S4 counts the Portfolios on level 2 with it. The upgrade notes do not read it: the structure registration (AddOrganisationStructure) must resolve without the unit repositories, so they read through IUpgradeNoteSources.
```

Rename

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:34

Reuse

```text
Already decides a rename and refuses an empty name; S3 calls it.
```

TerminologyConfiguration

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx\:23

Extend

```text
The Terminology list and its Premium explanation; S3 filters level entries and lends its Premium explanation to Edit.
```

OrganisationStructureMigrator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:19

Extend

```text
Already the start-up step that reconciles what an older release wrote; the S4 add-back repair belongs with it.
```

UnitRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs\:7

Extend

```text
Owns the problem bodies of unit saves; S4 adds level-removed and level-changed-meanwhile.
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:112

Extend

```text
Already decides whether Portfolios and Add Portfolio show; S4 adds the one-level case.
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.tsx\:38

Extend

```text
Owns the navigation links; S4 hides Features with one level.
```

UsageDataEventName

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs\:139

Extend

```text
The append-only list of usage events; S3 and S4 append.
```

TerminologySchema

Lighthouse\.Frontend\/src\/models\/Terminology\.ts\:11

Extend

```text
The Terminology wire shape; S3 adds namesALevel.
```

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
HTTP api/latest/levels (API/LevelsController.cs) calling IOrganisationStructureQuery and ILevelAdministration; HTTP PUT api/latest/terminology (API/TerminologyController.cs) calling ITerminologyService; HTTP POST api/latest/portfolios calling IUnitLifecycle.CreatePortfolio
```

#### Driven ports

```text
IOrganisationStructureStore (Adapters/Persistence/OrganisationStructureStore.cs)
```

```text
IConnectionMappingStore (Adapters/Persistence/ConnectionMappingStore.cs)
```

```text
IUpgradeNoteDismissalStore (Adapters/Persistence/UpgradeNoteDismissalStore.cs, new)
```

```text
IUnitDirectory (unit counts and units needing item types)
```

```text
IRepository<TerminologyEntry> (rows dual-written)
```

```text
IDomainEventDispatcher (LevelRenamed, LevelRemoved)
```

```text
API controllers -> Modules/OrganisationSetup Contracts and Application ports -> Domain/Structure; adapters implement Application ports; Domain reaches only the shared kernel; no other module reaches OrganisationSetup internals (OrganisationSetupModuleBoundariesArchUnitTest).
```

#### Failures

##### B1

```text
A rename, removal or add-back loses its compare-and-set; or a Portfolio create loses it on its first attempt and on both of its 2 retries
```

Refusal

```text
409 level-changed-meanwhile; nothing written. The level UI shows Could not save. Try again.; the Portfolio form shows its existing save failure. A create whose re-read finds level 2 removed answers 409 level-removed instead.
```

##### B2

```text
The database is unreachable during a level write
```

Indeterminate

```text
500 from the host; the transaction rolls back; the UI keeps the dialog with Could not save. Try again.
```

##### B3

```text
GET levels before the structure exists (NotMigrated)
```

Refusal

```text
503 levels-not-built with a message saying the start-up step builds them; the box shows its failure look
```

### Observations

```text
GET api/latest/levels: the ordered list of levels with key, ordinal, unit singular/plural, item singular/plural (and from S4 the count of units on the level)
```

LevelsResponse JSON

```text
which request wrote the names, whether a name equals its default, the freshness value, the connection mappings
```

```text
GET api/latest/terminology/all: the eight structure keys answered with the words of their level (namesALevel true from S3)
```

TerminologyEntry\[\] JSON

```text
whether a word came from the level or the row while the level exists
```

```text
Write outcome of a level write: HTTP status and problem code (level-name-missing, level-not-found, level-holds-units, level-changed-meanwhile, level-exists, leaf-level-cannot-be-removed, level-removed, terminology-key-on-level) with the facts the message needs
```

HTTP status plus problem details

```text
a refusal before reading from one after reading; both leave the store unchanged
```

```text
Domain events published on the dispatcher: LevelRenamed(level), LevelRemoved(level)
```

IDomainEvent records seen by a test dispatcher

```text
the names written
```

### Equality

GET levels

```text
Two structures are equal when GET levels answers the same ordered keys and names; freshness, record ids and the token are not observed.
```

### Constructors

OrganisationStructure\.Seed

Seed\(TermPair teamUnit\, TermPair workItem\, TermPair portfolioUnit\, TermPair feature\) \-\> OrganisationStructure \(two levels\)

OrganisationStructure\.Load

internal OrganisationStructure\(Level leaf\, Level\? above\) \-\> OrganisationStructure\; the store maps the stored records\, refusing a stored set without a leaf

OrganisationStructure\.AddLevelAbove

AddLevelAbove\(TermPair unit\, TermPair item\, DataFreshness freshness\) \-\> LevelAddOutcome

OrganisationStructure\.RemoveLevelAbove

RemoveLevelAbove\(int unitsOnIt\) \-\> LevelRemovalOutcome

### Laws

#### L1

```text
The structure always holds exactly one leaf level (ordinal 1) and zero or one level above it (ordinal 2), for every sequence of Rename, RemoveLevelAbove and AddLevelAbove.
```

Invariant

Domain

OrganisationStructure

##### Treatment

Finite

###### Cases

```text
seed, remove, add, remove again
```

```text
remove when absent gives NoLevelAbove
```

```text
add when present gives AlreadyThere
```

```text
remove with 1 unit gives StillHoldsUnits(1) and keeps the level
```

```text
Two levels and three operations form a finite state space; the cases cover every transition.
```

##### Evidence

None.

#### L2

```text
No Portfolio exists while level 2 is removed, under any interleaving of removes, Portfolio creates, Portfolio deletes and add-backs.
```

Invariant

Infrastructure

OrganisationStructureStore

##### Treatment

Finite

###### Cases

```text
removal committed first: a racing create is refused with level-removed
```

```text
create committed first: the racing removal is refused (ChangedMeanwhile, then StillHoldsUnits on retry)
```

```text
The interleavings are checked by the Quint model; the executable projection is two example tests on the application service with a store fake that commits the competing write between read and commit, plus one SQLite test of the conditional update.
```

##### Evidence

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/level\_removal\.qnt

### Refuted

```text
Checking that level 2 exists before inserting a Portfolio, and that no Portfolio exists before removing level 2, is enough.
```

```text
Check-then-act across two transactions; the carrier (two independent rows) lets both commit.
```

```text
create reads level 2, removal counts 0 and commits, create inserts: one Portfolio with level 2 removed (quint run on mutants/level_removal_create_no_cas.qnt)
```

```text
An empty Terminology row value is answered empty and screens use the default word, so the levels can keep the word.
```

```text
After PUT levels names, the level holds the new word but GetAll answers the empty row, and getTerm falls back to defaultValue: the rename would be invisible.
```

```text
row team Value empty; rename level 1 to Squad; GET terminology/all answers Value empty, the screen says Team
```

```text
TerminologyService answers every structure key with the level word as its Value.
```

```text
It conflates the rendered word with the stored override: an unchanged word must keep its empty Value, which feature A promised (TwoLevelsFromTerminologyTest) and the Terminology list reads as not overridden. The carrier distinction is Value (override, may be empty) versus rendered word (Value or DefaultValue).
```

```text
workItem row Value empty, DefaultValue Work Item, level 1 item Work Item: the answer Value Work Item fails The_eight_words_of_Terminology_read_the_same_after_the_upgrade on Sqlite and Postgres
```

### Claims

#### C1

```text
A structure without a leaf level cannot be built.
```

```text
Every Team would lose its level: no freshness, no names, the screens throw.
```

OrganisationStructure

```text
stored level records; seeded words
```

OrganisationStructure\(Level leaf\, Level\? above\)

TerminologyWords\.Of\, LevelFreshnessService\, OrganisationStructureQuery

```text
GET levels always lists level 1
```

```text
A hand-edited database without the Team level record: the store refuses to load it with a WHAT/WHY/HOW message (runtime check kept). C# checks the constructor shape at compile time; the stored data is checked at load only.
```

#### C2

```text
No rename stores an empty or whitespace name.
```

```text
Screens would render an empty word for Teams or Features.
```

OrganisationStructure

```text
PUT levels/{level}/names body
```

OrganisationStructure\.Rename

LevelAdministrationService

```text
400 level-name-missing naming the field; GET levels unchanged
```

```text
PUT terminology no longer writes the eight keys (S3); a hand edit of the Levels table is not checked.
```

### States

Admitted

```text
two levels; level above present with 0..n Portfolios
```

OrganisationStructure

Admitted

```text
one level (leaf only) with 0 Portfolios
```

OrganisationStructure

Excluded

```text
no leaf level (constructor refuses)
```

OrganisationStructure

Excluded

```text
Portfolios stored while the level above is removed (CAS; repaired at start if a previous release wrote one)
```

OrganisationStructureStore

Excluded

```text
three or more levels in this feature (AddLevelAbove refuses AlreadyThere)
```

OrganisationStructure

Unknown

```text
a previous release running alongside this one against the same database while level 2 is removed
```

maintainer \(deployment practice\: one version per database\)

### Models

Quint

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/level\_removal\.qnt

##### Properties

noPortfolioWithoutLevel2

Invariant

```text
level 2 exists or no Portfolio exists
```

OrganisationStructure\.LevelAbove\, Portfolios

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:7

retriesBounded

Invariant

```text
no Portfolio create attempts more than MAX_RETRIES retries
```

UnitLifecycleService\.CreatePortfolio retry count

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:34

##### Atoms

State

level2

OrganisationStructure\.LevelAbove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:7

None.

State

portfolios

LighthouseAppContext\.Portfolios

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

None.

State

token

OrganisationStructureRecord\.ConcurrencyToken

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureRecord\.cs\:13

None.

Action

removeRead

LevelAdministrationService\.RemoveLevelAbove \(LoadForChange and unit count\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

```text
one read of the structure row and one count; no lock held
```

Action

removeCommit

OrganisationStructureStore\.SaveIfUnchanged

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:24

```text
one transaction: delete the level record and ExecuteUpdate the token where it equals the read; rolled back unless one row is affected
```

Action

createRead

UnitLifecycleService\.CreatePortfolio \(LoadForChange\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:34

```text
one read of the structure row
```

Action

createCommit

UnitLifecycleService\.CreatePortfolio \(insert plus SaveIfUnchanged\, bounded retry\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:34

```text
one transaction per attempt: insert the Portfolio and ExecuteUpdate the token, rolled back unless one row is affected; on a lost CAS the next attempt re-reads token and level 2 (at most 2 retries, MAX_RETRIES), then 409 level-changed-meanwhile; level 2 gone refuses 409 level-removed
```

Action

addBack

LevelAdministrationService\.AddLevelAbove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

```text
one transaction with CAS
```

Action

deletePortfolio

UnitLifecycleService\.Delete

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:48

```text
queued delete; lowers the count only
```

Constant

MAX\_RETRIES

UnitLifecycleService retry bound \(2\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:34

None.

##### Assumptions

```text
One remover, two Portfolio creators, unbounded add-backs and deletes; the database applies the compare-and-set update of one row atomically (SQLite single writer, Postgres row lock with re-check of the WHERE on the latest row version).
```

```text
Unit deletion needs no CAS: it can only lower the count.
```

```text
The previous release, which writes Portfolios without the CAS, is outside the model; its effect is repaired at the next start (risk record).
```

##### Mutants

###### N3

```text
Portfolio create retry re-reads the token but keeps the level 2 it read first: quint run finds a Portfolio while level 2 is removed (mutants/level_removal_retry_stale_level.qnt).
```

###### Kills

noPortfolioWithoutLevel2

###### N4

```text
Portfolio create commits without comparing the token (check-then-act): quint run finds a Portfolio while level 2 is removed (mutants/level_removal_create_no_cas.qnt).
```

###### Kills

noPortfolioWithoutLevel2

###### N5

```text
Removal commits without comparing the token: quint run finds a Portfolio while level 2 is removed (mutants/level_removal_remove_no_cas.qnt).
```

###### Kills

noPortfolioWithoutLevel2

### Closure

```text
no Portfolio without level 2
```

Safety

Pass

DesignedNotBuilt

```text
With the bounded create retry modelled: quint run 20000 samples and quint verify to 8 steps found no violation of noPortfolioWithoutLevel2 and retriesBounded; all three mutants (create without CAS, removal without CAS, retry with a stale level read) are found violating.
```

##### Evidence

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/receipts\/run\_safe\.txt

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/receipts\/verify\_safe\.txt

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/receipts\/run\_mutant\_create\_no\_cas\.txt

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/receipts\/run\_mutant\_remove\_no\_cas\.txt

docs\/feature\/epic\-6474\-c\-levels\-in\-organization\/models\/receipts\/run\_mutant\_retry\_stale\_level\.txt

```text
one or two levels reachable from the seed
```

Inhabitation

Pass

DesignedNotBuilt

```text
Seed builds two levels; RemoveLevelAbove(0) builds the one-level state; AddLevelAbove builds two again; each is a finite example test on the aggregate.
```

##### Evidence

None.

```text
levels and their writes reach the user
```

PublicReachability

Pass

DesignedNotBuilt

```text
store -> OrganisationStructureQuery / LevelAdministrationService -> LevelsController (GET, PUT names, DELETE, POST) -> LevelService.ts -> useLevels -> LevelsBox on Organization, Structure & terms; each slice oracle drives the application service and the frontend support renders the box.
```

##### Evidence

None.

```text
level writes
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: every operation is one synchronous request that commits or refuses within it; nothing waits for eventual progress. A refused CAS is answered to the caller (Try again), and a Portfolio create retries at most twice before refusing.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: only this release writes Portfolios. A rollback to the previous release creates a Portfolio while level 2 is removed, then the install is upgraded again.
```

```text
The Portfolio and its data
```

```text
Level 2 comes back with the seeded names at the next start, logged
```

```text
A stored Portfolio with no level; a start that fails
```

```text
Names the admin may expect differ until renamed
```

OrganisationStructureMigrator

#### Y2

Stressor

```text
Assumption negated: a removal and a create never race. Two admins remove level 2 and create a Portfolio at once.
```

```text
noPortfolioWithoutLevel2
```

```text
One of the two is refused (409 level-changed-meanwhile or level-removed)
```

```text
Both commit
```

```text
None in the model; runtime relies on the provider honouring the conditional update
```

OrganisationStructureStore

#### Y3

Stressor

```text
Assumption negated: the levels read succeeds. GET levels fails or is slow.
```

```text
Screens keep their two-level look; nothing is hidden by a failed read
```

```text
Levels box failure look with Try again; the After the upgrade box shows its own failure line
```

```text
An empty box that reads as no levels; hiding Portfolios because the read failed
```

```text
An install with one level briefly shows the Features link until the read lands
```

useLevels

#### Y4

Stressor

```text
Assumption negated: the Terminology row and the level agree. A row was hand-edited or written by the previous release after a rename.
```

```text
Screens show the level words while the level exists
```

```text
The row disagrees in storage
```

```text
Two words for one level on two screens
```

```text
After removal the row word is shown nowhere
```

TerminologyService

#### Y5

SinglePointOfFailure

```text
The structure row token serializes every structure write and every Portfolio create.
```

```text
Correctness under contention
```

```text
A create retried up to twice, then 409 level-changed-meanwhile
```

```text
A silently lost create
```

```text
Spurious refusals only under concurrent Portfolio creates, rare in practice
```

UnitLifecycleService

#### Y6

Bypass

```text
Deserialization of stored records: OrganisationStructureStore.Load maps rows straight to Level; a database without the Team level record loads nothing usable.
```

```text
No structure without a leaf reaches a consumer
```

```text
Load throws with WHAT/WHY/HOW naming the missing Team level and the start-up step that writes it
```

```text
A null leaf
```

```text
Hand-edited databases are not repaired automatically
```

OrganisationStructureStore

#### Y7

Stressor

```text
Second stressor set (walkthrough, not execution): a dismissal of a type line whose type is later removed from one level and added back by slice 08.
```

```text
Dismissal is keyed by connection and type, case-insensitive
```

```text
The line stays dismissed; slice 08 shows its own lasting warning next to the type
```

```text
A dismissal that hides a needs-a-type line
```

```text
An overlap re-created later is not shown again in After the upgrade
```

UpgradeNoteDismissalStore

#### Y8

Stressor

```text
Second stressor set (walkthrough): RBAC switched off (every caller is System Admin) and a free licence.
```

```text
Remove and add back work on every licence; rename stays disabled with the Premium explanation
```

```text
Every signed-in user sees System Admin controls, as everywhere when RBAC is off
```

```text
Rename allowed on the free tier
```

```text
None
```

LevelsController

### Architectural tests

#### T1

```text
New types stay in their Organisation set-up layers: Domain reaches only the kernel, Application reaches no API, adapter, data layer or EF Core; covers every later type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest
```

#### T2

```text
LevelRenamed and LevelRemoved are declared in the Organisation set-up Contracts, the context that publishes them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~DomainEventsLiveWithTheirPublisherArchUnitTest
```

#### T3

```text
No repository or DbContext outside the module adapters (the new UpgradeNoteDismissalStore and the CAS in OrganisationStructureStore are adapters).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~RepositoryLeakRatchetArchUnitTest
```

#### T4

```text
Usage events are emitted only through the usage-data seam and carry nothing but their name.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UsageDataPayloadPurityTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UsageDataPayloadPurityTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Create

```text
GET api/latest/levels [SignedInOnly]: Migrated -> 200 levels; NotMigrated -> 503 levels-not-built
```

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.ts

Extend

```text
Organization tab label Terminology -> Structure & terms; slug and testIds unchanged
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/TerminologyTab\.tsx

Extend

```text
Renders LevelsBox above the existing Terminology box
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Create

```text
Read-only Levels box with loading, failure and ready looks
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Create

```text
getLevels with zod parse of GET levels
```

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts

Create

```text
Level type and zod schema
```

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts

Create

```text
The one shared levels read (usePageFreshQuery, key levels)
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
Registers levelService
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs

Extend

```text
AnsweredFrom answers a structure key with empty Value when the level word equals the row DefaultValue, and with the level word otherwise (also for an empty or stale row), so Value-or-DefaultValue always equals the level word
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~LevelsShownTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/LevelsBox.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~LevelsWireContractTest
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

None.

None.

#### Public oracle

```text
Backend: a seeded structure whose levels were renamed through the structure store (Squad/Squads, Task/Tasks on level 1), read through IOrganisationStructureQuery.Structure as LevelsController answers it. Frontend: render the Structure & terms tab with a LevelService that answers two levels, that never answers, and that fails then succeeds on Try again.
```

```text
Backend answers two levels in ordinal order with the renamed words on level 1 and Portfolio/Portfolios, Feature/Features on level 2. The tab is labelled Structure & terms; the box reads Your organization has two levels. and one row per level: 1, Squad · Squads, Task · Tasks, Where the work is done; 2, Portfolio · Portfolios, Feature · Features, Groups the level below; no types column and no Edit. While loading: the box is dimmed under a spinner and shows no names. On failure: Could not load the levels. with Try again, which loads the levels.
```

```text
A box that renders default words instead of the stored ones, an empty box or names while loading, a failure that looks like no levels, or a tab still labelled Terminology.
```

##### Promises

P1

#### Prefactoring

```text
L1 file layout, one decision per touched file. models/Settings/settingsAreas.ts holds several types that are not variants of one sum type (SettingsAreaSlug, SettingsTabSlug, SettingsAccess, WhoMayOpen, SettingsArea, SettingsTab): split-now, moving SettingsArea with SettingsAreaSlug to models/Settings/SettingsArea.ts, SettingsTab with SettingsTabSlug and WhoMayOpen to models/Settings/SettingsTab.ts, SettingsAccess to models/Settings/SettingsAccess.ts, leaving the constants and functions in settingsAreas.ts and updating importers, in a separate refactor commit before the label change it eases. TerminologyTab.tsx: not-applicable, one component. ApiServiceContext.ts: not-applicable, one interface with its context and factory. TerminologyService.cs: not-applicable, one class. LevelsController.cs, LevelsBox.tsx, LevelService.ts, Level.ts, useLevels.ts: not-applicable, new files with one type each.
```

```text
Every settings route, tab order, label and access rule unchanged
```

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/models/Settings
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

Structure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs\:5

Reuse

```text
Already returns the levels as LevelView; GET levels is a translation of it.
```

TerminologyTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/TerminologyTab\.tsx\:6

Extend

```text
The Organization tab that becomes Structure & terms; a new tab would split levels and terms that the walk-through put together.
```

SETTINGS\_TABS

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.ts\:71

Extend

```text
Owns every tab label; only the label changes.
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

CreateNew

```text
test
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

CreateNew

```text
No existing owner holds this responsibility (Read-only Levels box with loading, failure and ready looks); the shared reuse analysis names the closest candidates and why they do not fit.
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

CreateNew

```text
No existing owner holds this responsibility (getLevels with zod parse of GET levels); the shared reuse analysis names the closest candidates and why they do not fit.
```

Level

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts\:1

CreateNew

```text
No existing owner holds this responsibility (Level type and zod schema); the shared reuse analysis names the closest candidates and why they do not fit.
```

useLevels

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts\:1

CreateNew

```text
No existing owner holds this responsibility (The one shared levels read (usePageFreshQuery, key levels)); the shared reuse analysis names the closest candidates and why they do not fit.
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:80

Extend

```text
The existing owner of this responsibility is extended: Registers levelService.
```

AnsweredFrom

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:55

Extend

```text
The one place that answers a structure key; it already reads the level word and only needs to stop answering an empty row empty.
```

##### Impact

http endpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Changed

```text
New GET endpoint; no consumer yet besides the new LevelService
```

tab label

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.ts\:75

Changed

```text
Label only; slug terminology and testId terminology-tab stay, so routes, docs links and Lighthouse.EndToEndTests/tests/models/settings/SettingsPage.ts keep working
```

service registry

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:80

Changed

```text
IApiServiceContext gains levelService; test helpers that build the context get a default mock
```

settings tests

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.test\.ts\:1

Changed

```text
Asserts the new label
```

organization tab tests

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:1

Changed

```text
The tab now fetches levels; its tests supply a levelService
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/TerminologyTab\.tsx\:6

Changed

```text
Renders LevelsBox above the existing Terminology box; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Changed

```text
New file, no existing consumer: Read-only Levels box with loading, failure and ready looks.
```

frontend module

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Changed

```text
New file, no existing consumer: getLevels with zod parse of GET levels.
```

frontend module

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts\:1

Changed

```text
New file, no existing consumer: Level type and zod schema.
```

frontend module

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts\:1

Changed

```text
New file, no existing consumer: The one shared levels read (usePageFreshQuery, key levels).
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:16

Changed

```text
GET terminology/all changes only where a level word differs from the default and the row is empty or stale; an unchanged word keeps its empty Value, so TwoLevelsFromTerminologyTest (The_eight_words_of_Terminology_read_the_same_after_the_upgrade, Renaming_through_Terminology_after_the_upgrade_lands_on_the_level) and TerminologyServiceWithLevelsTest stay as they are
```

##### Agreement

GET api\/latest\/levels response

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Producer

Migrated

```text
New contract
```

GET api\/latest\/levels response

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Consumer

Migrated

```text
Parses it in the same commit; same deployable
```

##### Not applicable

contract_tests

```text
GET levels has one consumer, the frontend built and shipped with the backend in the same commit; the oracle and the support cover both sides. Clients read levels only in slice 14, which owns that contract test.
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

###### L10

```text
For every structure key, the word GET terminology/all renders (Value, or DefaultValue where Value is empty) equals the word GET levels answers for that key while both levels exist; Value is empty exactly when that word equals the row DefaultValue.
```

Refinement

Application

TerminologyService

###### Treatment

Broad

###### Generator

```text
four non-empty names per level from letters, digits, spaces and accented letters, trimmed length 1..40, plus rows whose stored Value is empty or another generated name
```

100 cases per run

fixed seed 6474 per run printed in the test name\; NUnit TestCaseSource from a seeded System\.Random \(no PBT library in the backend tests\)

###### Must include

```text
case 0: every row empty with renamed levels
```

```text
a level word equal to its default with an empty row (example in TwoLevelsFromTerminologyTest)
```

None.

```text
none (no library); a failing case prints its seed and names for replay
```

```text
GET terminology/all through TerminologyService.GetAll
```

```text
An empty row answered empty while the level holds a renamed word; or an unchanged word answered with a filled Value
```

###### Evidence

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

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs

Extend

```text
UpgradeNotes(CancellationToken)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UpgradeNotesView\.cs

Create

```text
Notes view with its two line records
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs

Extend

```text
Derives the notes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Create

```text
Write port; S2 adds DismissTypeOnBothLevels
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Create

```text
Dismissal write
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs

Create

```text
Closed write outcomes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteDismissalStore\.cs

Create

```text
Driven port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteDismissalStore\.cs

Create

```text
Adapter; insert ignoring a duplicate
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteDismissalRecord\.cs

Create

```text
Row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Registers ILevelAdministration and the dismissal store
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
DbSet and unique index
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Expand-only migration AddUpgradeNoteDismissals generated by CreateMigration (the migration files themselves are named by the script)
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
Same migration, Postgres
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

```text
GET upgrade-notes, POST dismissals
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Create

```text
After the upgrade box
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/TerminologyTab\.tsx

Extend

```text
Box above Levels
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

```text
getUpgradeNotes, dismissTypeOnBothLevels
```

Lighthouse\.Frontend\/src\/models\/Levels\/UpgradeNotes\.ts

Create

```text
Type and zod schema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/NeedsItemTypesNote\.cs

Create

```text
Needs-a-type line record (one type per file)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/TypeOnBothLevelsNote\.cs

Create

```text
Type-on-both-levels line record (one type per file)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteSources\.cs

Create

```text
Driven port for the units reading no types and the connection names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteSources\.cs

Create

```text
Adapter over LighthouseAppContext, level keys from UnitId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

```text
TypesOnBothLevelsIn(OrganisationStructure): none without a level above
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpgradeNotesTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/UpgradeNotesBox.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpgradeNotesWireContractTest
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UpgradeNotesWireContractTest\.cs

None.

None.

#### Public oracle

```text
Backend: a store where Jira Team Roadmap Crew needs item types and connection letpeoplework.atlassian.net maps Epic on both levels; read the notes through IOrganisationStructureQuery.UpgradeNotes, dismiss (connection, epic) through ILevelAdministration, tick a type on Roadmap Crew through the unit settings service, read again. Frontend: render the tab as a System Admin and as a non-admin with a service answering both lines, no lines, never, and failure.
```

```text
First read: one needs-a-type line for Roadmap Crew on letpeoplework.atlassian.net and one type line for Epic there. After the dismissal: no type line for any admin. After the tick: no needs-a-type line. Frontend: the System Admin sees After the upgrade above Levels with Roadmap Crew (letpeoplework.atlassian.net) reads no Work Item types and is not refreshed until one is ticked. with a button to its settings and the type line with Dismiss; no box with no lines or while loading; Could not load the upgrade notes. with Try again on failure; a non-admin never sees the box.
```

```text
A needs-a-type line that can be dismissed or stays after a tick, a dismissal that is per user or case-sensitive, a box shown to non-admins, an empty box while loading.
```

##### Promises

P2

#### Prefactoring

```text
Signature step (see the S2 decision), one behaviour-free commit before the oracle RED: ILevelAdministration.cs, LevelWriteOutcome.cs, LevelAdministrationService.cs (DismissTypeOnBothLevels answers NotFound), UpgradeNotesView.cs, NeedsItemTypesNote.cs, TypeOnBothLevelsNote.cs, IOrganisationStructureQuery.UpgradeNotes with OrganisationStructureQuery answering empty lists, IUpgradeNoteDismissalStore.cs, UpgradeNoteDismissalStore.cs (writes nothing), UpgradeNoteDismissalRecord.cs, the LighthouseAppContext DbSet and index, the CreateMigration output on both providers, the two LevelsController actions with guards and outcome mapping, and the OrganisationSetupModule registrations. Per touched file: IOrganisationStructureQuery.cs, UnitView.cs, UnitDirectory.cs, OrganisationStructureQuery.cs, OrganisationSetupModule.cs, LevelsController.cs, LighthouseAppContext.cs, TerminologyTab.tsx, LevelService.ts each hold one type, nothing moves; the snapshots are generated. Follow-up: the oracle compiles and fails on the notes and dismissals it observes.
```

```text
No behaviour: every existing endpoint, read and the levels box answer as before; the new table is empty
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQueryTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OrganisationStructureQueryTest|FullyQualifiedName~LevelsShownTest
```

#### Records

##### Decisions

```text
The upgrade notes are derived at read time, never recorded at upgrade: needs-a-type lines are the units (both levels) whose NeedsItemTypes mark is set, with unit kind, id, name and connection name; type lines are ConnectionMapping.TypesOnBothLevels per connection, in the mapping spelling, minus the dismissed (connection id, type) pairs compared ignoring case, and only while level 2 exists. A needs-a-type line leaves by itself because any save that ticks a type clears the mark (feature B). Dismissal is stored once for all admins in table UpgradeNoteDismissals (ConnectionId, Type, DismissedAt; unique index on ConnectionId and upper-cased Type); a second dismissal of the same pair is a no-op answered 204. Lines are ordered by connection name, then needs-a-type before type lines, then unit or type name.
```

```text
Wire: GET api/latest/levels/upgrade-notes [System Admin] -> 200 {needsItemTypes:[{unitKind, unitId, unitName, connectionName}], typesOnBothLevels:[{connectionId, connectionName, type}]}; POST api/latest/levels/upgrade-notes/dismissals [System Admin] body {connectionId, type} -> 204, 400 upgrade-note-not-found when the pair is not currently on both levels. The frontend renders the sketch copy with the configured words (work item, feature, Teams, Portfolios) from useTerminology and links needs-a-type lines to /teams/{id}/settings or /portfolios/{id}/settings. The box renders only when useRbac().isSystemAdmin and the permissions have loaded. A failed dismissal keeps the line and shows Could not save. Try again. under it.
```

```text
Signatures the S2 oracle compiles against (production code, owned by the crafter, never acceptance supports): ILevelAdministration (Application/Structure/ILevelAdministration.cs) Task<LevelWriteOutcome> DismissTypeOnBothLevels(int connectionId, string type), no CancellationToken as D5 writes; LevelWriteOutcome (Application/Structure/LevelWriteOutcome.cs) an abstract record with a private constructor and nested sealed records Done and NotFound, both without parameters (S3 adds NameMissing(IReadOnlyList<string> Fields) and ChangedMeanwhile, S4 adds StillHoldsUnits(int Count, string UnitPlural), AlreadyThere and LeafCannotBeRemoved); IOrganisationStructureQuery (Contracts) Task<UpgradeNotesView> UpgradeNotes(CancellationToken cancellationToken); UpgradeNotesView(IReadOnlyList<NeedsItemTypesNote> NeedsItemTypes, IReadOnlyList<TypeOnBothLevelsNote> TypesOnBothLevels) in Contracts/UpgradeNotesView.cs; NeedsItemTypesNote(string UnitKind, int UnitId, string UnitName, string ConnectionName) in Contracts/NeedsItemTypesNote.cs, UnitKind being the stored level key Team or Portfolio as LevelView.Level carries it; TypeOnBothLevelsNote(int ConnectionId, string ConnectionName, string Type) in Contracts/TypeOnBothLevelsNote.cs; IUpgradeNoteDismissalStore (Application/Structure) Task<bool> Dismiss(int connectionId, string type, CancellationToken) answering false when the pair was dismissed already, and Task<IReadOnlyList<(int ConnectionId, string Type)>> All(CancellationToken); table UpgradeNoteDismissals (Id int key, ConnectionId int, Type text in the mapping spelling, NormalizedType text upper-cased invariant, DismissedAt timestamp; unique index on ConnectionId and NormalizedType) from UpgradeNoteDismissalRecord.cs and an expand-only CreateMigration on both providers; OrganisationSetupModule.AddOrganisationStructure registers ILevelAdministration as LevelAdministrationService and IUpgradeNoteDismissalStore as UpgradeNoteDismissalStore, scoped. Wire JSON uses camelCase of these names (needsItemTypes[].unitKind, unitId, unitName, connectionName; typesOnBothLevels[].connectionId, connectionName, type; dismissal body connectionId, type).
```

```text
Signature step before the oracle RED, one commit by the crafter with no behaviour, so the oracle compiles and fails on its business value: the members above exist; UpgradeNotes answers two empty lists; DismissTypeOnBothLevels answers NotFound; the dismissal store and record exist with the real table and migration (the oracle counts its rows by raw SQL) but Dismiss writes nothing; LevelsController gains GET levels/upgrade-notes and POST levels/upgrade-notes/dismissals with their System Admin guards, mapping Done to 204 and NotFound to 400 upgrade-note-not-found; the registrations are in place. The crafter then fills LevelAdministrationService.DismissTypeOnBothLevels, OrganisationStructureQuery.UpgradeNotes and UpgradeNoteDismissalStore.
```

```text
The upgrade notes read units and connection names through a driven port of their own, IUpgradeNoteSources (Application/Structure/IUpgradeNoteSources.cs: UnitsReadingNoTypes(CancellationToken) returning NeedsItemTypesNote lines, ConnectionNames(CancellationToken) returning id to name), implemented by Adapters/Persistence/UpgradeNoteSources.cs over LighthouseAppContext and registered in AddOrganisationStructure, because the structure registration is resolved without the unit repositories that IUnitDirectory needs (the approved harnesses of LevelsShownTest and TwoLevelsFromTerminologyTest register AddOrganisationStructure only). Which table holds which level is a fact of the two-table carrier (ADR-275), stated by both adapters that read units; the level key itself is owned once by UnitId (UnitId.TeamLevel, UnitId.PortfolioLevel), which both use, never a string literal. UnitView keeps no NeedsItemTypes member: no reader needs it. Types on both levels are decided by ConnectionMapping.TypesOnBothLevelsIn(OrganisationStructure), which answers none once the structure has no level above; the notes read and the dismissal both ask it.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:124

Changed

```text
New table only (expand-only); the previous release ignores it
```

query contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs\:3

Changed

```text
New member; implementations: OrganisationStructureQuery only; test doubles in OrganisationStructureQueryTest and LicenseGuardAttributeTest gain it
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UpgradeNotesView\.cs\:1

Changed

```text
New file, no existing consumer: Notes view with its two line records.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs\:5

Changed

```text
Derives the notes; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Changed

```text
New file, no existing consumer: Write port; S2 adds DismissTypeOnBothLevels.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Changed

```text
New file, no existing consumer: Dismissal write.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:1

Changed

```text
New file, no existing consumer: Closed write outcomes.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteDismissalStore\.cs\:1

Changed

```text
New file, no existing consumer: Driven port.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteDismissalStore\.cs\:1

Changed

```text
New file, no existing consumer: Adapter; insert ignoring a duplicate.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteDismissalRecord\.cs\:1

Changed

```text
New file, no existing consumer: Row.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:13

Changed

```text
Registers ILevelAdministration and the dismissal store; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

ef model snapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:13

Changed

```text
Generated by CreateMigration for the new table only; expand-only, the previous release ignores it.
```

ef model snapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:15

Changed

```text
Generated by CreateMigration for the new table only; expand-only, the previous release ignores it.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Changed

```text
GET upgrade-notes, POST dismissals; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Changed

```text
New file, no existing consumer: After the upgrade box.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/TerminologyTab\.tsx\:6

Changed

```text
Box above Levels; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Changed

```text
getUpgradeNotes, dismissTypeOnBothLevels; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/models\/Levels\/UpgradeNotes\.ts\:1

Changed

```text
New file, no existing consumer: Type and zod schema.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/NeedsItemTypesNote\.cs\:1

Changed

```text
New file, no existing consumer: read by LevelsController and the oracle.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/TypeOnBothLevelsNote\.cs\:1

Changed

```text
New file, no existing consumer: read by LevelsController and the oracle.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IUpgradeNoteSources\.cs\:1

Changed

```text
New port; one implementation, one consumer (OrganisationStructureQuery); test doubles in OrganisationStructureQueryTest
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UpgradeNoteSources\.cs\:1

Changed

```text
New adapter; reads Teams, Portfolios and connections without tracking; RepositoryLeakRatchetArchUnitTest and OrganisationSetupModuleBoundariesArchUnitTest cover it as an adapter
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:90

Changed

```text
New member beside TypesOnBothLevels; existing callers of TypesOnBothLevels (OrganisationStructureQuery.Mappings) unchanged
```

##### Agreement

GET api\/latest\/levels\/upgrade\-notes and POST dismissals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Producer

Migrated

```text
New
```

GET api\/latest\/levels\/upgrade\-notes and POST dismissals

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Consumer

Migrated

```text
Same commit, same deployable
```

##### Not applicable

reuse

```text
Every target of S2 either extends a file S1 or an earlier slice of this feature creates (its CreateNew decision governs) or an existing owner named in the shared reuse analysis (OrganisationStructure, IOrganisationStructureStore, OrganisationStructureStore, IOrganisationStructureQuery, TerminologyWords, TerminologyService, TypesOnBothLevels, NeedsItemTypes, CreatePortfolio, UnitsOn, Rename, TerminologyConfiguration, OrganisationStructureMigrator, UnitRefusals, OverviewDashboard, UsageDataEventName, Header); the shared rows carry each decision once so no slice repeats it.
```

contract_tests

```text
Both endpoints have one consumer, the frontend shipped in the same commit; no client reads the notes.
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

###### L3

```text
The type lines equal the union over connections of TypesOnBothLevels minus the dismissed pairs (ignoring case), and the needs-a-type lines equal the units whose NeedsItemTypes is set.
```

Algebraic

Application

OrganisationStructureQuery

###### Treatment

Broad

###### Generator

```text
up to 3 connections, each mapping 0..4 types per level from a pool of 6 names with random case; up to 5 units with random NeedsItemTypes; dismissals as a random subset of pairs in random case
```

200 cases per run

seeded System\.Random in a NUnit TestCaseSource\; seed printed

###### Must include

```text
a dismissal in another case than the mapping spelling; a type on both levels on one connection and on one level on another
```

None.

```text
none (no library); the case prints its seed for replay
```

```text
a reference set computed in the test from the generated mappings with LINQ Intersect and Except over upper-cased names
```

```text
A dismissal hiding the same type on another connection, or a case-sensitive comparison
```

###### Evidence

None.

###### L4

```text
Dismissing a pair twice equals dismissing it once.
```

Algebraic

Adapter

UpgradeNoteDismissalStore

###### Treatment

Finite

###### Cases

```text
dismiss Epic, dismiss Epic: one row, both 204
```

```text
dismiss Epic, dismiss EPIC: one row
```

```text
Idempotence over one pair and its case variant is finite.
```

###### Evidence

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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Extend

```text
Rename
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

```text
Rename with rows dual-written and LevelRenamed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs

Extend

```text
NameMissing, NotFound, ChangedMeanwhile
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IOrganisationStructureStore\.cs

Extend

```text
LoadForChange, SaveIfUnchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/StructureForChange\.cs

Create

```text
Structure with its read token
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs

Extend

```text
CAS save in one transaction
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelRenamed\.cs

Create

```text
Domain event
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs

Extend

```text
Refuses the eight keys; marks namesALevel (answering them from the level is S1)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyService\.cs

Extend

```text
UpdateTerminology returns TerminologyUpdateOutcome
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyUpdateOutcome\.cs

Create

```text
Closed outcome
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/TerminologyWords\.cs

Extend

```text
Rows of one level to dual-write; RenameTheLevelsOf removed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TerminologyEntry\.cs

Extend

```text
Not-mapped NamesALevel answered on GET
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs

Extend

```text
400 terminology-key-on-level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

```text
PUT levels/{level}/names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs

Extend

```text
LevelRenamed = 34
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

```text
Edit per row
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.tsx

Create

```text
Rename dialog
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

```text
renameLevel
```

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataService\.ts

Extend

```text
LevelRenamed name
```

Lighthouse\.Frontend\/src\/models\/Terminology\.ts

Extend

```text
namesALevel in the schema
```

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx

Extend

```text
Hides entries that name a level
```

docs\/settings\/usagedata\.md

Extend

```text
Lists LevelRenamed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelNames\.cs

Create

```text
The four names of a rename
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelRenameRequest\.cs

Create

```text
Wire body of PUT levels/{level}/names with nullable names, mapped to LevelNames with null as empty, so an empty name reaches OrganisationStructure.Rename and is answered 400 level-name-missing naming the field instead of the framework implicit required-member validation problem
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~RenameLevelTest|FullyQualifiedName~TerminologyKeyOnLevelWireContractTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/RenameLevelDialog.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

None.

None.

#### Public oracle

```text
Backend: through ILevelAdministration.Rename, rename level Team to Squad/Squads, Task/Tasks; then rename with an empty item plural; then call ITerminologyService.UpdateTerminology with entries team and cycleTime. Frontend: open Rename level 1 as a Premium System Admin, clear a field, save successfully, save with a failing service; render as a free-tier System Admin and as a non-admin.
```

```text
GET levels and GET terminology/all both answer Squad, Squads, Task, Tasks; exactly one LevelRenamed(Team) was published. The empty field is refused naming ItemPlural, nothing changes and no event. The terminology update is refused naming team, and cycleTime is not saved either. Frontend: Needs a name and Save disabled for the empty field; a successful save closes the dialog, reports LevelRenamed and every getTerm(team) reads Squad; a failed save keeps the dialog with Could not save. Try again.; the free tier shows Edit disabled with the Premium explanation; a non-admin sees no Edit; the Terminology list shows none of the eight structure terms.
```

```text
A rename that GET terminology/all does not reflect, two events for one save, a partial terminology save, an Edit enabled on the free tier.
```

##### Promises

P3

#### Prefactoring

```text
Two behaviour-free commits before the oracle RED. (1) L1 file layout, one decision per touched file: services/Api/UsageDataService.ts holds several types that are not variants of one sum type (the UsageDataEventName name map with its type, IUsageDataEvent, IUsageDataService, UsageDataService): split-now, moving UsageDataEventName (const and type) to services/Api/UsageDataEventName.ts and IUsageDataEvent to services/Api/UsageDataEvent.ts, updating importers. Every other touched file holds one type or one sum type with its variants and is not-applicable: LevelAdministrationService.cs, ILevelAdministration.cs, LevelNames.cs, IOrganisationStructureStore.cs, StructureForChange.cs, OrganisationStructureStore.cs, TerminologyService.cs, ITerminologyService.cs, TerminologyWords.cs, TerminologyEntry.cs, TerminologyController.cs, LevelsController.cs, UsageDataEventName.cs (one enum), LevelWriteOutcome.cs and TerminologyUpdateOutcome.cs (sum types), LevelRenamed.cs, LevelsBox.tsx, LevelService.ts, TerminologyConfiguration.tsx (component with its props), models/Terminology.ts (type with its schema). (2) Signature step (see the S3 decision): LevelNames, StructureForChange, LevelRenamed and TerminologyUpdateOutcome as declared; ILevelAdministration.Rename with LevelAdministrationService.Rename answering NotFound; LevelWriteOutcome.NameMissing and ChangedMeanwhile; IOrganisationStructureStore.LoadForChange answering the loaded structure with its token and SaveIfUnchanged answering false and writing nothing; ITerminologyService.UpdateTerminology returning TerminologyUpdateOutcome.Updated after today behaviour and TerminologyController answering 200 for it; LevelsController PUT levels/{level}/names with its Premium and System Admin guards mapping Done to 204, NameMissing to 400 level-name-missing, NotFound to 404 level-not-found and ChangedMeanwhile to 409 level-changed-meanwhile; RenameLevelDialog.tsx and LevelService.renameLevel as an empty dialog and a call that rejects. Follow-up: the oracle compiles and fails on the renamed words, the refusals and the event.
```

```text
Every usage event name, value and report call; every Terminology read and write and every existing endpoint answer as before
```

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataService\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/services/Api/UsageDataService.test.ts
pnpm --dir Lighthouse.Frontend exec tsc -b
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TerminologyServiceWithLevelsTest|FullyQualifiedName~TwoLevelsFromTerminologyTest|FullyQualifiedName~LevelsShownTest
```

#### Records

##### Decisions

```text
Rename: PUT api/latest/levels/{level}/names body {unitSingular, unitPlural, itemSingular, itemPlural}. LevelAdministrationService.Rename loads for change, asks OrganisationStructure.Rename (names trimmed), writes the four Terminology rows of that level, saves by CAS, then publishes LevelRenamed(level). Answers: 204; 400 level-name-missing naming the first empty field (all empty fields listed); 404 level-not-found; 409 level-changed-meanwhile; 403 from the Premium and System Admin guards as for PUT terminology. The frontend calls refetchTerminology and invalidates the levels key after the 204 and reports usage LevelRenamed.
```

```text
PUT api/latest/terminology refuses any entry whose key names a level once the levels exist (StructureRead Migrated): 400 terminology-key-on-level listing every such key in the request and saying Rename a level with PUT api/latest/levels/{level}/names; nothing of the request is saved. Before the upgrade has built the levels the eight rows are still the only owner of those words, so PUT terminology writes them as before (the start-up step then seeds the levels from them). TerminologyService.UpdateTerminology returns TerminologyUpdateOutcome {Updated, KeysNameALevel(keys)} (Application/TerminologyUpdateOutcome.cs) instead of void and its level-renaming path is removed. GET terminology/all marks each entry with namesALevel (from TerminologyWords.NamesALevel), a read-only mark: a value sent back on PUT is ignored. The Terminology list hides entries with namesALevel, so the frontend holds no copy of the eight keys.
```

```text
UI: an Edit button per level row in LevelsBox, shown only to System Admins (useRbac), disabled on the free tier with the same Premium explanation and component the Terminology list uses. RenameLevelDialog titled Rename level N with four fields prefilled from the row; an empty or blank field shows Needs a name under it and disables Save; saving disables Save; a failed save keeps the dialog open with Could not save. Try again. The dialog takes the level and an onSave so Epic 6455 can reuse it for Add level.
```

```text
Signatures the S3 oracle compiles against (production code, owned by the crafter): LevelNames(string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural) record in Application/Structure/LevelNames.cs; ILevelAdministration.Rename(string level, LevelNames names) returning Task<LevelWriteOutcome>, no CancellationToken like DismissTypeOnBothLevels; LevelWriteOutcome gains NameMissing(IReadOnlyList<string> Fields), Fields naming every empty field in the order UnitSingular, UnitPlural, ItemSingular, ItemPlural, and ChangedMeanwhile without parameters (NotFound answers a level key the structure does not hold); LevelRenamed(string Level) : IDomainEvent in Contracts/LevelRenamed.cs; TerminologyUpdateOutcome in Application/TerminologyUpdateOutcome.cs (namespace Lighthouse.Backend.Modules.OrganisationSetup.Application), an abstract record with nested Updated (no parameters) and KeysNameALevel(IReadOnlyList<string> Keys) listing every structure key of the request in request order; ITerminologyService.UpdateTerminology returning Task<TerminologyUpdateOutcome>; StructureForChange(OrganisationStructure Structure, Guid ReadToken) record in Application/Structure/StructureForChange.cs; IOrganisationStructureStore.LoadForChange(CancellationToken) returning Task<StructureForChange?> (null before the upgrade built the structure) and SaveIfUnchanged(StructureForChange change, CancellationToken) returning Task<bool>, true when the stored ConcurrencyToken still equals ReadToken and the write committed, false when nothing was written.
```

```text
Refusal bodies use the existing RefusedWithCode problem shape (code, title, detail) and add no member: the 400 terminology-key-on-level detail names every offending key, comma-separated in request order, and says to rename a level with PUT api/latest/levels/{level}/names; the 400 level-name-missing detail names every empty field with the four field names above. Clients tell refusals apart by code; the listed names are in detail only. Rename dialog fields, in this order, are labelled Unit (singular), Unit (plural), Item (singular), Item (plural). The disabled Edit on the free tier is wrapped in the same LicenseTooltip with the same premiumExtraInfo the Terminology list uses (Please obtain a premium license to customize terminology.), so it shows the same Premium explanation and adds no sentence of its own.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

service interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyService\.cs\:5

Changed

```text
UpdateTerminology returns an outcome; only TerminologyController calls it; TerminologyServiceWithLevelsTest moves its level-renaming rows to the new refusal
```

store interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IOrganisationStructureStore\.cs\:5

Changed

```text
New members; Load and Save unchanged for LevelFreshnessService, LevelFreshnessSeeder, UnitItemTypes and the migrator
```

wire model

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TerminologyEntry\.cs\:1

Changed

```text
Additive namesALevel on GET; PUT ignores it
```

enum

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs\:139

Changed

```text
Appends LevelRenamed = 34; ParentSourcesUsageEventTests pins the numbering and gains the row
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Changed

```text
Rename; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Changed

```text
Rename with rows dual-written and LevelRenamed; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:1

Changed

```text
NameMissing, NotFound, ChangedMeanwhile; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/StructureForChange\.cs\:1

Changed

```text
New file, no existing consumer: Structure with its read token.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:9

Changed

```text
CAS save in one transaction; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelRenamed\.cs\:1

Changed

```text
New file, no existing consumer: Domain event.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:16

Changed

```text
Refuses the eight keys; answers them from the level even when the row is empty; marks namesALevel; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyUpdateOutcome\.cs\:1

Changed

```text
New file, no existing consumer: Closed outcome.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/TerminologyWords\.cs\:10

Changed

```text
Rows of one level to dual-write; RenameTheLevelsOf removed; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs\:16

Changed

```text
400 terminology-key-on-level; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Changed

```text
PUT levels/{level}/names; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Changed

```text
Edit per row; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.tsx\:1

Changed

```text
New file, no existing consumer: Rename dialog.
```

frontend module

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Changed

```text
renameLevel; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataService\.ts\:96

Changed

```text
LevelRenamed name; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/models\/Terminology\.ts\:3

Changed

```text
namesALevel in the schema; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx\:19

Changed

```text
Hides entries that name a level; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

docs

docs\/settings\/usagedata\.md\:1

Changed

```text
Lists the new name-only usage event, as every emitting slice does.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelNames\.cs\:1

Changed

```text
New file, no existing consumer: read by LevelAdministrationService, LevelsController and the oracle.
```

http request body

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelRenameRequest\.cs\:1

Changed

```text
New file; its only reader is LevelsController PUT levels/{level}/names; LevelNames stays the application carrier, and the wire field names (unitSingular, unitPlural, itemSingular, itemPlural) are unchanged
```

acceptance test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs\:1

Migrated

```text
Its rename through Terminology after the upgrade now goes through the levels, since PUT terminology refuses the structure keys once the levels exist; its promise (same words on every screen) is unchanged
```

unit test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationServiceTest\.cs\:1

Migrated

```text
Follows the Rename signature and its outcomes (NameMissing, ChangedMeanwhile, NotFound)
```

unit test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/TerminologyWordsTest\.cs\:1

Migrated

```text
Tests of the removed TerminologyWords.With and RenameTheLevelsOf are deleted with them
```

unit test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureTest\.cs\:1

Migrated

```text
Follows the new Rename and NameMissing signatures
```

##### Agreement

PUT api\/latest\/terminology

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs\:31

Producer

Migrated

```text
Refuses the eight level keys with 400 terminology-key-on-level
```

PUT api\/latest\/terminology

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx\:23

Consumer

Migrated

```text
No longer lists or sends the eight keys
```

PUT api\/latest\/terminology

Lighthouse\-Clients\:terminology

Consumer

Incompatible

```text
A client script writing a structure key now gets 400; slice 14 lists it in the clients breaking-change note
```

GET api\/latest\/terminology\/all

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.tsx\:63

Consumer

UnchangedCompatible

```text
getTerm reads value; the extra field is ignored by the zod schema until the list uses it
```

##### Not applicable

reuse

```text
Every target of S3 either extends a file S1 or an earlier slice of this feature creates (its CreateNew decision governs) or an existing owner named in the shared reuse analysis (OrganisationStructure, IOrganisationStructureStore, OrganisationStructureStore, IOrganisationStructureQuery, TerminologyWords, TerminologyService, TypesOnBothLevels, NeedsItemTypes, CreatePortfolio, UnitsOn, Rename, TerminologyConfiguration, OrganisationStructureMigrator, UnitRefusals, OverviewDashboard, UsageDataEventName, Header); the shared rows carry each decision once so no slice repeats it.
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

###### L5

```text
For any four non-empty names, Rename then GET levels and GET terminology/all answer exactly those names (trimmed) for that level, and the other level is unchanged.
```

RoundTrip

Application

LevelAdministrationService

###### Treatment

Broad

###### Generator

```text
level in {Team, Portfolio}; four names from letters, digits, spaces, punctuation and accented letters, length 1..40 after trimming, with leading and trailing spaces in some
```

100 cases per run

seeded System\.Random in a NUnit TestCaseSource\; seed printed

###### Must include

```text
names equal to the defaults; names differing only in case from the defaults; a row whose Value was empty before
```

None.

```text
none (no library); seed and names printed for replay
```

```text
GET terminology/all through TerminologyService.GetAll, a different read path than GET levels
```

```text
An untrimmed name stored, the other level changed, or terminology answering the old word
```

###### Evidence

None.

###### L6

```text
A rename with any empty or whitespace field is refused naming every such field, stores nothing and publishes nothing.
```

Invariant

Domain

OrganisationStructure

###### Treatment

Finite

###### Cases

```text
each of the 15 non-empty subsets of the four fields left empty
```

```text
a field of spaces only
```

```text
Four fields give 15 empty-field combinations; enumerated exhaustively.
```

###### Evidence

None.

###### L7

```text
PUT terminology saves the request exactly when no entry names a level; otherwise it saves nothing and lists every level key it holds.
```

Invariant

Application

TerminologyService

###### Treatment

Broad

###### Generator

```text
random subsets (size 1..10) of the seeded Terminology keys with random values
```

100 cases

seeded System\.Random\; seed printed

###### Must include

```text
a request of only level keys; a request of only other keys; a mix
```

None.

```text
none (no library)
```

```text
GET terminology/all before and after
```

```text
A partial save, or a refusal naming only the first level key
```

###### Evidence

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

###### T5

```text
Clients, released apart from the backend, see the eight structure keys refused by PUT terminology and the level rename on the wire
```

PUT api\/latest\/terminology\; PUT api\/latest\/levels\/\{level\}\/names

TerminologyController\, LevelsController in the started host

Lighthouse\-Clients terminology and levels commands \(slice 14\)

```text
PUT terminology with team answers 400 code terminology-key-on-level naming team and the levels route; PUT levels/Team/names answers 204 and GET terminology/all then answers the new word
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/TerminologyKeyOnLevelWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TerminologyKeyOnLevelWireContractTest
```

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

Extend

```text
Leaf plus optional level above; RemoveLevelAbove, AddLevelAbove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelRemovalOutcome\.cs

Create

```text
Removed, StillHoldsUnits, NoLevelAbove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAddOutcome\.cs

Create

```text
Added, AlreadyThere
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs

Extend

```text
Loads one or two levels, refuses a stored set without the leaf, deletes a removed level record
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/TerminologyWords\.cs

Extend

```text
Of tolerates one level; SeededLevelAbove from the rows DefaultValue
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs

Extend

```text
Answers a removed level keys from the rows; resets them on add-back through the service
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Extend

```text
RemoveLevelAbove, AddLevelAbove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

```text
Remove and add back with CAS and LevelRemoved
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs

Extend

```text
StillHoldsUnits, AlreadyThere, LeafCannotBeRemoved
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs

Extend

```text
UnitCount per level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelView\.cs

Extend

```text
Additive UnitCount
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelRemoved\.cs

Create

```text
Domain event
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs

Extend

```text
Level check and CAS on Portfolio create
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSaveOutcome\.cs

Extend

```text
LevelRemoved, ChangedMeanwhile variants
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs

Extend

```text
Adds level 2 back at start when Portfolios exist without it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
409 level-removed, level-changed-meanwhile
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs

Extend

```text
The two refusals
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

```text
DELETE levels/{level}, POST levels
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs

Extend

```text
LevelRemoved = 35
```

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEventName\.ts

Extend

```text
LevelRemoved name (file created by the S3 prefactoring)
```

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts

Extend

```text
unitCount
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

```text
removeLevelAbove, addLevelAbove
```

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts

Extend

```text
hasLevelAbove, two-level answer while loading or failed
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

```text
Remove, one-level look, Add a level above
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelDialog\.tsx

Create

```text
Confirmation
```

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.tsx

Extend

```text
Hides the Features link with one level
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

```text
Hides Portfolios and Add Portfolio with one level
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx

Create

```text
Prefactoring move target
```

docs\/settings\/usagedata\.md

Extend

```text
Lists LevelRemoved
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
Test helper the frontend tests build their services from; answers removeLevelAbove and addLevelAbove and gives each level a unitCount
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelUnitCount\.cs

Create

```text
Port counting the units on a level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/LevelUnitCount\.cs

Create

```text
Adapter over LighthouseAppContext, level keys from UnitId
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAddBack\.cs

Create

```text
The one owner of adding level 2 back, for the service and the start-up repair
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelTerminologyRows\.cs

Create

```text
Writes the four Terminology rows of a level for rename and add-back
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Registers ILevelUnitCount, LevelAddBack and LevelTerminologyRows in AddOrganisationStructure
```

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx

Extend

```text
hasPortfolioLevel prop: no Add Portfolio step while level 2 is removed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~RemoveLevelAboveTest|FullyQualifiedName~LevelRemovedWireContractTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/LevelsBox.removeLevel.test.tsx src/pages/Overview/OverviewDashboard.levels.test.tsx
quint run docs/feature/epic-6474-c-levels-in-organization/models/level_removal.qnt --invariant=safe --max-steps=12 --max-samples=20000 --seed=0x1
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

None.

None.

#### Public oracle

```text
Backend: with one Portfolio, call ILevelAdministration.RemoveLevelAbove; delete the Portfolio and remove again; create a Portfolio through IUnitLifecycle.CreatePortfolio; read Team throughput before and after; call AddLevelAbove after a rename of level 2 to Program/Programs. Frontend: render LevelsBox as a free-tier System Admin with UnitCount 2, then 0 with cancel and confirm, then one level with Add; render Header and Overview with one level and while the levels load.
```

```text
First removal refused StillHoldsUnits(1) and nothing changes; the second removes level 2, GET levels lists level 1 only, one LevelRemoved(Portfolio) is published; the Portfolio create is refused LevelRemoved and stores nothing; Team throughput is identical; AddLevelAbove brings level 2 with Portfolio, Portfolios, Feature, Features (not Program). Frontend: Remove disabled with Delete the 2 Portfolios first to remove this level.; with 0, Remove asks Remove the Portfolio level? Lighthouse then shows Teams only., cancel calls nothing, confirm calls the service and reports LevelRemoved; with one level the box shows level 1 and + Add a level above Teams; Header has no Features link and Overview no Portfolios or Add Portfolio; while the levels load they show both as today.
```

```text
A removal while a Portfolio exists, a Portfolio created after removal, add-back with the previous names, Remove offered only on Premium, Portfolios hidden because the levels read failed.
```

##### Promises

P4

#### Prefactoring

```text
Two behaviour-free commits before the oracle RED. (1) L1 file layout, one decision per touched file: pages/Overview/OverviewDashboard.tsx holds two components, OwnerDeleteDialog and OverviewDashboard: split-now, moving OwnerDeleteDialog with its question helper to pages/Overview/OwnerDeleteDialog.tsx. Header.tsx holds Header with its props interface: not-applicable. Every other touched file holds one type or one sum type with its variants and is not-applicable: OrganisationStructure.cs, OrganisationStructureStore.cs, TerminologyWords.cs, TerminologyService.cs, LevelAdministrationService.cs, ILevelAdministration.cs, OrganisationStructureQuery.cs, LevelView.cs, LevelRemoved.cs, UnitLifecycleService.cs, OrganisationStructureMigrator.cs, PortfoliosController.cs, UnitRefusals.cs (one static class), UsageDataEventName.cs, UnitSaveOutcome.cs and LevelWriteOutcome.cs (sum types), Level.ts (type with its schema), LevelService.ts, useLevels.ts, LevelsBox.tsx, UsageDataEventName.ts; MockApiServiceProvider.ts is a test helper. (2) Signature step (see the S4 decision): the members as declared; RemoveLevelAbove and AddLevelAbove answer NotFound; LevelView.UnitCount stays 0; UnitSaveOutcome.LevelRemoved and ChangedMeanwhile are never produced; LevelsController DELETE levels/{level} and POST levels with the System Admin guard map Done to 204 and 201, NotFound to 404 level-not-found, StillHoldsUnits to 409 level-holds-units, AlreadyThere to 409 level-exists, ChangedMeanwhile to 409 level-changed-meanwhile, and DELETE levels/Team to 400 leaf-level-cannot-be-removed; the frontend schema, service calls rejecting, the usage name and the mock as declared. Follow-up: the oracle compiles and fails on removal, add-back and the refused create.
```

```text
Overview delete flow for Teams and Portfolios, every existing endpoint and usage name unchanged
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Overview
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~LevelsShownTest|FullyQualifiedName~RenameLevelTest
```

#### Records

##### Decisions

```text
Remove: DELETE api/latest/levels/Portfolio [System Admin, any licence]. LevelAdministrationService.RemoveLevelAbove loads for change, counts units on the level through IUnitDirectory, asks OrganisationStructure.RemoveLevelAbove(count), saves by CAS (the store deletes the level record), publishes LevelRemoved(Portfolio). Answers: 204; 409 level-holds-units with count and the configured plural; 409 level-changed-meanwhile; 404 level-not-found when no level above; 400 leaf-level-cannot-be-removed for DELETE levels/Team. Add back: POST api/latest/levels [System Admin, any licence] -> 201 with the new LevelView; 409 level-exists. The seeded names come from TerminologyWords.SeededLevelAbove, read from the DefaultValue of the portfolio, portfolios, feature and features rows that TerminologySeeder writes; the four rows Value is reset to empty (the default word) for the rollback reader; freshness is DataFreshness.NewInstallDefault.
```

```text
Portfolio create while level 2 is removed: UnitLifecycleService.CreatePortfolio loads the structure for change; no level above -> UnitSaveOutcome.LevelRemoved (new variant) and nothing is saved; else the insert and SaveIfUnchanged run in one transaction, retried at most twice on a lost CAS, then UnitSaveOutcome.ChangedMeanwhile. PortfoliosController answers 409 level-removed (There is no {Portfolio} level. A System Admin adds it back in Organization, Structure & terms.) or 409 level-changed-meanwhile, built in API/Helpers/UnitRefusals.cs. GET portfolios needs no change: removal requires zero Portfolios, so the list is empty; Team payloads hold no Feature or Portfolio while none exists; Team throughput, flow metrics and forecasts read Team data only and are unchanged.
```

```text
GET levels gains UnitCount per level (LevelView additive member, filled by OrganisationStructureQuery from IUnitDirectory). Frontend surfaces that offer Portfolios, Features or Deliveries read useLevels(): Header hides the Features link and OverviewDashboard hides the Portfolios table and Add Portfolio while only one level exists; the Team page needs no change because its Features tab is already unavailable when the Team holds no Feature, and Reports already hides an empty Portfolio group; Deliveries live inside Portfolio pages, which no screen links while none exists. LevelsBox: the level 2 row gets Remove (System Admin, any licence), disabled with Delete the {n} {Portfolios} first to remove this level. while UnitCount > 0; RemoveLevelDialog asks Remove the {Portfolio} level? Lighthouse then shows {Teams} only. and cancel changes nothing; with one level the box reads Your organization has one level. and offers + Add a level above {Teams}. After either write the frontend invalidates levels, terminology and the portfolios query; LevelRemoved is reported as usage after the 204 of a removal.
```

```text
Type lines appear in the upgrade notes only while level 2 exists (S2 decision): S2 cannot build the removed state, so the S4 oracle pins it: after RemoveLevelAbove, IOrganisationStructureQuery.UpgradeNotes answers no TypesOnBothLevels line even where a connection mapping still lists a type on both levels, and after AddLevelAbove the undismissed lines return.
```

```text
Signatures the S4 oracle compiles against (production code, owned by the crafter): LevelRemoved(string Level) : IDomainEvent, sealed record in Contracts/LevelRemoved.cs; ILevelAdministration Task<LevelWriteOutcome> RemoveLevelAbove() and Task<LevelWriteOutcome> AddLevelAbove(), no CancellationToken like the other members; LevelWriteOutcome gains StillHoldsUnits(int Count, string UnitPlural) and AlreadyThere, with Done for success and NotFound when there is no level above to remove; LevelView gains public int UnitCount { get; init; } (0 by default, so existing constructions compile); UnitSaveOutcome gains LevelRemoved and ChangedMeanwhile without parameters; LevelsController gains DELETE levels/{level} and POST levels with RbacGuard SystemAdmin and no licence guard. Frontend: LevelSchema gains unitCount, an integer >= 0; ILevelService gains removeLevelAbove(): Promise<void> and addLevelAbove(): Promise<void>; UsageDataEventName gains LevelRemoved, backend enum value 35; src/tests/MockApiServiceProvider.ts answers both calls and gives each level a unitCount.
```

```text
Refusal bodies keep the RefusedWithCode shape (code discriminates, the sentence a person reads is detail), in the configured words: 409 level-holds-units, detail Delete the {n} {Portfolios} first to remove this level.; 409 level-removed on POST portfolios, detail There is no {Portfolio} level. A System Admin adds it back in Organization, Structure & terms.; 409 level-exists, detail The level above {Teams} exists already.; 404 level-not-found on DELETE levels/Portfolio with no level above, detail There is no level above {Teams} to remove.; 400 leaf-level-cannot-be-removed on DELETE levels/Team, detail The level where the work is done cannot be removed.; 409 level-changed-meanwhile, detail Someone changed the levels meanwhile. Load them again and retry. The disabled Remove shows its reason (Delete the {n} {Portfolios} first to remove this level.) in a tooltip, as the Premium Edit does. The confirmation dialog buttons are named Remove and Cancel.
```

```text
Removal order in LevelAdministrationService.RemoveLevelAbove: LoadForChange (no level above: NotFound), count the units on level 2 through IUnitDirectory, ask OrganisationStructure.RemoveLevelAbove(count) (a count above 0: StillHoldsUnits), then SaveIfUnchanged; a lost compare-and-set answers ChangedMeanwhile without retry (D6). So a Portfolio create committed before the count yields StillHoldsUnits and one committed between the count and the compare-and-set yields ChangedMeanwhile; both refuse and keep the Portfolio, which is the invariant the model checks, and the oracle may accept either.
```

```text
Frontend LevelSchema.unitCount is optional (z.number().int().nonnegative().optional()) so the approved S3 fixtures without it still type-check; the backend always sends it. An absent unitCount means not known: Remove stays disabled for that level rather than treating it as empty, and the backend refusal (level-holds-units) stays the authority.
```

```text
As built and confirmed: (1) units on a level are counted through a port of their own, ILevelUnitCount (Application/Structure/ILevelUnitCount.cs) with adapter Adapters/Persistence/LevelUnitCount.cs, registered in AddOrganisationStructure, for the same reason as IUpgradeNoteSources in S2 (the structure registration resolves without the unit repositories IUnitDirectory needs); the level key comes from UnitId, and the table-to-level fact is the two-table carrier one (ADR-275). (2) Adding level 2 back is one class, LevelAddBack (Application/Structure/LevelAddBack.cs), used by LevelAdministrationService and by OrganisationStructureMigrator, so the seeded names, freshness and row reset have one owner; LevelTerminologyRows (Application/Structure/LevelTerminologyRows.cs) writes the four Terminology rows of a level for both rename and add-back; LevelRemoved is published by the service only, the start-up repair publishes nothing. (3) UnitLifecycleService takes IOrganisationStructureStore as an optional dependency, as TerminologyService does: the production composition (Program.cs AddOrganisationStructure) always provides it, so every Portfolio create there runs the level check and the compare-and-set; a composition without it saves Portfolios as before, which only test setups without levels use. (4) OnboardingStepper gains a hasPortfolioLevel prop so the first-run steps offer no Add Portfolio while level 2 is removed. (5) LevelService.removeLevelAbove() takes no parameter and DELETEs levels/Portfolio through one named constant, matching the port, which has one level above to remove.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

aggregate invariant

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:13

Changed

```text
One or two levels; consumers that assumed two: TerminologyWords.Of (Single on Portfolio, changed), LevelFreshnessSeeder and LevelFreshnessService (iterate and FirstOrDefault, compatible), UnitItemTypes (falls back to the default word, compatible), LicenseGuardAttribute (FirstOrDefault, compatible)
```

contract record

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelView\.cs\:4

UnchangedCompatible

```text
Additive UnitCount; LicenseGuardAttribute reads names only
```

unit save outcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSaveOutcome\.cs\:1

Changed

```text
Two new variants; switches in PortfolioController.cs AnswerTo and PortfoliosController.cs handle them; TeamController and TeamsController never receive them
```

enum

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs\:139

Changed

```text
Appends LevelRemoved = 35
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelRemovalOutcome\.cs\:1

Changed

```text
New file, no existing consumer: Removed, StillHoldsUnits, NoLevelAbove.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAddOutcome\.cs\:1

Changed

```text
New file, no existing consumer: Added, AlreadyThere.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:9

Changed

```text
Loads one or two levels, refuses a stored set without the leaf, deletes a removed level record; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/TerminologyWords\.cs\:10

Changed

```text
Of tolerates one level; SeededLevelAbove from the rows DefaultValue; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:16

Changed

```text
Answers a removed level keys from the rows; resets them on add-back through the service; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Changed

```text
RemoveLevelAbove, AddLevelAbove; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Changed

```text
Remove and add back with CAS and LevelRemoved; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:1

Changed

```text
StillHoldsUnits, AlreadyThere, LeafCannotBeRemoved; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs\:5

Changed

```text
UnitCount per level; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelRemoved\.cs\:1

Changed

```text
New file, no existing consumer: Domain event.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:13

Changed

```text
Level check and CAS on Portfolio create; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:19

Changed

```text
Adds level 2 back at start when Portfolios exist without it; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:29

Changed

```text
409 level-removed, level-changed-meanwhile; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs\:7

Changed

```text
The two refusals; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Changed

```text
DELETE levels/{level}, POST levels; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEventName\.ts\:1

Changed

```text
LevelRemoved name (file created by the S3 prefactoring); its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/models\/Levels\/Level\.ts\:1

Changed

```text
unitCount; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Changed

```text
removeLevelAbove, addLevelAbove; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts\:1

Changed

```text
hasLevelAbove, two-level answer while loading or failed; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Changed

```text
Remove, one-level look, Add a level above; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveLevelDialog\.tsx\:1

Changed

```text
New file, no existing consumer: Confirmation.
```

frontend module

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.tsx\:32

Changed

```text
Hides the Features link with one level; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:112

Changed

```text
Hides Portfolios and Add Portfolio with one level; its consumers are covered by the slice oracle and the impact rows of the shared contracts.
```

frontend module

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx\:1

Changed

```text
New file, no existing consumer: Prefactoring move target.
```

docs

docs\/settings\/usagedata\.md\:1

Changed

```text
Lists the new name-only usage event, as every emitting slice does.
```

frontend test helper

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Changed

```text
Every frontend test using the mock gets the two calls and unitCount 0 by default; no test changes behaviour
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelUnitCount\.cs\:1

Changed

```text
New port; consumers LevelAdministrationService and OrganisationStructureQuery (UnitCount)
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/LevelUnitCount\.cs\:1

Changed

```text
New adapter; covered by RepositoryLeakRatchetArchUnitTest and OrganisationSetupModuleBoundariesArchUnitTest as an adapter
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAddBack\.cs\:1

Changed

```text
New; consumers LevelAdministrationService.AddLevelAbove and OrganisationStructureMigrator
```

backend module

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelTerminologyRows\.cs\:1

Changed

```text
New; consumers LevelAdministrationService.Rename and LevelAddBack
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:43

Changed

```text
Three registrations added to AddOrganisationStructure; Program.cs unchanged
```

frontend component

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:1

Changed

```text
New optional prop defaulting to the two-level look; OverviewDashboard is its only caller passing it
```

##### Agreement

POST api\/latest\/portfolios

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:93

Producer

Migrated

```text
New 409 level-removed and level-changed-meanwhile
```

POST api\/latest\/portfolios

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts\:1

Consumer

UnchangedCompatible

```text
No screen offers a create while level 2 is removed; a direct address shows the existing save failure
```

POST api\/latest\/portfolios

Lighthouse\-Clients\:portfolios

Consumer

Incompatible

```text
A client create while level 2 is removed now gets 409; slice 14 lists it
```

GET api\/latest\/levels response

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:86

Consumer

UnchangedCompatible

```text
Reads the unit words of a level with FirstOrDefault; a missing level 2 falls back as before
```

##### Not applicable

reuse

```text
Every target of S4 either extends a file S1 or an earlier slice of this feature creates (its CreateNew decision governs) or an existing owner named in the shared reuse analysis (OrganisationStructure, IOrganisationStructureStore, OrganisationStructureStore, IOrganisationStructureQuery, TerminologyWords, TerminologyService, TypesOnBothLevels, NeedsItemTypes, CreatePortfolio, UnitsOn, Rename, TerminologyConfiguration, OrganisationStructureMigrator, UnitRefusals, OverviewDashboard, UsageDataEventName, Header); the shared rows carry each decision once so no slice repeats it.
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

###### L8

```text
RemoveLevelAbove(0) followed by AddLevelAbove(seeded) gives a structure equal under GET levels to the seed with the current leaf names, whatever level 2 was named before.
```

Algebraic

Domain

OrganisationStructure

###### Treatment

Finite

###### Cases

```text
level 2 default names
```

```text
level 2 renamed Program/Programs, Initiative/Initiatives
```

```text
leaf renamed Squad/Squads; it stays Squad after the round
```

```text
The result depends only on the seeded names and the leaf; the cases cover a renamed and an unrenamed level 2 and a renamed leaf.
```

###### Evidence

None.

###### L9

```text
Team throughput, flow metrics and forecasts are identical before and after removing level 2 and after adding it back.
```

Invariant

Application

LevelAdministrationService

###### Treatment

Finite

###### Cases

```text
one Team with pinned throughput and a forecast on the seeded install, removal, add-back
```

```text
One pinned Team observation before and after the two writes suffices: removal touches no Team data; a generated sweep would not add a distinct path.
```

###### Evidence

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

###### Y9

Bypass

```text
UnitLifecycleService resolved without IOrganisationStructureStore saves a Portfolio without the level check and the compare-and-set.
```

```text
noPortfolioWithoutLevel2 in the production composition, which always registers AddOrganisationStructure
```

```text
Test compositions without levels save Portfolios as before
```

```text
A production composition without the structure store
```

```text
Nothing checks the production registration besides the S4 oracle and wire contract, which run with it
```

OrganisationSetupModule

##### Architectural tests

None.

##### Contract tests

###### T6

```text
Clients, released apart from the backend, see the refused Portfolio create while level 2 is removed and the remove and add-back verbs on the wire
```

DELETE api\/latest\/levels\/\{level\}\; POST api\/latest\/levels\; POST api\/latest\/portfolios

LevelsController\, PortfoliosController in the started host

Lighthouse\-Clients portfolios and levels commands \(slice 14\)

```text
DELETE levels/Portfolio with a Portfolio answers 409 level-holds-units with the count; without, 204; POST portfolios then answers 409 level-removed; POST levels answers 201 with Portfolio/Portfolios and Feature/Features
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~LevelRemovedWireContractTest
```

## ADRs

- 010 A level is removed and added back\, never switched off — Superseded by 011
- 011 A level is removed and added back\, and a Portfolio create retries a lost compare\-and\-set — Accepted
