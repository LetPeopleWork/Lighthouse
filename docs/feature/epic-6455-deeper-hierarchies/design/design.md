# Design: levels above the Feature (Epic #6455)

**Status: proposed, revised after the maintainer's decisions DD1 to DD23, an independent review, and the maintainer's
wishes for one `Unit` class and a `Throughput` value object.** Those decisions win over this file. Structural
facts come from reading and text search; `code-fact` is not used on this machine. Nothing was built and no test was
run. Line numbers are from commit `d5d50fa45`. Backend paths start at `Lighthouse.Backend/Lighthouse.Backend/`,
frontend paths at `Lighthouse.Frontend/src/`.

**Words.** The *leaf* is the lowest level, the Teams. An *upper unit* is a unit above the Teams; today every one is a
Portfolio. *Level 2* means the level right above the Teams, whatever its id. Examples use Epics on level 2 and Changes
on level 3.

## 1. Decisions at a glance

| # | Question | Answer | From |
|---|---|---|---|
| 1 | Where units live | One `Units` table, key (level id, unit id) | DD1, ADR-293 |
| 2 | Where upper items live | Today's `Features` table, plus the unit that holds each | ADR-294 |
| 3 | Same key on two connections | One item, as today | DD5 |
| 4 | Children of an item | Items of the next level down that name it as parent | DD6 |
| 5 | Dates | `CompletionOutlook`: a forecast, or the reasons there is none | DD11, ADR-295 |
| 6 | Default size | Level 2 only | DD9 |
| 6b | Progress and burndown | Items of the next level down; Work Items on level 2. Never the numbers dates are built from | DD18, section 5 |
| 7 | Order the Teams work in | Level 2 only | DD10 |
| 8 | Address | `/levels/{level id}/units/{unit id}` | DD14, ADR-296 |
| 9 | Metrics, roles, reports, Deliveries | Today's, keyed by level and unit | Sections 9 to 11 |
| 10 | Epic #6477 | Removed; C3 and C4 carry it | DD23, section 11 |

## 2. The Units table (slice A2)

### One Unit class

`WorkTrackingSystemOptionsOwner` becomes `Unit`, with all state a unit has. What belongs to one context sits in that
context's own record, keyed by (level id, unit id). `Team` and `Portfolio` stay as **empty** subclasses until files
that name them are touched (DD4, DD21); they hold only the types a new unit starts with.

| On Team or Portfolio today | Goes to |
|---|---|
| Throughput window, Feature WIP, auto-adjust, forecast filter (`Models/Team.cs`) | Forecasting: `LeafCapacity`, which holds them already |
| Forecast fingerprint | Forecasting: `ForecastFingerprint`, which holds it already |
| Default size, percentile, override states | Work Items: `DefaultSizeGuess`, which holds them already |
| `InfersDefaultFeatureSize` | Work Items: `DefaultSizeGuess`. Not there yet |
| `RefinementSettings` | Refinement: a record of its own, new in A2 |
| Done cut-off, staleness | `Unit`. Both classes define them identically |
| Which connection defaults it follows (`FollowsConnectionDefault`) | `Unit`, one method asking whether it is the leaf |
| Owner field, size-estimate field, dependency field, `IgnoreDependencies`, `OwningTeam` | `Unit`, unused at the leaf |

The last row stays on `Unit` because it has the same form as the estimation and parent settings that are there: the
unit's own choice or the connection's default. All belong to Organisation set-up, which owns the unit, so a second table there
would add a join and separate nothing.

**The old columns are still read.** The claim that they are only copies is true for writing, not for reading. These
readers move first (slice P2), while both copies are still written, so P2 can be released alone:

| Column | Readers to move |
|---|---|
| Throughput window | `TeamMetricsService.cs:114,392`, `ProcessBehaviorSnapshotWriter.cs:146-154` (these three move in P1); `ForecastRealityCheckService.cs:58,63`, `SleYardstickResolver.cs:25`, `TeamController.cs:71`, `TeamsController.cs:73`, `TeamDto.cs:15,17`, `TeamSettingDto.cs:15-20`, `TeamSettingsChecks.cs:41` |
| Forecast filter | `ForecastFilterRuleService.cs:40,64`, `TeamSettingDto.cs:24`, `TeamController.cs:216` |
| Feature WIP | `TeamDto.cs:14`, `TeamSettingDto.cs:22` |
| Default size | `PortfolioDto.cs:22-25`, `PortfolioSettingDto.cs:16-21`, `PortfolioFeatures.cs:16,19` |
| Fingerprint | `ForecastInputFingerprintStore.cs:26-31,52`, when no record exists yet |
| All of them | `LeafCapacityStore.ForTeam`, `LeafCapacitySeeder`, `ForecastFingerprintSeeder`, `DefaultSizeGuessSeeder`: the copy at start. **Demo data stores units without records** (`DemoDataService.cs:173,352`) and relies on that, so it must write them itself first |

About 106 backend test files name one of the Team settings; not all set it on a Team. P2 moves their set-up to one builder.

**EF still needs to know which class a row is**, as long as `DbSet<Team>` exists: the level id cannot say, because EF wants
its values listed in advance. One column `Kind` that no code reads, checked to be `Team` exactly when the level id is 1. It goes
when the two classes do. **The two-column key gets easier:** one mapping instead of the same block for two classes, and no column
that is empty on the other kind. Foreign keys cost the same either way.

`UnitId` (`Models/UnitId.cs:4-23`) becomes two integers.

### Unit numbers

- Existing units keep their number. **A new unit takes the next number from one counter for all levels**, starting above
  the highest ever used (how that is found: "How it runs"). Address and key are (level, number), as DD1 and DD14 say; no two new units share a number.
- Why one counter: about 220 backend files pass a Portfolio as a bare integer. If (2, 8) and (3, 8) could both exist,
  each would be a wrong-unit bug on the day the first level 3 unit appears. With one counter they stay right and can be
  changed as they are touched (DD4).
- How: one row, one `UPDATE ... RETURNING`, in the insert's transaction. It works the same on SQLite and Postgres.
  SQLite cannot number a two-column key by itself. Two saves wait for each other; a refused save leaves a gap.

