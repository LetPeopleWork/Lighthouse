# S5 proposal: one general upgrade test

Basis: M8 and M9 of 2026-12-28. Everything here comes from reading. Nothing was built or run, so every duration of the new test is an estimate. "Release contains migration" was checked with `git ls-tree <tag>`.

## In short

One installation is filled as release **26.7.11.4** (July) left it, upgraded to **26.11.28.7** (November), given the data that only later releases can hold, and upgraded to the newest version. It runs on SQLite and on Postgres. A general rule compares every stored value before and after each upgrade. Nine named checks look at what the migrations fill in or change on purpose. It replaces 17 of the 42 test methods, 3 more go without a replacement, 22 stay. All nine "goes through an older schema" entries leave the guard's list and one new entry joins.

## 1. The starting release

A test of migrations stops at a migration, not at a release, so it needs the last migration each release shipped:

| Stop | Release | SQLite | Postgres |
|---|---|---|---|
| 1 | 26.7.11.4 | `20260711064246_AddIsPredefinedToAdditionalFieldDefinition` | `20260711064256_...` (same name) |
| 2 | 26.11.28.7 | `20261127160350_AddWithinSleSnapshots` | `20261127160359_...` (same name) |

The time stamps differ per database, the names do not. The test finds the migration by its name (`GetMigrations()`, ends with `_AddWithinSleSnapshots`), so there is one constant per stop and not two.

| Choice | Covers | Costs |
|---|---|---|
| Only 26.11.28.7 | Level numbers, one units table, one holder, report owners. Not the moves from July to early November (blocked rules, repairs, recorded day, connection defaults, parent sources) | Smallest seed |
| Only 26.7.11.4 | All moves of July data. Not reports, archived Deliveries, three history tables or refresh fingerprints: those did not exist yet | One seed |
| **Both, in one run (recommended)** | Both rows above | One more seed of about 14 tables; next to no time, the migrations run once either way |
| Older than July | Six more shipped migrations from December 2025 to May 2026, on both databases, which no test covers today either | A second, older set of columns for every table |

26.7.11.4 is the last release before the first migration that today's tests cover, so nothing is lost at that end.

**Moving forward.** A stop is added, never moved: when a migration changes existing data, the last release before it becomes the next stop if the newest stop cannot hold the data in question. Usually it can, and only rows are added. The first stop is removed when the project stops supporting an upgrade from that release.

**An important simplification.** An installation goes from release to release; states between two releases never existed outside development. The tables for levels, leaf capacities, size guesses, forecast fingerprints and lost item types were created after 26.11.28.7 and first shipped in 26.12.23.1. So on every upgraded installation they are empty while the migrations run, and the start of Lighthouse fills them afterwards. Tests that seed them test a state no user has.

## 2. What the seeded installation holds

Written with plain SQL through `StoredSchema` (today in `Data/UnitsTableUpgradeTest.cs`), which fills required columns by itself. The seed names only what matters. Base: `UnitsUpgradeScenario`, which already has most of the first block.

**Stop 1, July (33 tables)**

| Tables | Content |
|---|---|
| Connections, options, fields | Two connections, one field each |
| `Teams`, `Portfolios` | Numbers 1 to 3 on both levels (the same numbers on purpose). Number 9 existed on the leaf level and was deleted, a role and a history row still name it. One unit each: names its own connection's field, a deleted field, another connection's field, nothing. Blocked states and tags. Rule sets with one complete and one empty condition. Feature WIP 0, 1 and 4, the last with auto-adjust on |
| `Features`, `FeaturePortfolio`, `FeatureWork`, forecasts, `WorkItems`, transitions | Three Features; two of them are claimed by two upper units, the higher number stored first |
| `Deliveries`, `DeliveryFeature`, `DeliveryMetricSnapshots` | One active Delivery per upper unit; three snapshots on three days |
| Roles, group roles, API key roles, blocked history, refresh log | One row per kind of scope or owner: system, leaf unit, upper unit |
| The rest (settings, terminology, blackout, OAuth, licence, write-back ...) | One row each, so the general rule sees the table |

**Stop 2, November (46 tables)**: one report per level with a note, an archived Delivery with a closure record, percentile, process behaviour and within-SLE history for both levels, a sizing log entry, a dependency, a role on all units, a fetch fingerprint and refinement settings on existing units, a dependency field, and one row in each remaining new table.

## 3. What is checked

**The general rule**, after each of the two upgrades, for every table that existed before it:

