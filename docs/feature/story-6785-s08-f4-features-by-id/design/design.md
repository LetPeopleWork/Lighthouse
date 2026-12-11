# Story #6785 S08-F4: A Delivery refers to its Features by id

Prepared 2026-12-11 on 712611d47. Documents only. No repository file was changed, nothing was built and no test was run.
Paths are under `Lighthouse.Backend/Lighthouse.Backend/` unless they start with `Tests/` (= `Lighthouse.Backend/Lighthouse.Backend.Tests/`).
Counts are from grep today. Story #6784 is assumed landed; its lines in `Delivery.cs` and `DeliveriesController.cs` will shift the numbers below.

**In short.** Five slices, no migration expected, nothing a user sees. The table `DeliveryFeature` stays exactly as it is.
The Delivery gets its own small link row (delivery id + feature id) instead of a list of Features. Today's numbers are
worked out by a Promises domain service. It gets the Features through one new Work Items port and the forecasts through
the existing forecast port, each in one read however many Deliveries are shown.

---

## 1. Facts

### 1.1 What the Story text says that is already done

- The forecasts are already read by id. `Delivery.CalculateMetrics` takes a dictionary of forecasts keyed by Feature id (`Models/Delivery.cs:558`). What still comes from the Feature objects is the size and done/remaining work (`FeatureWork`), the name, reference, link and the "default size" flag.
- `Delivery.TeamsWithoutForecast` no longer exists. It is now `LeafUnitsWithoutForecast(forecasts)` (`Delivery.cs:69`). The other hits for that name are DTO and closure-record fields.
- `FeatureWork` and forecasts hold unit ids only, so no Team is loaded.

### 1.2 Production readers of `Delivery.Features`

| Reader | Where | What it needs |
|---|---|---|
| Id helper | `Models/Delivery.cs:64` `FeatureIdsOf` | ids |
| Units without a forecast | `Delivery.cs:69` | ids + work |
| Metrics | `Delivery.cs:558-677` | id, reference, name, link, default-size flag, work |
| "Holds the same set?" | `Delivery.cs:506` | ids |
| Portfolio screen | `API/DeliveriesController.cs:69` (unit ids), via `API/DTO/DeliveryWithLikelihoodDto.cs:67, 83, 85, 130, 148` | ids + work |
| Archive pin | `DeliveriesController.cs:402-403` | as the metrics |
| Manual edit: "already held" | `DeliveriesController.cs:640` | ids |
| Metric values | `Modules/Promises/Application/DeliveryMetricValuesProjector.cs:39-41, 46, 48, 89, 94` | as the metrics |
| Daily snapshot | `Modules/Promises/Application/Policies/DeliveryMetricSnapshotRecordingHandler.cs:28, 35` | ids + work |
| Forecast publishing | `Modules/Promises/Application/DeliveryForecastPublishingService.cs:54, 157` | as the metrics |

`CalculateMetrics` has three callers: the DTO (:67), the projector (:46), the publisher (:157). `LeafUnitsWithoutForecast` has two: the DTO (:85) and the projector (:48).

### 1.3 Production writers

| Writer | Where |
|---|---|
| `ReplaceFeatures` | `Delivery.cs:485`; called from `DeliveriesController.cs:657` (by hand), `:681` (by rule), `DeliveryRuleService.cs:88` (refresh re-match) |
| `SyncFromSource(..., members, ...)` | `Delivery.cs:343`; called from `DeliveriesController.cs:499`, `DeliverySourceSyncService.cs:157` |

Both go through `AlreadyHolds` (`Delivery.cs:506`): the same ids in any order change nothing, and the token stays.

### 1.4 `Delivery.Portfolio`

Nobody in production reads it. Two places mention it: the mapping (`Data/LighthouseAppContext.cs:615-619`) and one load (`Services/Implementation/Repositories/DeliveryRepository.cs:148`). All readers already use `PortfolioId`. Two tests set it (`Tests/.../ItemForecastReaderRelationalTest.cs:287`, `ForecastRoundWritesThroughTheStoreRelationalTest.cs:170`).