### What carries the level id

| Reference | Tables | Level column | When the unit is deleted |
|---|---|---|---|
| Always a Team | `WorkItems`, `FeatureWork`, `LeafCapacities`, `SizingLogEntries` | Not null, **checked to be 1** | Row goes |
| A Team, or none | `OwningTeam` on the unit; `WhenForecast` rows | Nullable, checked to be 1 or empty, and empty exactly when the number is | **Both** columns emptied |
| A Team, or none, start rows | `StartForecast` rows, same table, own columns | As above | Row goes: an empty one would pass for the Feature's own row (`LighthouseAppContext.cs:293-298`) |
| Never a Team | `FeaturePortfolio`, `Deliveries`, `FeatureBlockedTransitions`, `ForecastFingerprints`, `DefaultSizeGuesses` | Not null, checked not to be 1 | Row goes |
| Either | `Reports`: (level, unit) replaces two columns and their check | Not null | Row goes |
| Kind and number, no foreign key | Four snapshot tables, `UserPermissions`, `RbacGroupMappings`, `ApiKeyPermissions`, `RefreshLogs`, `UnitTypeLossNotices` | Added beside the kind, filled from it, **and written from then on** (slice P3) | As today |
| Level key as text | `Levels`, `ConnectionLevelMappings`, dismissals | Integer id | - |
| Update queue keys | Not in the database | None: numbers do not repeat across upper levels | - |

A level column that may not be empty cannot be emptied on delete; tried on SQLite, the delete of the Team then fails. The checks
are what keeps a Work Item from pointing at an upper unit. All foreign key tables are rebuilt on SQLite.

### How it runs

- **An EF migration with plain SQL, not a start-up step.** It must happen once, before any code reads, and on
  Postgres it runs in one transaction under the lock that exists (`Data/DatabaseConfigurator.cs:88-131`).
- On SQLite, EF rebuilds a table by copying it and turns foreign keys off outside the transaction. A crash in the middle leaves a
  half-changed file: restore the backup (DD2).
- The migration tool will also write "drop Teams, drop Portfolios". Those two lines are removed by hand. The model no
  longer knows the tables, so no later migration brings them back.
- **Where the counter starts:** the highest of both old number sequences (`sqlite_sequence`; on Postgres the identity sequences, found
  with `pg_get_serial_sequence`, since the Portfolio one still carries its old name), both tables, and every table that names
  a unit without a foreign key. The last part is needed: SQLite keeps a sequence over a rename but **resets it when
  EF rebuilds a table** (tried), so it can have forgotten a deleted unit whose role or snapshot is still there. Both tables were
  created with such a sequence on both databases (`InitialCreate`). Migration test: delete the highest unit, upgrade, add one.
- **What else A2 converts:** `LeafCapacitySeeder`, `ForecastFingerprintSeeder` and `DefaultSizeGuessSeeder` are deleted: they copy
  old columns, for a rollback DD2 gave up. `ForecastInputFingerprintStore` loses its column half and its raw INSERT (`:58`).
  `OrganisationStructureMigrator` reads units (`:103-111`). It is the only raw SQL on these tables: the rest of the search
  found queries on secrets, locks and Delivery snapshots. Also: test helper `HistoricalSchemaPatch`.
- `ExpandOnlyMigrationGuard` forbids dropping or renaming columns and tables, not moving foreign keys, so it passes.
- The old tables keep their foreign key to the connection: deleting a connection also deletes its units from the snapshot.
- **Every copy of Lighthouse must be stopped first.** An old copy still running would save settings to the old table,
  where they are lost, and fail when it adds Work Items for a new Team. Kubernetes starts the new copy before it
  stops the old one, **even with one replica** (`chart/templates/deployment-api.yaml` sets no strategy). Decided (DD17):
  the chart sets `Recreate` until the old tables are dropped (DO2), an exception to its zero-downtime promise
  (`docs/Installation/kubernetes.md:290`), and the release notes tell people with their own set-up to do the same.
- The same chart version allows 30 minutes to start (DO1). Upgrade risks and checks: feature-delta.md, DEVOPS.

### Checked with a probe (`models/units_migration_probe.py`, SQLite)

| Claim | Result |
|---|---|
| Nothing changes what it refers to | 500 random databases, 0 changed, 0 dangling; a wrong fill rule was caught in 414 |
| Cost on a large install | 300,000 Work Items, 1.5 million transitions, 653 MB: 3.6 s |
| Counter with 8 writers | 400 units, 400 different numbers |

It is a small copy of the shape, not Lighthouse's schema. Postgres and EF's mapping of the classes onto a
two-column key are **not checked**; that mapping is the first hour of A2.

### Levels

- A level id is given once. The structure row keeps the next one. Teams 1, today's Portfolios 2.
- If the only level above the Teams is removed and one is added again, it gets id 2 again, so `/portfolios` keeps working.
- The stored text keys `Team` and `Portfolio` become integers here. Addresses do so earlier, in A1 (section 7).

## 3. One item, one unit (slice A3)

| Part | Rule |
|---|---|
| Claim | `FeaturePortfolio` keeps meaning "this unit's query returns the item". It names the other unit on the page and keeps the item's history when the holder is deleted |
| Holder | A nullable (level, unit) on `Features`. Set by one database update that succeeds only while it is empty |
| Write | Only the holder's refresh writes the item |
| Release | The holder's refresh no longer finds it. Another unit takes it at its next refresh |
| Unit deleted | The database empties the holder |
| Upgrade | Lowest Portfolio number with a claim |
| Reads | "Features of this unit" asks for the holder: about 12 queries in `FeatureRepository.cs` |
| Download | An item held elsewhere is left out of "has anything moved", or it is fetched at every refresh |
| Parent-only rows | Rows nobody holds. A parent refresh skips rows that are held (`WorkItemService.cs:1421-1448`) |

Two connections with the same key share the row, as today (DD5): the first unit holds it, and only its connection writes.

**Deliveries.** Work Items publishes `ItemLeftUnit`; Promises removes the item from that unit's active Deliveries.
Archived ones keep it (DD13).