1. **The seed is complete.** Every table holds at least one row before the upgrade, otherwise the test names the empty table.
2. **No row is gone, no stored value is different.** Rows are found by their old key. Every column that held a value holds the same value. This is stronger than counting rows or looking for nulls. For `Teams` and `Portfolios` the rule also looks the row up in `Units`, on level 1 or 2.
3. **Every reference resolves.** `PRAGMA foreign_key_check` on SQLite; Postgres refuses a broken reference by itself.
4. **Today's Lighthouse reads it.** Every mapped table is read once with today's model, so a value it cannot read fails.

What a migration changes or drops on purpose stands in one short list, column by column, each with a reason: blocked states and tags, repaired rule sets, cleared field references with their estimation details, Feature WIP and auto-adjust, the columns that moved to their own tables, the rows an item's move takes out of active Deliveries, table `PortfolioTeam`, column `ForecastHowMany`. **A new migration that changes seeded data fails here until somebody adds a line.** That is what keeps the test up to date.

**What the general rule cannot see:** a wrong value in a *new* column or table; a column the seed left empty; anything the start of Lighthouse does after the migrations; whether a combination of data nobody seeded survives. The named checks are for the first.

**The named checks**

| # | After the upgrade |
|---|---|
| N1 | Blocked states and tags are blocked rules with the same meaning, on both levels |
| N2 | Empty conditions are gone from blocked rules and forecast filters, the complete ones stay (**new: no test covers this today**) |
| N3 | Each Delivery snapshot has the calendar day it was recorded on |
| N4 | A unit that named a field of its connection owns that setting; the others follow the connection. The list of parent sources is the text today's code writes |
| N5 | Feature WIP is at least 1 and nothing adjusts itself |
| N6 | Fetch fingerprints and refinement settings are in their own tables under their unit; the counter for new units is above every number ever named, 9 included |
| N7 | Roles, history rows and refresh logs say the level of their unit; system-wide ones say none; reports name their owner by level and number |
| N8 | An item two upper units claimed belongs to the lower number, left the other's active Delivery but not its archived one, and the upgrade notes say so |
| N9 | Before the first upgrade, two snapshots of one Delivery on one day: the start refuses, names the Delivery and the day, and changes nothing. The extra row is then removed and the upgrade goes on |

N9 keeps the "colliding population" case, on both databases and through the real start (`ApplyMigrations`), without another set of migrations. The check in `DeliveryMetricSnapshotDayCollisionGuard` still ships, so it should keep a test.

## 4. Every existing test method

"General" is the rule of section 3. Cases in brackets.

| Test method (shortened) | What happens |
|---|---|
| **BlockedRuleSetMigrationTests** | |
| On SQLite / on Postgres: persists the rule set column (2 methods) | **Stay**, from a migrated copy: they write and read with today's model |
| On SQLite / on Postgres: backfills and is idempotent (2) | N1. **Lost:** going down and up again leaves the rows unchanged; the rule evaluated by today's service. N1 compares the conditions, and `BlockedItemServiceTest` covers how they are evaluated |
| **ConnectionDefaultsUpgradeMigrationTests** | |
| On SQLite / on Postgres: owners keep, others follow (2, with 7 cases each) | N4 for parent, size estimate, owner and estimation. **Lost:** a working dependency field that a unit set between release 26.8.31.7 and the migration of October (`AddPortfoliosDependencyFieldDefault`) keeps its own setting: no check covers this step. Also a dependency field that names a missing field (the column is newer than July), and that the fetch fingerprint stays equal. The fingerprint is computed from values the general rule compares |
| **DeliveryMetricSnapshotDayKeyMigrationTests** | |
| Same-day write updates in place | **Stays**, from a migrated copy |
| Existing rows backfill to their day (2 cases) | N3, General |
| Migration is additive only | **Dropped.** It reads the text of one shipped migration. `ExpandOnlyMigrationGuardTest` checks every newer one |
| Keeps the legacy column and index, SQLite | **Dropped.** General still reads the old column. The two index names are only protected by the comparison of model and migrations |
| Colliding rows abort (2 cases) | N9 |
| Same calendar day no longer blocks the start | **Stays**, from a migrated copy |
| Day is exempt from the UTC converter | **Stays**, from a migrated copy |
| **ParentSourcesUpgradeMigrationTests** | |
| On SQLite / on Postgres: lists overrides, going down keeps the old columns (2) | N4. **Lost:** going down; a connection default and "own, but none", which could only be set from October on |
| **FeatureWipUpgradeMigrationTests** | |
| On SQLite / on Postgres: at least 1, no auto-adjust (2) | N5 for the unit's own columns. The second table, `LeafCapacities`, is empty in every real upgrade (section 1), so that half goes |
| **UnitsTableUpgradeTest** (SQLite) | |
| Everything still names the same unit | General, N6. **Lost:** the item types a connection gives each level, again a table that is empty in every real upgrade |
| Two units created at once take new numbers | "New numbers are above old ones": N6. "Two at once get two numbers": **stays**, from a migrated copy |
| The same on an installation without units | **Stays**, merged with the row above: after the split both ask the same question |
| **UnitsTableUpgradeOnPostgresTests** | |
| Everything still names the same unit | General, N6 |
| Two units created at once take new numbers | As on SQLite; **stays**, because two writers wait for each other differently on Postgres |
| **ItemHolderUpgradeOnPostgresTests** | |
| Item belongs to the lower number | N8, and the new row in `OrganisationStructureQueryTest` for how it reaches the reader |
| **OneHolderPerItemTest** | |
| Eight methods: first to refresh holds; stays and moves on; holder deleted; no access; leaves active Deliveries; two leaf units; no warning; any order (4 seeds) | **Stay unchanged** |
| After the upgrade the item belongs to the lower number | N8, and the new row in `OrganisationStructureQueryTest` for how it reaches the reader. The feature list after an upgrade is no longer read through the service; the other eight methods read it |
| **RowsSayTheLevelOfTheirUnitTest** | |
| Rows stored before the upgrade say the level | N7, now on Postgres too. `UnitTypeLossNotices` goes: empty in every real upgrade |
| Rows written after the upgrade; one history row a day (4 cases) (2 methods) | **Stay unchanged** |
| **RolesAndReportsOnAnyLevelTest** | |
| Reports stored before name their owner | N7, now on Postgres too |
| Roles stored before name their level; old admin reads as Admin | N7 for levels 1 and 2. **Dropped:** a role on level 3, which no release before 26.12.23.1 could have. "Reads as Admin" is covered by `Admin_given_on_a_Program...`, which stores the old value too |
| Five methods: report on a Program; summary; admin given (2 cases); API key; L3 | **Stay unchanged** |