### 1.5 Loads, and what they cost

Only `DeliveryRepository` reads the `Deliveries` set in production. Split queries are on for every relational provider.

| Load | Includes | Statements today | Used by |
|---|---|---|---|
| `GetById`, `GetAll`, `GetByPortfolioAsync`, `GetRecordableByPortfolio` (shared query, `:143-151`) | Portfolio, Features, their FeatureWork | 3: Deliveries joined to Portfolios; Features through the link table; FeatureWork through both | the screen, metrics history, archive, the free-tier check (`DeliveriesController.cs:709`), the refresh (`PortfolioUpdater.cs:133`), the two handlers |
| `GetByIdForUpdate` (`:85`) | Features | 2 | edit, unarchive |
| `GetFeaturesByIds` (`:92`) | reads Features with their Portfolios | 2 | edit by hand |
| `GetPortfolioId`, `IsArchived` | none | 1 | scope checks |
| `Remove(id)` (`RepositoryBase.cs:66`) | `Find`, no include | 1 + delete | delete |

Statement counts are from reading the code; they were not measured.
Archived Deliveries, the metrics history (`:122`) and the free-tier check load all Features today and use none of them.

### 1.6 Mapping

- `LighthouseAppContext.cs:621-634`: many-to-many, **declared on the Delivery side only**, nameless on the Feature side. Table `DeliveryFeature`, key (`DeliveryId`, `FeaturesId`), index on `FeaturesId`, both foreign keys required and cascading. `:637` fills the private list.
- `Feature` and `Portfolio` say nothing about Deliveries (grep: no hit in either file).
- Ownership list: Promises owns the table (`Tests/Architecture/DataOwnership/TableOwnership.cs:74`).
- The latest migration snapshots hold it as entity `"DeliveryFeature"` (`Lighthouse.Migrations.Postgres/.../LighthouseAppContextModelSnapshot.cs:31, 2334`; the SQLite one too).

### 1.7 Architecture rules that name these edges

| Rule (under `Tests/`) | What happens |
|---|---|
| `Architecture/DataOwnership/NavigationsIntoAnotherContext.cs:12-13` | lists `Delivery.Features` and `Delivery.Portfolio`; compared both ways. **This is the ratchet.** It sees private and unmapped navigations too, so hiding the list would not pass |
| `Data/JoinTablesArePinnedTest.cs:45, 59` | finds the link table by the entity name `DeliveryFeature`, and requires that a many-to-many navigation still goes through it. **Both must change**: that is the point of the Story |
| `Architecture/DataOwnership/TableOwnership.cs:74`, `EveryTableHasOneOwnerArchUnitTest.cs:24` | name the table as a join; it becomes a typed entry |
| `Architecture/PromisesMembershipArchUnitTest.cs:92-115` | judges every `Delivery*` type in `Models`. Once the Delivery stops computing, `DeliveryCompletionForecast` and `DeliveryForecastRow` are no longer reached from the shared kernel, and **the rule then demands they move into Promises** |
| `Architecture/ForecastLogicLivesInForecastingArchUnitTest.cs:32` | names `DeliveryCompletionForecast` by full name; follows the move |
| `Architecture/PromisesModuleBoundariesArchUnitTest.cs:121` | nothing outside may reach Promises' `Domain`, **the API included**. `:141` lists the edges from Promises' Application into `Services`; that list only shrinks |
| `Architecture/DeliveryGrainSeamArchUnitTest.cs:15` | keeps the Delivery from combining forecasts wrongly; must watch the new service too, or it proves nothing |
| `Architecture/KernelCatalogue.cs:150-160`, `ContextContractsMembership.cs` | a row per new or changed type |

### 1.8 Tests