**Two Teams, one Work Item (DD12).** At the end of a Team refresh, one Warning: "12 Work Items of Team Blue are also read
by another Team." One query, no setting.

**The race** needs several replicas; one process refreshes units one after another. `models/item_ownership.qnt` checks
the rules; six wrong ones fail.

## 4. Adding a level (slice B1)

The structure loses its limit of two (`OrganisationStructure.cs:10-30`). A new level gets the next id and a position;
positions are renumbered in the same save, under the version check that exists. It starts with no types ticked.
`LevelIntroduced` is published. Premium, as D15.

Position matters in five places. `LevelPosition` (leaf, level 2, higher) answers them all:

| Rule | Owner |
|---|---|
| Feature WIP, remaining work per Team and the order in the simulation use level 2 | Forecasting, Work Items |
| Default size only on level 2 | Work Items, and its settings page |
| Free tier | Licensing |
| What a tracker can read there | Tracker integration |
| `/portfolios` answers for level **id** 2, wherever it sits | API |

Every place that lists Portfolios (36) must say "all upper units" or "units on this level"; B1 starts there. The
free-tier count must be per level.

**Work per Team is removed from items that leave level 2.** After a level is inserted right above the Teams, the old items would keep
their `FeatureWork` and forecast rows, and every reader per Team would go on counting them (`PortfolioRepository.cs:28,42`,
`Feature.cs:86`, Team metrics). Deleting is chosen over teaching about 25 readers to ask for the position:

- `LevelIntroduced` and `LevelRemoved`: Work Items deletes the `FeatureWork`, Forecasting the rows, of items not on level 2.
- The refresh of any unit not on level 2 deletes them too. That heals a refresh that was running during the change.

Law: after its unit's refresh, an item not on level 2 has no `FeatureWork` and no forecast row.

After inserting a level right above the Teams, existing Portfolios are level 3: their default-size settings
disappear, and their dates come back when the new level is filled (DD6, DD8). Nothing warns.

### B1 at the port (amended 2026-12-13, after the acceptance designer's refusal)

The first oracle could not be written against the port as it stood. These are the answers; the rest of this section
still holds.