Count: 17 replaced (some in part), 3 dropped (additive only, legacy index, and the empty-installation case merged into its neighbour), 22 stay.

**One upgrade test the guard's list does not show:** `Data/DefaultSizeGuessMigrationTest.cs` runs the steps of one shipped migration by hand in memory. It costs almost nothing, but its table is empty in every real upgrade. Recommended: delete it too. No examine command upgrades an older schema.

**Lost altogether, in plain words**
- **Going back down.** Lighthouse never does this: the only calls in the product migrate up. The way back is the backup.
- **Running a data migration twice.** EF records what has run. No user can reach it without going down first.
- **Settings that could only be made between two stops** (October's connection default, "own, but none", a broken dependency field). A third stop at 26.11.1.2 would bring back the first two for a few lines. Not recommended: these migrations have shipped.
- **A working dependency field set between August and October.** A unit that set one between release 26.8.31.7 and the migration of October (`AddPortfoliosDependencyFieldDefault`) keeps its own setting; no check covers this step. The maintainer accepted this on 2026-12-28; no third stop is added.
- **Precision of a failure.** One seed serves everything. A failing general rule names table, row and column, not the migration.

### What is gone, by name

Written after the removal, 2026-12-28. 23 test methods (37 cases with their rows) are gone, and three new ones joined. Every other test
method of section 4 keeps its name, its steps and its checks. "General" is the rule of section 3, and N1 to N9 are its named checks. Both run
on SQLite in `UpgradeFromAnOlderReleaseTest` and on Postgres in `UpgradeFromAnOlderReleaseOnPostgresTests`. What else is lost stands above.

| Class | Removed name | Replaced by |
|---|---|---|
| `BlockedRuleSetMigrationTests` | `Migration_OnSqlite_BackfillsLegacyBlockedConfiguration_AndIsIdempotent` | N1 |
|  | `Migration_OnPostgres_BackfillsLegacyBlockedConfiguration_AndIsIdempotent` | N1 |
| `ConnectionDefaultsUpgradeMigrationTests` | `On_SQLite_owners_that_named_nothing_or_a_missing_field_follow_and_owners_keep_their_field` (7 cases) | N4; the case `PortfoliosDependencyField` is dropped |
|  | `On_Postgres_owners_that_named_nothing_or_a_missing_field_follow_and_owners_keep_their_field` (7 cases) | N4; the case `PortfoliosDependencyField` is dropped |
| `DeliveryMetricSnapshotDayKeyMigrationTests` | `ExistingRows_BackfillToTheirOriginalDay` (2 cases) | N3, General |
|  | `Migration_IsAdditiveOnly_AndDropsNothing` | dropped |
|  | `Migration_KeepsTheLegacyColumnAndIndex_OnSqlite` | dropped |
|  | `CollidingRows_AbortTheMigrationWithADiagnosticNamingThem` (2 cases) | N9 |
| `ParentSourcesUpgradeMigrationTests` | `On_SQLite_the_upgrade_lists_each_override_with_the_own_parent_and_going_down_keeps_the_old_columns` | N4; going down is dropped |
|  | `On_Postgres_the_upgrade_lists_each_override_with_the_own_parent_and_going_down_keeps_the_old_columns` | N4; going down is dropped |
| `FeatureWipUpgradeMigrationTests` | `On_Sqlite_the_upgrade_makes_every_Feature_WIP_at_least_1_and_switches_the_auto_adjust_off` | N5 |
|  | `On_Postgres_the_upgrade_makes_every_Feature_WIP_at_least_1_and_switches_the_auto_adjust_off` | N5 |
| `UnitsTableUpgradeTest` | `After_the_upgrade_every_Team_and_Portfolio_and_everything_that_named_one_still_names_the_same_unit` | General, N6 |
|  | `A_Team_and_a_Portfolio_created_at_once_after_the_upgrade_take_two_numbers_no_row_ever_named` | N6, and `NewUnitNumbersTest.Two_units_created_at_once_on_two_levels_take_two_different_numbers` |
|  | `On_an_installation_that_never_had_a_unit_the_first_Team_and_Portfolio_created_at_once_take_two_different_numbers` | The same test in `NewUnitNumbersTest`: it starts without units |
| `UnitsTableUpgradeOnPostgresTests` | `After_the_upgrade_on_Postgres_every_Team_and_Portfolio_and_everything_that_named_one_still_names_the_same_unit` | General, N6 |
|  | `A_Team_and_a_Portfolio_created_at_once_after_the_upgrade_on_Postgres_take_two_numbers_no_row_ever_named` | N6, and `NewUnitNumbersOnPostgresTests.Two_units_created_at_once_on_two_levels_take_two_different_numbers_on_Postgres` |
| `ItemHolderUpgradeOnPostgresTests` | `After_the_upgrade_on_Postgres_an_item_two_upper_units_read_belongs_to_the_lower_number_and_leaves_the_others_active_Delivery` | N8, and the new row in `OrganisationStructureQueryTest` |
| `OneHolderPerItemTest` | `After_the_upgrade_an_item_two_upper_units_read_belongs_to_the_lower_number_and_leaves_the_others_active_Delivery` | N8, and the new row in `OrganisationStructureQueryTest` |
| `RowsSayTheLevelOfTheirUnitTest` | `Rows_stored_before_the_upgrade_say_the_level_of_their_unit_once_upgraded` | N7 |
| `RolesAndReportsOnAnyLevelTest` | `Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit_once_upgraded` | N7 |
|  | `Roles_stored_before_the_upgrade_name_their_unit_on_its_own_level_and_an_old_admin_role_reads_as_Admin` | N7, and `Admin_given_on_a_Program_is_stored_on_its_level_and_listed_as_Admin`; the role on level 3 is dropped |
| `DefaultSizeGuessMigrationTest` | `AGuessThatAlreadyExistsTakesWhetherItsPortfolioGuessesTheSize` | dropped |

The new row is `The_notes_name_every_item_the_upgrade_moved_with_the_unit_that_lost_it_its_holder_and_the_Deliveries_it_left`. N8 reads the
table and `UpgradeNoteSourcesTest` reads the adapter, so without it no test noticed a query that leaves the moved items out.

Two classes have a new name and keep their other tests by name: `BlockedRuleSetMigrationTests` is `BlockedRuleSetColumnTests` (2 tests) and
`DeliveryMetricSnapshotDayKeyMigrationTests` is `DeliveryMetricSnapshotDayKeyTests` (3 tests).

## 5. Where it goes, how it runs, what it costs

| File (under `Lighthouse.Backend.Tests/`) | Content |
|---|---|
| `Data/UpgradeFromAnOlderReleaseTest.cs` | The checks, on SQLite, in the fast lane |
| `Integration/Containers/UpgradeFromAnOlderReleaseOnPostgresTests.cs` | The same checks on `SharedPostgresContainer.NewEmptyDatabaseAsync()` |
| `Data/InstallationOfAnOlderRelease.cs` | The stops, the seed, the upgrade, the general rule, the list of changes on purpose |
| `Data/StoredSchema.cs` | Moved out of `UnitsTableUpgradeTest.cs`, otherwise unchanged |

The checks stand once, in an ordinary class (`ChecksAfterTheUpgrade`) that both test classes run as cases; the two test classes only bring the database. A shared base class does not work: a container test must derive from `IntegrationFixture`, and a fast test must not. The upgrade runs once per class in the one-time set-up; each check is a test that only reads, so a failure says what broke. No web host.

**Time, estimated:** SQLite 3 to 6 s, Postgres 3 to 8 s. The seven container classes take 147 s in CI today, added up; the tests of them that stay need tenths of a second on a copy. The saved wall-clock time is smaller, because classes run in parallel.

**The guard's list:** all nine `OlderSchema` entries leave, `InstallationOfAnOlderRelease.cs` joins. 15 entries become 7. `MigratingInATestGuardTest.cs` is the frozen oracle of S3, so its approval has to be renewed after this edit.

## 6. How it stays up to date

**Rule for the test-writing skill (backend half):**
> A migration that changes, moves or drops stored data extends the upgrade test in the same commit: rows in `InstallationOfAnOlderRelease` that the migration touches, and a named check for each new column or table it fills. Do not write an upgrade test of its own. Add a stop only when the newest stop cannot hold the data.

**A reminder check: worth it, and small.** The general rule already fails when seeded data changes. It stays silent when a migration only fills something new. One test closes that, about 25 lines on the helpers of `ExpandOnlyMigrationGuard` (`ExtractUpMethodBody`, `TimestampOf`): a migration newer than a noted time stamp whose `Up` contains `Sql(`, `UpdateData`, `InsertData`, `DeleteData`, `DropColumn`, `DropTable` or `Rename...` fails, and the message says what to extend and then to raise the time stamp. `ExpandOnlyBaselineTimestamp` works the same way today. In the last five months it would have fired for about 20 migrations. It cannot check that the author really extended the test; a reviewer does.

## 7. What proves the test can fail

Each break is made in a real migration, built (the migrations are referenced as built files, so build them first), run, and restored.

| Break | Fails |
|---|---|
| `MoveUnitsIntoOneTable`: copy upper units with a fixed done cut-off instead of their own | General, rule 2 |
| `MoveUnitsIntoOneTable`: leave the history tables and roles out of the counter's start | N6 |
| `BackfillBlockedRuleSetJson`: leave out the tags | N1 |
| `GiveEachItemOneHolder`: `MAX` instead of `MIN` | N8 |
| `AddLevelIdToUnitRows`, **Postgres only**: upper units get level 1 | N7 on Postgres, while SQLite stays green |
| `RepairIncompleteForecastFilterConditions`: empty the statement | N2 |
| Remove one line from the list of changes on purpose; empty one seeded table | General, rules 2 and 1 |
| A scratch migration file with `Sql(` in `Up` | The reminder check |

**The observed RED for the slice:** the guard's list is edited first (nine entries out). It then fails and names the nine files. The new test itself is green from the start, because the migrations are correct; the breaks above are its proof.

## 8. Size, order, risks

It fits in one slice: about 600 new lines, mostly the seed, against roughly 2,000 deleted. No production code changes.

1. `StoredSchema` into its own file. Behaviour-free, separate commit.
2. Oracle: the edited guard's list (RED), the reminder check, the new test. The breaks of section 7.
3. Remove the replaced tests. The ones that stay start from a migrated copy; `BlockedRuleSetMigrationTests` and `DeliveryMetricSnapshotDayKeyMigrationTests` get names without "Migration". `OldSchemaRows` stays, `PreviousShapeConnection` uses it.
4. The rule in the test-writing skill; M8 and M9, the corrected M6 and the list of lost checks in `feature-delta.md`.

S5 comes after S3, because it edits S3's guard, and after S4. nwdes allows five slices, so this is the last one.

| Risk | Answer |
|---|---|
| Both databases must store the same seed; types differ (lists, dates, yes/no) | `StoredSchema` already handles this for about 20 tables. Compare values as text in one form |
| The general rule is noisy: SQLite rebuilds tables | Only values are compared, not types or column order. If the list of changes on purpose passes about 25 lines, stop and simplify |
| Rule 4 fails on filler values (`[]` where an object is expected) | The seed names those columns |
| The comparison of test names between old and new suite (S2 command) reports the removed tests | Expected; the table in section 4 is the list to compare with |

## Only the maintainer can decide

1. **Accept what is lost** (end of section 4): going down, running twice, and settings that existed only between two stops.
2. **The oldest release whose upgrade is tested is 26.7.11.4.** Upgrades from older releases keep working as they do, untested, as today.
3. **Delete `DefaultSizeGuessMigrationTest` as well.** M9 names "the upgrade tests", but this one was not on the list of nine.
4. **The reminder check**: yes (recommended), or only the rule in the skill.