- 110 test files name `Delivery`. 40 of them build one with `new Delivery`.
- `ReplaceFeatures(`: 62 lines in 28 files. `.Features` on something called delivery: at most 122 lines in 30 files (an upper bound, some are the DTO's own list).
- `CalculateMetrics`, `LeafUnitsWithoutForecast`, `FeatureIdsOf`, `GetFeaturesByIds`, `DeliveryCompletionForecast`: 14 files. `GetFeaturesByIds` is mocked in 12 places (`DeliveriesControllerTest` 11, `DeliveriesControllerUtcTest` 1).
- There is no shared Delivery builder; each class builds its own.
- Some tests hold Features that were never saved and have id 0 (`Models/DeliveryArchivedInvariantTest.cs:68, 70, 80, 84, 145, 302, 306, 336`, `DeliverySourceBindingInvariantTest.cs:388`, `DeliveryTest.cs:99`). With ids they need real ids. Lines 302-306 pin "two unsaved Features are not the same", a rule that has no meaning once only ids are held; that test goes.

---

## 2. Mapping

### 2.1 The Features

| Option | Table | Verdict |
|---|---|---|
| **A. A mapped link row, `DeliveryFeature { DeliveryId, FeatureId }`, owned by the Delivery through a private list; no property pointing at `Feature`** | same table, columns, key, index, cascades | **Recommended** |
| B. EF owned collection (`OwnsMany`) on the same table | same | Second. It always loads with the Delivery, also on delete. Then EF deletes each link itself, and a link that a refresh just removed turns a successful delete into a 409. What happens to owned rows when the refresh lets go of a Delivery (2.2) is also less clear |
| C. Keep the many-to-many, private | same | Rejected. Ids still need the Features loaded, and the ratchet sees private navigations |
| D. A list of ids in one column on `Deliveries` | new column, data copy, table orphaned | Rejected. Needs a migration, loses the cascade when a Feature is deleted, and every historical-schema fixture needs the column |

Mapping for A (a sketch, not compiled):

```csharp
// Models/DeliveryFeature.cs: FeatureId is stored in the existing column "FeaturesId"
modelBuilder.Entity<DeliveryFeature>(link =>
{
    link.ToTable("DeliveryFeature");
    link.HasKey(l => new { l.DeliveryId, l.FeatureId });
    link.Property(l => l.FeatureId).HasColumnName("FeaturesId");
    link.HasIndex(l => l.FeatureId);
    link.HasOne<Feature>().WithMany().HasForeignKey(l => l.FeatureId).OnDelete(DeleteBehavior.Cascade);
});
modelBuilder.Entity<Delivery>().HasMany<DeliveryFeature>("features").WithOne().HasForeignKey(l => l.DeliveryId).OnDelete(DeleteBehavior.Cascade);
modelBuilder.Entity<Delivery>().Ignore(d => d.FeatureIds);
```

`Delivery.FeatureIds` is a read-only list of ids in ascending order, worked out from the links.

**Migration: none expected, not yet proven.** `NoPendingModelChangesTest` compares tables and columns, not class names, and the tables, columns, key, index, constraint names and cascades stay the same. EF's own names for keys and indexes come from table and column names, so they stay too. **First step of slice 4: put the mapping in and run that test, for both providers, before anything else.** If it reports a difference, stop and look; do not generate a migration to silence it. The checked-in snapshots keep the old entity name until the next migration rewrites them; that is harmless but makes that next diff a little longer.

`HistoricalSchemaPatch`: no entry needed, because `Deliveries` gains no column.

### 2.2 Three traps in option A

1. **Replace by difference, never clear-and-refill.** Today `Clear()` then `AddRange()` works, because EF compares the Features. With link rows, a cleared and re-added link is a second object with the same key, which EF refuses or turns into delete plus insert. The Delivery must remove the links that left and add the ones that are new. Links that stay are not touched.
2. **The refresh that loses a race must let go of the links too.** `TrySaveRecomputedDeliveries` (`DeliveryRepository.cs:57`) detaches only the Delivery. Any pending link insert or delete left behind would be written by the next save in that session, so **an archived Delivery would silently change its Features**. Detach the Delivery's tracked links together with it, in that one method. An existing test covers the added link (`ArchivedDeliveryStaleAggregateRaceIntegrationTest.cs:150`); none covers the removed one.
3. **Include the links in the two reads that need them, not automatically.** Delete uses `Find`; it must stay without links so that the database cascade does the work, as today (see option B).

### 2.3 The Portfolio

| Option | Verdict |
|---|---|
| **`PortfolioId` stays a plain property; mapping becomes `HasOne<Portfolio>().WithMany().HasForeignKey(d => d.PortfolioId).OnDelete(Cascade)`** | **Recommended.** Same column, same foreign key, same cascade; the required-ness comes from the `int`. The same form the other entities already use |
| Shadow foreign key | Rejected. The id is public and used everywhere |

---

## 3. New shape

### 3.1 Pieces

| Piece | Layer | What it does |
|---|---|---|
| `DeliveryFeature` (new) | `Models`, beside `Delivery` (a stored entity stays in the shared kernel, like the notes) | the link row |
| `Delivery` (changed) | `Models` | holds ids, refuses when archived or bound, decides "same set". No longer computes anything |
| `DeliveryMetrics` (new) | `Modules/Promises/Domain` | **the domain service.** Pure. Takes the Delivery, its Features and their forecasts, the day, the blackout days and the percentiles; gives back today's `DeliveryMetricsProjection`, and the units without a forecast. The bodies of `Delivery.cs:69-72` and `558-677` move here unchanged |
| `DeliveryCompletionForecast`, `DeliveryForecastRow` (moved) | `Models/Forecast` → `Modules/Promises/Domain` | unchanged; the move is what the membership rule demands |
| `DeliveryContents` (new) | `Modules/Promises/Application` | one Delivery with the Features it holds and their forecasts; offers `Metrics(...)` and `LeafUnitsWithoutForecast()`. It lives in Application because the API may not reach Promises' Domain |
| `DeliveryContentsReader` (new) | `Modules/Promises/Application` | `ContentsOf(deliveries)`: collects all ids once, one call to each port, hands out one `DeliveryContents` per Delivery |
| `IFeatureWorkReader` (new port) | `Modules/WorkItems/Contracts` | `FeaturesWithTheirWork(ids)`: the Features with these ids and their work, untracked, **in ascending id order**. An id nothing holds is left out. In `Contracts`, so Promises may call it without a new exception on the shrinking list |
| its adapter (new) | `Modules/WorkItems/Adapters/Persistence` | two statements: Features, FeatureWork. Not the whole-Feature read: no Portfolios, no dependencies |
| `IItemForecastReader` | `Modules/Forecasting/Contracts` | unchanged |

`Models/DeliveryMetricsProjection.cs` and its two records stay where they are; the API uses them.

**One owner for the write check.** `IDeliveryRepository.GetFeaturesByIds` goes. The controller already holds `IFeatureRepository`, whose `FeaturesWithIds` does the same read with Portfolios. Same refusal, same message.

### 3.2 Loading, and no N+1

| Route | Today | After |
|---|---|---|
| Portfolio screen | 3 + forecasts | Deliveries, links, Features, FeatureWork (4) + forecasts. Only for active Deliveries; archived ones load no Feature at all |
| Archive | 3 + forecasts | 4 + forecasts |
| Metrics history, free-tier check | 3 | 2 |
| Edit, unarchive | 2 | 2 |
| Snapshot, publishing (each) | 3 + forecasts | 4 + forecasts |

One more small statement on the busy routes, fixed in number; less data per row (no Portfolio, no tracking of Features).

**Which existing test would catch an N+1? None.** `API/Integration/FastWithManyFeatures/MovedRoutesLoadForecastRowsOnceScenarios.cs:67, 82` names these two routes (the Deliveries of a Portfolio, archiving a Delivery), but it counts forecast rows only, and it re-enacts the route by hand: it calls the repository and then the forecast port, not the controller. A loop over Deliveries would stay green. The two earlier navigation removals each shipped an N+1 that only a late review found. So slice 3 adds a test that counts SQL statements, with the interceptor pattern of `Services/Implementation/Repositories/FeaturesWithReferenceIdsRelationalTest.cs:160`, over `DeliveryContentsReader`, the snapshot handler and the `GetByPortfolio` action: **the number is the same for 1 Delivery with 2 Features and for 5 Deliveries with 30.** It uses the in-process SQLite harness, no host.

### 3.3 Laws to keep

| # | Law |
|---|---|
| L1 | After `ReplaceFeatures(ids)`, `FeatureIds` is those ids, once each, ascending |
| L2 | The token moves if and only if the **set** of ids changed. Order and duplicates do not count |
| L3 | Archived: refused, nothing changes. Source-bound: `ReplaceFeatures` refused, `SyncFromSource` allowed |
| L4 | Metrics depend on the set of Features, their work, the forecasts, the day and the blackout days only |
| L5 | Nothing written on an earlier day changes: no snapshot row and no closure record gains a reference |

L1 to L3 get one small property test (sequences of replace, sync, archive, unarchive over ids 1 to 8, at most 12 steps) on the model.
L2's "conflict" half stays with the existing race tests.

### 3.4 Other paths

- **Concurrency token.** `AlreadyHolds` compares id sets. The "never saved, id 0" branch goes: a Delivery only ever receives Features read from the database, and the foreign key refuses anything else. No extra guard, because `DeliverySourceSyncService.cs:165` catches `ArgumentException` and would log it away.
- **Archive and unarchive.** Archive reads contents, computes, pins values: same order as today (`Archive` first, then the pin). Unarchive touches no Feature. Archived rows keep reading the pin only.
- **A Feature that left the Portfolio** stays in the Delivery. Contents are therefore read **by id**, never "the Features of the Portfolio".
- **A Feature deleted between the two reads** is simply not in the answer; the metrics use the rest. Today's split queries have the same small gap.
- **A Feature deleted in the refresh.** The cascade removes the link, as today.
- **Demo data.** `Platform/DemoData/DemoDataService.cs:186, 205` creates Deliveries with a rule and no Features; the refresh fills them. No change.
- **Backup and restore.** Whole-database (file copy, `pg_dump`); same tables, so old and new backups fit both ways. Rolling back the app version works too: no schema change.
- **Wire.** `DeliveryWithLikelihoodDto` and all routes keep their fields. The archive and frontend are untouched.

### 3.5 Formal checking

No checker was run: the task allowed none. L1 to L3 form a tiny finite state machine, and L5 has no state. I propose the property test above plus the two race tests instead of a Quint model. That replacement is the maintainer's to confirm if the nwdes route asks for it; until then no formal result is claimed.

---

## 4. Slices

It fits in five, with no slice to spare. Slice 4 is the one that could burst. If it does, split the Story there: slices 1 to 3 ship as they are (they already stop the cross-context metrics), and 4 to 5 become their own Story.

| # | Promise | Size | Rigor (proposed) |
|---|---|---|---|
| 1 | A Delivery knows its Portfolio by id only | S | standard |
| 2 | The Promises domain service works out a Delivery's numbers; the Delivery computes nothing | M | standard |
| 3 | Reading Deliveries loads no Feature work; the Features come by id, in one read | M to L | thorough |
| 4 | A Delivery stores Feature ids, in the same table | L | thorough |
| 5 | Features are put into a Delivery by id | M, mechanical | standard |

### Slice 1: the Portfolio by id

- **Targets:** `Models/Delivery.cs`, `Data/LighthouseAppContext.cs:615-619`, `DeliveryRepository.cs:148`; tests: the two that set `Portfolio`.
- **RED today:** delete the line `"Delivery.Portfolio"` from `NavigationsIntoAnotherContext`; the rule fails and names it.
- **Ratchet:** that line.
- **Also green:** `NoPendingModelChangesTest`. New check on SQLite: deleting a Portfolio still deletes its Deliveries (and see the pin list).
- **Risk:** low.

### Slice 2: the numbers move to Promises

- **Promise:** structural. Numbers identical.
- **Targets:** new `DeliveryMetrics`, `DeliveryContents`; `Delivery.cs` (delete `CalculateMetrics`, `LeafUnitsWithoutForecast` and their helpers); the three callers; move `DeliveryCompletionForecast` and `DeliveryForecastRow`. In this slice `DeliveryContents` is still filled from `delivery.Features`.
- **RED today:** a rule on the compiled code: *`Delivery` names no forecast type*. It fails today and names `CalculateMetrics` and `LeafUnitsWithoutForecast`. It compiles without any new type.
- **Ratchet:** that rule, plus `DeliveryGrainSeamArchUnitTest` widened to the new service.
- **Tests that move with the code:** the metrics tests in `Models/DeliveryJointForecastTest` (14 tests), `DeliveryFeatureSizeTest`, `FeatureMissingForecastRowTest`, `FeatureUnknownForecastTest`, `InstanceDayAnchorEntityTest`, `Forecast/DeliveryCompletionForecastTest`, and the six DTO tests that build the DTO. Their asserted numbers must not change by one digit.
- **Commits:** the edit, then the two-file move. The membership rule is red between the two, so commit them one after the other and run the gate after the second.
- **Risk:** medium-low. A missed guard. The existing joint-forecast tests are strong.

### Slice 3: Features come by id

- **Promise:** the Deliveries read carries no `FeatureWork`; contents are read once, in a fixed number of statements.
- **Targets:** `IFeatureWorkReader` and adapter (+ registration in `WorkItemsModule.cs`), `DeliveryContentsReader` (+ `PromisesModule.cs`), `Delivery.FeatureIds`, `DeliveryRepository` (drop `ThenInclude(FeatureWork)`), `DeliveriesController` (`IItemForecastReader` out, the contents reader in, so the constructor does not grow), `DeliveryWithLikelihoodDto`, `DeliveryMetricValuesProjector`, the snapshot handler, the publishing service.
- **First commit, green today:** the pins P1, P5 and P6 of section 5.
- **RED today:** (a) reading the Deliveries of a Portfolio through `IDeliveryRepository` hands back `FeatureWork` rows; the promise is zero (`CapturedMaterialisations`, SQLite harness). (b) A rule: outside `Delivery`, its mapping and its repository, nobody reads `Delivery.Features`; today it names the readers in 1.2.
- **Ratchet:** rule (b), with an empty list. It goes in slice 4, when the member it watches no longer exists.
- **Review must:** count the calls of each port per round.
- **Risk:** order of Features, and N+1. Between this slice and the next, the plain Feature rows are read twice; harmless.

### Slice 4: the Delivery stores ids

- **Promise:** no entity of Promises navigates into Work Items any more.
- **Targets:** `DeliveryFeature`, `Delivery.cs`, the mapping, `DeliveryRepository` (two includes, the let-go of 2.2); `TableOwnership`, `EveryTableHasOneOwner`, `JoinTablesArePinnedTest`, `PromisesMembership`, `KernelCatalogue`.
- **Order inside the slice:**
  1. Tests read `FeatureIds` instead of `.Features` (green before the change). Pins P2, P3, P4.
  2. The mapping, then `NoPendingModelChangesTest` at once.
  3. `ReplaceFeatures` and `SyncFromSource` still **take Features** here and keep only their ids. That leaves the 62 test calls alone.
  4. Replace by difference; let go of the links.
- **RED today:** delete the line `"Delivery.Features"` from `NavigationsIntoAnotherContext`; the rule fails.
- **Ratchet:** that line. `JoinTablesArePinnedTest` finds the table by its **table name**, and the "a many-to-many goes through it" check stays for `FeaturePortfolio` only. Every schema assertion (table, columns, key, index, cascades) stays word for word.
- **Tests that change:** those that save Features and Delivery in one go must save the Features first; those with id 0 need ids.
- **Risk:** highest of the five. See section 5.

### Slice 5: put in by id, and close

- **Promise:** no method of the Delivery and none of its repository names a Feature.
- **Targets:** `ReplaceFeatures(IEnumerable<int>)`, `SyncFromSource(..., IEnumerable<int>, ...)`, their five callers, `IDeliveryRepository.GetFeaturesByIds` gone; 62 test calls (a one-line test helper keeps the diff to a token per line).
- **RED today:** a rule on the compiled code: *`Delivery` and `IDeliveryRepository` name no `Feature`*. It is red when the slice starts, not before slice 4 is in: it then names `ReplaceFeatures`, `SyncFromSource`, their helpers and `GetFeaturesByIds`.
- **Ratchet:** that rule.
- **Documents at finalize:** ADR-291 Promises row and the two reference rows, ADR-270 glossary row for Delivery, `ARCHITECTURE.md` §8.
- **Risk:** low.

---

## 5. What could change by accident, and the pin before it

| | Accident | Covered today? | Pin to add, green **before** the change |
|---|---|---|---|
| P1 | **The order of Features** in the response (`features`, `featureLikelihoods`) and inside the stored `FeatureBreakdownJson`. Today it is the order the database returns, in practice ascending Feature id (the link table's key), but no code says so. The existing "Features by ids" read sorts by **forecast rank**, so reusing it would silently reorder | No. DTO tests keep the order they were given | A Delivery whose Features have the opposite id and rank order: ids come back ascending in the response, the snapshot and the closure pin. SQLite. If the pin shows another order, keep what it shows. PostgreSQL promises no order without a sort, so ascending id makes it firmer there |
| P2 | **A refresh that loses the race writes the Features anyway** | Half: `ArchivedDeliveryStaleAggregateRaceIntegrationTest.cs:150`, an added Feature only, on a host | The re-match also **removes** a Feature. In the SQLite harness; the existing host test is a candidate to move down |
| P3 | Replace writes wrong links, or fails on a repeated key | The token half: `DeliveryArchivedInvariantTest.cs:273-306` | Stored {A, B}, replace with {A, C}: stored exactly {A, C}. Then again with {C, A}: nothing written, same token |
| P4 | **Cascades** | Mapping only (`JoinTablesArePinnedTest`), and Feature removal on an archived Delivery (`ArchivedDeliveryReadStabilityIntegrationTest.cs:184`) | On SQLite: delete a Feature, the Delivery stays and loses one id; delete a Delivery, the Features stay; delete a Portfolio, the Delivery goes. Also: delete a Delivery that another session just re-matched, still succeeds |
| P5 | **A past snapshot changes** | Same-day recording: `DeliveryMetricSnapshotRecordingHandlerTest` (25 tests). Closure pin: `DeliveryArchiveClosurePinIntegrationTest` | Yesterday's row is unchanged, column for column, after today's run |
| P6 | A Feature that **left the Portfolio** drops out of the numbers | The selection rule: `DeliveryFeatureSelectionScopeIntegrationTest` | Its work still counts in the Delivery's totals |
| P7 | N+1 | No (3.2) | The statement count, with slice 3 |
| P8 | A schema change | `NoPendingModelChangesTest`, `JoinTablesArePinnedTest` | none |
| P9 | The calendar window narrows, so dates move by days | `DeliveryForecastPublishingServiceTest` (23 tests), comment at `:48` | none: keep passing **all** Deliveries of the round to `BlackoutPeriodsFor`, not only those being published. Reviewer check |
| P10 | A forgotten include gives a Delivery with no Features, quietly | No | P3 read back in a new session, for both `GetById` and `GetByIdForUpdate` |

**Biggest risk: P2.** It is quiet, it needs two people or a person and a refresh at the same time, and it breaks the promise that an archived Delivery does not change. P1 is the likeliest.

**Order with the other Stories.** #6784 edits the same two files in other methods, so land it first. Epic 6455 comes after.

---

## 6. Questions for the maintainer

**None about what a user sees, and none about scope.** Everything visible stays the same.

Decided here, so you can object:

- **No migration.** If slice 4's first check says otherwise, work stops and you are asked.
- **Promises still sees `Feature` objects while it computes**, handed over by a Work Items port. It no longer stores or loads them itself. A separate copy of "Feature as Promises sees it" would add a type and buy nothing before Epic 6455.
- **One extra small query** on the Deliveries screen, in exchange for no Portfolio and no Feature load for archived Deliveries.
- **Feature order is ascending id**, written down instead of left to the database (subject to P1).

To agree at the start of DELIVER, as for every feature: the rigor column in section 4.

Checklist answers: RBAC N/A, because no permission or scope check changes. Clients N/A, because no route or response changes. Website N/A. UI sketch N/A, because no screen changes. Usage-data event N/A, because nothing a user does changes. Context map: the edge Promises → Work Items exists; the new port is added to it at finalize.

---

## 7. Architecture summary

**Before.** The Delivery reaches across three contexts and does the maths.

```
 API  DeliveriesController ──────────────┐
 events  snapshot / publishing handlers ─┤
                                         v
                              DeliveryRepository ── loads Delivery + Portfolio + Features + FeatureWork
                                         v
   [Models]  Delivery ──holds──> Feature ──> FeatureWork
                │  └──holds──> Portfolio
                └── CalculateMetrics(forecasts) <── IItemForecastReader (Forecasting)
```

**After.** The Delivery is ids and rules. Promises asks, then computes.

```
 driving adapters        Promises                                   other contexts
 ────────────────        ─────────────────────────────────          ─────────────────────────────
 DeliveriesController ─> DeliveryContentsReader (new) ───────────>  IFeatureWorkReader   (new, Work Items)
 snapshot handler ────>    │  one call per port, all Deliveries ─>  IItemForecastReader  (same, Forecasting)
 publishing service ──>    v
                         DeliveryContents (new)
                           v
                         DeliveryMetrics (new, Domain, pure)

                         Delivery { PortfolioId, FeatureIds }  <──  DeliveryRepository (Delivery + link rows)
```

- **Driving adapters:** `DeliveriesController` and its DTO (modified); same routes and answers.
- **Application:** `DeliveryContentsReader`, `DeliveryContents` (new); projector, snapshot handler, publishing service (modified).
- **Domain:** `DeliveryMetrics` (new); `Delivery` (smaller); `DeliveryFeature` (new link row).
- **Driven adapters:** the Work Items reader (new), `DeliveryRepository` (smaller). **No new external call**: no tracker is contacted.
- **Unchanged:** tables, snapshots and closure records, forecasts, refresh order, events, frontend.

| Pattern | Verdict | Why |
|---|---|---|
| Reference other aggregates by id | chosen | The Delivery can be loaded, locked and saved alone |
| Domain service | chosen | The sum needs the Delivery, Features and forecasts; none of the three owns it |
| Port per need (interface segregation) | chosen | Promises asks for "Features with their work", not for a whole repository |
| Batch read, then compute in pure code | chosen | One read per port, and the maths is tested without a database |
| Mapped child entity (link row) | chosen | Same table; EF tracks only ids |
| EF owned collection | rejected | Always loads, also on delete |
| JSON column of ids | rejected | Migration, and no cascade |
| Private navigation | rejected | Hides the coupling instead of removing it |
| Keep stored totals on the Delivery, updated by events | rejected | Today's number is cheap to compute; a second copy can go stale |
| A Promises copy of Feature | rejected for now | One more type with no reader of its own |
| Snapshots store values | kept | Past days stay as they were, whatever happens to Features |