| Gap | Decision |
|---|---|
| Where the level goes | `ILevelAdministration.AddLevelAbove(LevelId below, LevelNames names)`. The new level sits directly above `below` (the row whose "+" was pressed); every level above it moves up one place in the same save. `below` must be a level the structure holds; otherwise `NotFound`. The parameterless `AddLevelAbove()` stays as it is: it adds the level above the Teams back with its seeded words while only the Teams exist, and answers `AlreadyThere` otherwise (`LevelAddBack`, free) |
| Its id | The highest id the structure holds, plus one: 3, then 4. A held id is never given again and the id never follows the position. An id comes back only after its level was removed empty, which section 2 asks for id 2. No counter column, so no migration |
| Premium | New case `LevelWriteOutcome.NeedsPremium`. `LevelAdministrationService` reads `ILicenseService.CanUsePremiumFeatures()` (Licensing's contract; the harness registers `PortDoubles.PremiumLicence()` or a double answering false). It turns the answer into a `LevelAllowance` (two levels, or any number) and hands it to `OrganisationStructure.AddLevelAbove`, which answers `LevelAddOutcome.NeedsPremium` when the add would leave more than two levels. The structure owns the count, Licensing owns the licence. Adding the second level back stays free, so `POST levels` keeps no `[LicenseGuard]`: the service is the one owner of the rule, and the controller maps `NeedsPremium` to 403 with the problem code `level-needs-premium` and a text naming Premium. Nothing is saved or published on a refusal |
| Starting words | **Open, for the maintainer** (see below). Pending the answer the port takes `LevelNames names`, as DISCUSS's journey step 1 says ("adds a level ... naming its unit and item"); a blank name answers today's `NameMissing` |
| `LevelIntroduced` | `LevelIntroduced(LevelId Level, LevelId RightAboveTheLeaf)`: the added level, and the level at place 2 after the add. Published once the save succeeded, as `LevelRenamed` and `LevelRemoved` are |
| What leaves level 2 loses | Every item held by a unit on a level other than 1 and `RightAboveTheLeaf` loses its `FeatureWork` rows (Work Items' handler) and its `WhenForecast` rows (Forecasting's handler). The refresh of any upper unit not on place 2 deletes them too |
| How a test reads that | `IFeatureWorkReader.FeaturesWithTheirWork(ids)`: each such Feature has an empty `FeatureWork`. `IItemForecastReader.ForecastsOf(ids, parts)`: each such id answers a forecast with no rows. Both exist; neither changes |
| `LevelRemoved` | Unchanged. In B only the empty top level can be removed (sketch, DL4); `RemoveLevelAbove()` removes whichever level is on top, so no item leaves place 2 by a removal and no clean-up subscribes to it |
| Usage data | The browser sends it, so the backend oracle does not check it. `LevelAdded = 36` and today's `LevelRemoved = 35` carry one property, `levelPlace`, a closed enum `UsageDataLevelPlace { Second = 0, Third = 1, Fourth = 2, FifthOrHigher = 3 }`: the level's place counted from the Teams after the add, or before the removal. Never a name, id or count. Checked in `LevelsBox.addLevel.test.tsx` (place 3, then 2) and `LevelsBox.removeLevel.test.tsx`, and on the backend in `UsageDataEventShapesTests.cs` (`Fits` only with the place on these two, never on others). A `LevelRemoved` from a browser still on the old bundle arrives without it and is dropped; a lost measurement costs nobody anything |
| Wire | `POST api/latest/levels` takes an optional body `{ "below": <level id>, "unitSingular", "unitPlural", "itemSingular", "itemPlural" }` (the rename body's fields). Without a body it is today's add-back, so `LevelRemovedWireContractTest`, which a separately released client relies on, stays green unchanged. With one it calls the new overload: 201 with the level, 403 `level-needs-premium`, 400 `level-name-missing`, 404 `level-not-found`, 409 `level-changed-meanwhile`. `LevelService.addLevelAbove(below, names)` sends it |

**Prefactoring, the crafter's first commit, before the oracle's RED** (`refactor(levels): ...`). Without it the C# oracle
does not build, which is BROKEN, not RED. Each stub compiles and keeps today's behaviour:

1. `ILevelAdministration.AddLevelAbove(LevelId below, LevelNames names)` beside the old one; its body answers
   `levelAddBack.AddLevelAbove()` and ignores both arguments. The controller does not call it yet.
2. `LevelWriteOutcome.NeedsPremium` (nothing returns it yet; the controller's switch maps it to 403 already).
3. `Modules/OrganisationSetup/Contracts/LevelIntroduced.cs` with its two fields (nobody publishes it yet).
4. `UsageDataEventName.LevelAdded = 36`, `Models/UsageData/UsageDataLevelPlace.cs`, and `LevelPlace` as the last optional
   parameter of `UsageDataEventReported` and on `UsageDataEventBatchDto` (`UsageDataEventShapes` declares nothing yet,
   so it refuses both events with a place: that is the RED).
5. Frontend: `UsageDataEventName.LevelAdded`, `UsageDataLevelPlace`, and `addLevelAbove(below?: number, names?)` in
   `LevelService.ts`, `MockApiServiceProvider.ts` and the reporter's event type. Vitest needs no stub to run, but `tsc -b`
   in `pnpm build` does.

The old `AddLevelAbove()` keeps its body and callers.

**Open question for the maintainer: the new level's words.** The approved sketch shows "+" on a row and nothing after it;
the journey says the admin names the unit and item while adding.
(a) "+" opens today's `RenameLevelDialog` fields (unit and item, singular and plural), empty, and Add saves the level with
them. One step, no placeholder ever shown to anybody. **Recommended**: it is what the journey says and reuses a dialog.
(b) "+" adds at once with placeholder words ("Level 3" / "Level 3 items"), which the admin changes with Edit. The port
would then be `AddLevelAbove(LevelId below)`; a reader can see a placeholder on the Overview.
(c) "+" adds at once with seeded words per place (as add-back gives "Portfolio"/"Feature"); there is no seeded word for
place 3 or higher, so this needs new words chosen by the maintainer.
The oracle's naming steps wait for this answer; the rest of the oracle does not.

## 5. Dates (slices B3, B4)

`CompletionOutlook`, immutable, in `Modules/Forecasting/Domain`. Three named states, so that no code can read "no rows" as
"finished":

| State | Holds |
|---|---|
| Nothing left | - |
| Forecast | At least one row of (item, Team, distribution) |
| No forecast | At least one reason: "item X has no children", "Team Y has no forecast" |

**For a level 2 item it comes from the work, never from the forecast rows.** For each Team with remaining Work Items: its row, if it holds
at least one simulation; otherwise the reason "Team Y has no forecast", as today (`DeliveryCompletionForecast.cs:22-28`,
`ItemForecast.cs:88-111`). No Team with remaining Work Items: nothing left, or the table below when it has none at all. The
"day 0" row that today marks a finished Feature is not read.

`Blend`: any reason wins and all reasons are kept; otherwise the rows are joined; "nothing left" adds nothing. `Combine` takes the latest per
Team and then joins the Teams; only display calls it. Reasons hold item ids, so an item reached twice counts once. Shown
grouped, in the organization's words, with no unit name a reader may not see: "No forecast: 1 Change has no Epics."

**What an item counts as**

| Item | Counts as |
|---|---|
| Done in the tracker, no children | Nothing left (DD16) |
| With children, done or open itself | What its children say. All finished: nothing left. This is how a Feature works today |
| Open on level 3 or higher, no children | No forecast, "has no children" |
| Open on level 2, no Work Items, default size on | A guess, as today |
| Open on level 2, no Work Items, default size off | No forecast, "has no Work Items" (DD16). **Changes today:** it is ignored now, so some Deliveries lose their date. `Feature.IsOpenWithoutChildWorkItems` (`Models/Feature.cs:74`) already names the case |

**Laws, each a generated test:** grouping and order do not matter; blending twice changes nothing; nothing left changes
nothing; reasons are never lost; more items never give an earlier date; **never "nothing left" while any Work Item beneath remains**.

The rows stay apart until `Combine`, because blending one histogram per Team at each level gives a different shown
date in 35 of 400 random cases when forecasts used different numbers of simulations (`models/blend_check.py`).
Worked out on read and not stored. Start dates are not blended: an upper item shows its real start or none.

### Progress is a second, separate number (DD18)

| | Dates | Progress |
|---|---|---|
| Counts | Work Items, at every level | Items of the next level down; Work Items on level 2 |
| Kept in | `FeatureWork`: per Team, remaining and total. **Level 2 items only** | `ItemProgress` (done, total), worked out on read by Work Items. Level 2 reads it from `FeatureWork`, so nothing changes there |
| A child is done when | Its Work Items are | The tracker says so (state category Done). On level 2, the Work Item is Done, as today |

A Delivery's progress is the sum over its items. A Change without Epics is 0 of 0, shown as "-".

**The trap.** An upper item has no `FeatureWork`. Code that reads it for an upper item gets an empty list, which today means
"finished": no remaining work, 100 % likely, done today. Every reader is therefore changed or kept to level 2:

| Reader today | For an upper item |
|---|---|
| `Delivery.HasRemainingWork`, `CalculateMetrics`, `LeafUnitsWithoutForecast` (`Delivery.cs:71`), the check at `:575`; `ItemForecast.LikelihoodOn`; `DeliveryCompletionForecast` | The outlook (B3) |
| `ItemForecast.CanBeForecast`, `LeafUnitsWithoutForecast` (`:88-151`), and `DeliveryMetricValuesProjector`, which asks them | The outlook. With no `FeatureWork` they say "can be forecast" (B3) |
| `ItemForecast.StartOf` (`:70`) | Not called: an upper item shows its real start or none (B4) |
| `DependencyFacts.cs:37` | Level 2 items only: dependencies move the order of work, which is level 2 (DD10). Guarded in B1 |
| `Delivery` feature breakdown; `DeliveryMetricValuesProjector`, behind the daily record, the archive record and the history | `ItemProgress` (C3) |
| `FeatureDto`, `FeatureListRowDto` (per Team), `DeliveryWithLikelihoodDto` | One progress pair, no Teams (B4, C3) |
| Feature list column, `FeatureProgressIndicator`, `DeliveriesChips`, timeline bars, Delivery export | Same bar without Team rows (B4, C3) |
| `DeliveryBurnupChart` axis and tooltip, which say "Work Items" | The word of the next level (C3) |
| `Feature.Size`, size charts | Number of children (C1); write-back of size moved to Epic #6349 (DD27) |
| `EstimatedItemCount` (guessed part of the burnup) | Empty: no guesses above level 2 |
| `ForecastService`, its fingerprint, Team metrics, forecast candidates | Level 2 only, unchanged |
| Reports | Nothing: they read throughput and cycle times, which every unit has |

The stored columns keep their names (`TotalWork`, `DoneWork`, `RemainingWork` on daily and archive records). One Delivery uses one scale,
its own level's.

**The two numbers can disagree, and both are right.** CH-1 has 4 Epics. Three are Done; the fourth has every Work Item
finished, but nobody closed it. Progress: 3 of 4. Date: today.

## 6. Parents (slice B5)

The parent source is kept per connection and level id on the connection mapping; today's Team and Portfolio values
fill levels 1 and 2. Units can still override it. B5 counts items with no parent on the next level up, on the unit's page.

## 7. Address and API (slices A1, A4, A5)

| Route | Slice |
|---|---|
| Numbers instead of text on every level address that exists, and in the answers beside them | A1, below |
| `/levels/{l}/units`, `.../{u}`, `.../{u}/refresh`, `.../{u}/items`, `.../{u}/settings` | A4 |
| `.../{u}/metrics/...` | C1 |
| `.../{u}/members`, `.../{u}/reports` | C2 |
| `.../{u}/deliveries` | C3 |

`/teams` and `/portfolios` answer as now, marked deprecated. In the app: `/levels/{level}/units/7/...`, for Teams too (`/levels/1/units/7/...`);
`/teams/7/...` and `/portfolios/7/...` redirect. Roles and licence rules are those of the old routes.

### A1 in full: level addresses are numbers (DD15)

Delivered alone, before the next release, beside Epic #6511. **No database change, nothing visible.** The API and the app say 1 for
Team and 2 for Portfolio; inside, the text stays until A2. `LevelId` gets the one place that translates.

| Change | Where |
|---|---|
| `DELETE /levels/{level}`, `PUT /levels/{level}/names` | `API/LevelsController.cs:49,119` |
| `/connection-mappings/{c}/levels/{level}/readers`, `/types`, `/removals` | `API/ConnectionMappingsController.cs:34,48,56` |
| `level` in the answers: levels, connection mapping, readers, confirmed units, copy preview, upgrade notes | `LevelView`, `MappedLevel`, `UnitReadingDto`, `UnitKeyDto`, `MappingCopyPreviewDto`, the notes view |
| `levelId` of data freshness | `DataFreshnessDto`, `AppSettingsController` |
| The app's readers | `models/Levels`, `models/Mapping/UnitLevel.ts`, `LevelService.ts`, `ConnectionMappingService.ts`, the Organization and Refresh settings, the type lists of the create and settings pages |
| E2E | `tests/helpers/api/connectionMappings.ts`, page object `RefreshAndOrderingPage.ts` |
| Tests that pin the text and must change (`Contracts/`) | `LevelsWireContractTest`, `LevelRemovedWireContractTest`, `ConnectionMappingWireContractTest`, `ConnectionMappingCopyWireContractTest`, `UpgradeNotesWireContractTest`, `TerminologyKeyOnLevelWireContractTest`; `UnmappedItemTypeWireContractTest` (its refusal names a level: include it). Read and expected unchanged: `UpgradeNoteDismissalRequestWireContractTest`, `FreeTierLimitWireContractTest` |
| Other tests | `LevelsControllerTest`, `LevelsControllerLevelAboveTest`, `ConnectionMappingsControllerTest`, both `AppSettingsController` tests, `Acceptance/OneStructure`; frontend `MockApiServiceProvider.ts`, `OnboardingStepper`, `organizationTabs.test.tsx`, the Refresh settings |

A number nobody has: today's 404. All of these are unreleased (checked against v26.11.28.7, apart from a full read of every answer:
the slice lists them first).

- **Needs** nothing of #6785, #6377 or A2. **The unit counter is not in it**: it matters only when a third level can exist, so it goes to A2.
- **Shared with the running work:** none with #6784, whose commits on local `main` touch `API/Delivery*`,
  `Models/Delivery*`, `DemoDataService` and Promises. The next Stories (#6786, #6787) name `UnitId`, `StoredUnitKind` and `LighthouseAppContext`;
  A1 leaves all three alone.
- **Tests:** controllers on the service port; zod models; the E2E helper is run once, since an API changed.
- **Size S.** Build it on `main` as it is that day.

## 8. Slices

Fast means unit, model, IL rule or the in-process SQLite `ServicePortHarness`. No slice adds a host or container.
Every "prefactoring" is a separate commit; the named tests stay green over it.

### Feature P: preparation. Nobody sees a difference

| Slice | What it does | Size |
|---|---|---|
| A1 | Level addresses are numbers. On its own, before the next release | S |
| P1 | `Throughput` value object; the forecast window moves to Forecasting (section 8a) | M |
| P2 | Every reader of a duplicated Team or Portfolio column asks the owning context (section 2) | M |
| P3 | A level id beside every stored unit kind, filled and **written**, in the unique days too. So B2's first snapshots carry it | S |

Each can be released alone and rolled back: both copies stay written until A2. With P, what was feature A is seven slices, so it is
**two nwdes features**: P (A1, P1 to P3) and A (A2 to A5).

### Feature A: one kind of unit

| Slice | What someone sees | Size | Prefactoring | Tests |
|---|---|---|---|---|
| A2 | Nothing: units live in one table; new ones get numbers from one counter | L | Remove cross-table joins on Team and Portfolio; `UnitId` as two integers; `RefinementSettings` to Refinement. Green: repository and mapping tests | Counter under two writers. Migration over a seeded old-schema SQLite file, all references compared; the shared Postgres fixture for the same script |
| A3 | A Feature belongs to one Portfolio; upgrade note; the two-Teams warning | M | Unit's Features through one query | Harness; property over refresh orders |
| A4 | API: any unit through one set of routes | M | - | Controller on the service port; the OpenAPI file |
| A5 | One kind of page address; old links redirect | M | One detail page from its parts | Vitest |

A2 in commits: (1) joins and `Find(id)` calls that a two-column key breaks; (2) the `Unit` class, mapping and migration, in one, with the
duplicated members, their double writing and the copying seeders gone; (3) chart strategy and the backup text. Commit 1 is safe
alone; 2 cannot be cut. **One `Unit` class does not make A2 bigger**, because P2 and P3 go before it: fewer columns move, one mapping instead of
two. Still L.

### Feature B: as many levels as needed

| Slice | What someone sees | Size | Tests |
|---|---|---|---|
| B1 | Add a level anywhere; the set-up sentence names all levels | M | Domain; harness for two admins |
| B2 | **Walking skeleton:** create a unit on it from the Overview; it lists its items (Jira, Azure DevOps) | L | Harness; one E2E on demo data |
| B3 | A Delivery's date comes from `CompletionOutlook`. A Feature without Work Items now stops it (DD16) | M | Generated laws; today's Delivery date tests stay green |
| B4 | Items on upper levels show a date, or why there is none, and progress | M | Harness; Vitest |
| B5 | Parent source per level, and the count of items without a parent | M | Connector tests; harness |

B3 was more than a day: the new value, about 25 readers and a visible change to Deliveries. It is cut in two, and the parent
source and its small count are one slice, so B stays at five. B3 needs no new level and can be built at any time after A.

### Feature C: everything a unit has

| Slice | What someone sees | Size |
|---|---|---|
| C1 | Metrics and their history | M |
| C2 | Roles and reports | M |
| C3 | Deliveries chosen by hand, with date and history | M |
| C4 | Deliveries by rule and from the tracker | M |
| C5 | Any empty level above the Teams can be removed; free tier on many levels | S |

DISCUSS's C5 (Overview, sentence) moved to B1 and B2: without it nobody can reach the new unit. DISCUSS's C3 was L and is
cut in two. Write-back moved to D4, and D4 later to Epic #6349 (DD27).

### Feature D: every tracker and client

| Slice | What someone sees | Size |
|---|---|---|
| D1 | Linear initiatives as a level | M |
| D2 | CSV items of any level | S |
| D3 | CLI and MCP on any level, major version | M |

## 8a. P1: the `Throughput` value object

Today `RunChartData` is throughput, arrivals, started items and work in progress over time. Only throughput drives
forecasts, and the window and filter a forecast uses sit in Flow metrics.

**Every unit, on every level, has a Throughput: its finished items per day.** Only the Teams' drives forecasts.

| Type | Where | Holds |
|---|---|---|
| `Throughput` | Flow metrics, `Contracts` | Immutable. For each day of a window: the items finished. Total, days with items, count on a day; `Keeping(items)`, `WithoutDays(days)` |
| `ForecastSample` | Forecasting, `Domain` | Immutable. The daily counts a forecast draws from. Made from a Throughput, or from created items (`ForecastService.cs:44` forecasts those too) |
| `ForecastWindow` | Forecasting | What `ThroughputSettings` and `LeafCapacity` say: which days, which rules |

Two types, because Forecasting's `Domain` may use only `Models` and .NET (ADR-270). `RunChartData` stays for
arrivals, started items and work in progress.

**Laws:** keeping some items never changes the number of days; leaving out days never changes the other days' counts; the two can be done in
either order; the total is the sum of the days; two windows side by side make the same as one over both.

| Changes | How |
|---|---|
| `TeamMetricsService`, `PortfolioMetricsService`, `BaseMetricsService` (predictability, process behaviour) | Answer and read `Throughput` |
| `TeamMetricsService.cs:107-141, 889-926` | Window, rules and `ForecastThroughputStatus` move to Forecasting |
| `TeamMetricsService.cs:392`, `ProcessBehaviorSnapshotWriter.cs:146-154` | Ask the window through Flow metrics' own port, like `IThroughputFilter`; Forecasting answers it. No new edge in ADR-270 |
| `ForecastService`, `ForecastRunPlan`, `ForecastDataSufficiencyPolicy`, `ForecastInputFingerprint` | Read `ForecastSample` |
| `ForecastController`, `ForecastRealityCheckController`, Refinement | Ask Forecasting instead of Flow metrics; both edges exist |
| Metrics controllers, Reports | Map `Throughput` to the same answer |

**Must stay green, unmodified:** `LeafCapacityInForecastingTest`, `FeatureWipWireContractTest`, `RealityCheckWireContractTest`,
`ForecastRoundsKeepTheirRefreshLogEntryTest`, the frontend and E2E tests. **Cannot stay unmodified:** 43 backend test files name
`RunChartData`, `SeededForecastsStayTheSameTest` among them; there only the type name changes, never an expected number.
The fingerprint's text must stay the same to the byte, or every forecast is computed again after the upgrade.

**Why before A2 and not at the start of C1:** B3 does not read `RunChartData`, so it does not force this. P2 does: it moves the
window out of exactly these methods, and would otherwise change them twice. Size M, mostly test set-up.

## 8b. Other moves into the owning module

Only where a slice changes that code anyway. Each is its own commit and changes no behaviour.

| Move | Slice | Size |
|---|---|---|
| Refinement settings off the Team, into Refinement | A2 | S |
| `InfersDefaultFeatureSize` into Work Items' `DefaultSizeGuess` (one new column) | P2 | S |
| `PortfolioRepository.TeamIdsOf` and `GetPortfolioIdsForTeams`, which read `FeatureWork`, into Work Items | A2 | S |
| The holder's queries out of `FeatureRepository`, into Work Items | A3 | S |
| `DeliveryCompletionForecast` into Forecasting's outlook | B3 | S |
| The admin-role choice copied in `RoleInScope`, into Access | C2 | S |

**#6378 and #6386 do not become part of C1.** C1 adds no third metrics class, so it does not need **#6378**, and P1 already cleans the
throughput part. **#6386** covers every metrics route of both kinds and would make C1 too large; it stays its own item before C1.

## 9. C1: metrics

`PortfolioMetricsService` works from items and their state history, so nearly all of it is right on any level.

| Part | Change |
|---|---|
| History | Starts by itself in B2: the recording handlers run on the refresh event of any upper unit, and what they write carries the level id since P3 |
| Past days | The gap filler rebuilds them from item history, as for a Portfolio today (`OverTimeFillTarget.cs`) |
| Size | On level 3 and higher, the number of items one level below, read from the parent links. Level 2 keeps Work Items |
| Predictability score | Kept: it is about the unit's own finished items |
| Routes | The 39 of `PortfolioMetricsController` answer under the unit address through one controller taking a unit; the old class forwards |
| Events | No new one. `PortfolioFeaturesRefreshed` is renamed `UnitItemsRefreshed` as it is touched |

#6386 goes first (section 8b).
**Sad paths:** no finished items: today's empty charts. Unit deleted: its snapshots go
(`UnitDeletedSnapshotCleanupHandler.cs`), by level and number. **Loading and failure:** `WidgetShell`, unchanged.
**Tests:** model for size; harness for recording and clean-up; IL rule that no snapshot is written without a level id.

## 10. C2: roles and reports

| Part | Today | Change |
|---|---|---|
| Rule on one unit | Scope kind and number | Level id and number. `PermissionScopeType` stays for System and all units |
| Admin role | `EffectiveAccess.AdminRoleOn`: Team Admin on the leaf, Portfolio Admin above | Same two stored values. Portfolio Admin means "admin of this upper unit". Carry-in closed: the choice is by position, written down once (it is now copied in `RoleInScope`) |
| All units | Already reaches every level (`AppliesTo.cs`) | None |
| Group rule, API key | One unit by kind | By level; the pickers list units under their level |
| Creating an upper unit | As a Portfolio | Same rule, any level |
| My summary | `AdminTeamIds`, `AdminPortfolioIds` | Add one list of (level, unit); `useRbac().isUnitAdmin(level, unit)`. The old lists stay for clients |
| Reports | Two owner columns | (level, unit), already moved in A2. Bulk wizard lists owners under their level. Cap stays one per type and unit without Premium |

A role does **not** reach the units below or above: an admin of a Change unit gets nothing on its Epics. A level 3 page
therefore shows counts and dates that come from units the reader may not open, but never their names, as a
Delivery does today with Teams.
**Sad paths:** a role on a deleted unit goes with it, as today. Rights that name an unknown level grant nothing.
**Loading and failure:** the Access tab and Reports tab look as they do now. **Tests:** property: no rule on one unit
gives anything on another; harness for group rules and keys.

## 11. C3 and C4: Deliveries

| Part | Answer |
|---|---|
| Owner | (level, unit); the column exists from A2 |
| Items | The unit's own items. Already held ones stay selectable, as today |
| Date and chance | `Blend` of its items' outlooks. Any part without a forecast: no date, and the reasons (DD11) |
| Progress, burndown and burnup | Items of the next level down, summed over the Delivery's items (DD18, section 5). Simpler than counting Work Items through the levels; C3 stays M |
| Daily record | `DeliveryMetricSnapshotRecordingHandler` runs for the unit of the event. Add: every unit on a higher level, because their dates just moved. One row per Delivery and day, so a repeat overwrites |
| Rules | `DeliveryRuleService` reads the unit's items and its connection's fields. Nothing level-specific but the type |
| Sources | `DeliverySourceResolver` narrows the Release's members to the unit's items. Same |
| Publishing the date to the tracker | Same handler, same widening as the daily record |
| Refresh order | A unit's refresh matches rules and reads sources; the date follows when any level below forecasts |
| Archive | Keeps all its items (DD13). Its pinned record is not recomputed |
| Free tier | One Delivery per unit, as today |
| Notes | By Delivery id. No change |

**Sad paths:** a rule that matches nothing keeps the items it had, as today. Source gone: flagged, values kept. An item
leaves the unit: it leaves active Deliveries. Two refreshes save one Delivery: the version check that exists.
**Loading and failure:** the Delivery tab's today; instead of a date it can say:
```
Spring release   30 Apr     No forecast: 2 Changes have no Epics.
                            [Show them]
```
**Tests:** harness for hand-picked, rule and source; property that a Delivery of Changes equals one of all their
Epics when every Change has Epics. **#6784 and #6785 are changing this code now**: check again the Delivery class, its
feature list and date check, and `DeliveriesController`.

**Epic #6477 is removed (DD23).** Its package exists (#6510), items by id is #6785, one date rule is B3, upper items B4, any level is C3 and C4.
Nothing else in it was still needed.

## 12. C5: removing a level, and the free tier

**Removing.** Any level above the Teams that holds no unit, not only the top one: it is the same code, and it undoes a level
added in the wrong place. Same refusal as today (`level-holds-units`). Its mappings go; its id is not used again.

**A lapsed licence today:** with more than one Portfolio, *all* Portfolios stop refreshing
(`UnitRefreshEligibility.cs`). They stay readable and deletable, and cannot be changed or refreshed. Three Teams are the limit on the leaf.

**On many levels** (DD19): the same rule by position. Level 2 keeps its one free unit;
every unit higher up freezes the same way. The level itself stays, can be removed when empty, and cannot be added.

The date of a frozen Change still moves while its Epics refresh, since it is worked out on read. Accepted.

## 13. D1 to D3

**D1 Linear.** Linear has no query and no item types: a unit reads every Project of the workspace
(`LinearWorkTrackingConnector.cs:107-146`). Level 2 stays Projects. Levels above offer two types on Connection mapping,
**Initiative** (no parent initiative) and **Sub-initiative**; the admin ticks which level reads which. A Project's
parent is its first initiative, as today. `ConnectionMapping.UsesItemTypes` becomes per level. One new query, paged, for all initiatives with
their parent. Deeper nesting: every sub-initiative is the same type, so one under another has no parent on the next
level and is counted by B5. Not Linear's plan: sub-initiatives missing, the type finds nothing. **Unverified:** the field
names for the parent initiative; one look with the maintainer's key at the start.
**Consequence of A3:** two Linear Portfolios on one connection read the same Projects, so the second goes empty. Accepted (DD20); no
filter is added, and the upgrade note lists it like any other.

**D2 CSV.** Each unit has its own file, filtered by type, with a parent column. Once B2 takes a level, an upper unit reads its file
with no new code. Left: the settings page for it, "Owning Team" and "Estimated Size" read on level 2 only, demo data with a third level, docs. Ids that repeat in two files of
one connection are one item (DD5). The demo already has one, `ORI-101` in two Projects, so A3 changes the demo.

**D3 clients.** Designed from the public pages only; the repository is not read here.

| Now | After |
|---|---|
| Team and Portfolio commands | `unit list --level`, `unit get`, `unit refresh`, `unit items`, with `--level` and `--unit` |
| `lighthouse_team_*`, `lighthouse_portfolio_*` MCP tools | `lighthouse_unit_*` taking level and unit; `lighthouse_level_list` to find them. Default level: Teams |
| `--team-id`, `--portfolio-id` | Kept as shorthand for level ids 1 and 2 |

Major, because tool names go. Against an older Lighthouse the new client says which version it needs. The old server routes go one
major later. Reports, metrics and Deliveries need C1 to C3.

**D4 write-back** moved to Epic #6349 (DD27): write-back stays on levels 1 and 2 in this Epic. What was planned here is kept in that Epic's description.

**At the wrap-up:** note where "Portfolio" is left (DD21), and make DD3's reminder Story. There is no clean-up slice.

## 14. Screens

Proposals, shown at the start of each DELIVER.

**A3** (info alert on the unit's page; a unit the reader may not see is not named):
```
(i) 3 Epics your query returns belong to another Portfolio.   EP-12, EP-19 -> Payments    EP-40 -> (no access)
```
**B1** (today's `LevelsBox` table; "+" adds above that row):
```
 Level  Unit                   Item
 3      Program · Programs     Change · Changes      [+] [Edit] [Remove]
 2      Portfolio · Portfolios Epic · Epics          [+] [Edit]
 1      Team · Teams           Work Item · Work Items[+] [Edit]
```
**B2** Overview: one table per level, highest first, each with its own Add button in the title row:
```
 Programs                                         [+ Add Program]
   Digital        12 Changes
 Portfolios                                       [+ Add Portfolio]
   Payments       31 Epics
 Teams                                            [+ Add Team]
```
**B2, B4, B5** unit page:
```
 Program "Digital"      [Items]  [Settings]
 Change            Progress      Likely by (85%)
 CH-1 Portal       2 of 4 Epics  12 Mar
 CH-2 Archive      -             No forecast: has no Epics
 CH-3 Search       0 of 3 Epics  No forecast: 1 Team has no Throughput
 (i) 2 Changes have no parent on the next level.
```
Tabs of C appear with their slice, not empty before.

| View | Loading | Failure |
|---|---|---|
| Notes (A3, B5) | Nothing, never "0" | One line with Retry |
| A5, B2 page and Overview | `LoadingAnimation` | Its message, never an empty list; a level whose list fails says so alone |
| B1 | Button busy | The refusal's text, and the levels read again |
| B4 dates | With the rows | With the rows |
| B5 settings | Disabled while read | Not editable, and says so |
| C1, C2, C3 | Today's tabs | Today's |

The Features page keeps showing level 2 only: it is where the Teams' order is set (DD10).

## 15. Rules, reuse, events, improvement items

**Architecture rules**

| Rule | Scope |
|---|---|
| Only the holder store writes the holder | Whole assembly |
| Only `LevelPosition` compares positions | All modules |
| `CompletionOutlook` uses only Forecasting's domain | Transitively |
| Nothing names the old tables | All, migrations apart |
| `FeatureWork` is read only by Work Items, Forecasting and Team metrics; everybody else asks `ItemProgress` or the outlook | All modules, with a shrinking list |

**No check on the word "Portfolio".** A list of about 300 backend files would have to be edited in nearly every commit, for a word that
may stay (DD21). What must hold is that a new level does not depend on it, and B2's tests, which use a third level, show that.

| Part | Decision |
|---|---|
| Metrics, snapshots, Delivery rules and sources, refresh steps, forecast combining, `LevelsBox`, `DataOverviewTable`, detail page | REUSE or EXTEND |
| `CompletionOutlook` | CREATE_NEW: the rule is in four places, none can own it for items |
| `LevelPosition` | CREATE_NEW: `LevelRole` has two values |
| `ItemProgress` | CREATE_NEW: today the number is read off `FeatureWork` in about ten places |
| Unit counter | CREATE_NEW: no numbering for a two-column key on SQLite |

**Events:** new `ItemLeftUnit` (Work Items to Promises) and `LevelIntroduced`. Also, forecasts updated on one level reach
Promises for the levels above.

| Improvement item | When |
|---|---|
| Epic #6511's #6785 | Before A2 |
| #6377 split `WorkItemService` | Before A3 |
| #6714 OpenAPI file | Before A4 |
| #6386 | Before C1. #6378 is no longer needed (section 8b) |

**Check again before DELIVER:** that A1 shipped before the next release, the Delivery class, the two exception lists,
new migrations, the highest ADR number (292 today).

## 16. Not verified

| Claim | Checked when |
|---|---|
| EF maps `Unit` and its two empty subclasses onto a two-column key | First hour of A2 |
| The migration on Postgres, and on a copy of a real large database | A2 |
| Reading all outlooks beneath a large unit is fast enough | B4 |
| Linear's field names for a parent initiative | Start of D1 |
| What the clients contain beyond the public pages | Start of D3 |
| Screens | Sketch review at the start of each DELIVER |
