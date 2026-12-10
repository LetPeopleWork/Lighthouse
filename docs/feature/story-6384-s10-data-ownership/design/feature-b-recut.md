# Story 6384 S10, feature B: the re-cut (2026-12-10, HEAD ec226f303)

## Summary

1. Feature B becomes two features: B (four slices, standard rigor) and C (three slices, thorough rigor).
2. B moves two kinds of writes to their owner, and prepares the tests and the simple readers. C takes the connection off Teams and Portfolios.
3. The removal is bigger than the design assumed, and not where it looked. 129 places in 30 production files use the connection of a unit; the text search found 114 lines in 29.
4. Beside those, 97 production lines ask a unit for a setting that it may inherit from its connection (estimation, parent sources, size field and so on). They break too.
5. That second group is the real risk: today a unit without a loaded connection answers "no setting" without an error. The cut makes the compiler name every one of those readers.
6. In the tests, 265 files use the connection, but one helper covers most of it. A trial without a helper failed 2,375 of 15,094 tests; one hook in one place brought that to 16, in 3 files.
7. No stored data, foreign key or cascade changes. The model check on both databases passed in the trial without a migration.
8. One row of the design is wrong on a detail: deleting a Team needs no new reaction in Work Items, because the database already removes the rows before that reaction could run.
9. Reads go down: a Team refresh needs about 14 database reads for units and connections instead of about 40. Five places need a test that counts, or they would read the connection once per row.
10. For the maintainer: one agreed decision changes (who answers an inherited setting), and the count found one existing bug that a user can see (missing estimates on a Feature's child items). Feature B needs neither answer and can start.

## For the maintainer

**M1. An agreed decision changes (before feature C).**
ADR-241 says the Team or Portfolio itself answers an inherited setting, because its connection is always loaded with it.
Story 6384's decision says a unit knows its connection only by id. Both cannot hold.

| Option | Consequence |
|---|---|
| **a. A unit together with its connection answers (recommended)** | New small value, "Team on its connection" / "Portfolio on its connection". The unit keeps its own value and the choice "own or inherited". Connectors still do not know that defaults exist. ADR-241 rule 4 gets an amendment. |
| b. Keep the navigation, stop after feature B | No risk, nothing for a user changes. The two list entries stay until Epic 6349, which moves the defaults to another home anyway. |

Reason for a: Epic 6349 then changes one value instead of 97 readers, and a missing connection becomes a compile error instead of a silent "no setting". Option b is sound if you would rather spend the time on 6349.

**M2. An existing bug, visible to users (before slice C2).**
The list of a Feature's child items (`GET /features/{id}/workitems`) shows no estimate when the Team inherits its estimation field from the connection. The same items show their estimate in the Team's own metrics.
Confirmed by a run on unmodified production code. Cause: the items load their Team without the connection (`FeaturesController.cs:132`).
Recommended: fix it as its own small bug before C2. Otherwise C2 keeps today's answer on purpose.

**Not blocking, for the close of the Story:** ADR-291 gives S10 more references to turn into ids: `Portfolio.OwningTeam`, `WorkItem.Team`, `LeafCapacity.Team`, `Delivery.Portfolio`. No slice covers them, and six entries stay on the navigation list after C. Decide then whether they get a Story or stay.

## Slices

Rigor follows the maintainer's setting: pieces of S10-6 to S10-8 are standard, pieces of S10-9 are thorough.

| Id | What it delivers | Entry that leaves | Production files | Test files | Risk | Rigor |
|---|---|---|---|---|---|---|
| **Feature B** | | | | | | |
| B1 (S10-6) | The manual Feature order is written by Work Items | 2 writes (`FeatureRankingService`, `FeatureRankSeeder` into Feature), plus all 13 lines of the set-up boundary list | ~5 | ~6 | Low. The write must stay in one transaction, with the Postgres retry | standard |
| B2 (S10-7) | Work Items writes the demo's blocked history; deleting a Team leaves its Feature work to the database | 3 writes (2 demo handler, 1 `TeamRepository`) | ~5 | ~6 | Low | standard |
| B3 (S10-8) | Tests only: every test puts a unit on a connection through one helper | none | 0 | ~245, a scripted rename | Low. Large diff, no behaviour | standard |
| B4 (S10-8) | Inner code takes the connection as a parameter instead of reaching through the unit | none | ~24 | ~22 | Medium-low | standard |
| **Feature C** (after M1) | | | | | | |
| C1 (S10-9) | Connectors and the refresh take "unit on its connection" | none | ~17 | ~90, mostly a type swap | Medium. All five trackers | thorough |
| C2 (S10-9) | Inherited settings are answered by "unit on its connection"; the unit no longer answers them | none | ~16, plus callers | ~20 | **Highest.** A wrong answer is silent today | thorough |
| C3 (S10-9) | The navigation goes; entry points read the connection by id | 2 navigations (`Team.` and `Portfolio.WorkTrackingSystemConnection`) | ~22 | ~25, plus the helper | Medium. Read counts, and the untracked read below | thorough |

File numbers marked ~ are estimates from the measured lists; the measured numbers are in the next section.

### Order, and why nothing is half-moved

- B1 and B2 stand alone, in either order.
- B3 before B4 and C, so no test is edited twice.
- B4, C1, C2: the entry point (controller, updater) still takes the connection from the unit and hands it down. One source, the same loaded object, no extra read. Nothing reads by id yet.
- C1 before C2: in C1 the new value passes a settings question on to the unit, so there is one computation. In C2 that computation moves. At no time do two exist.
- C3 only swaps the source at the entry points. It must follow C2: a reader left on the unit would answer "no setting" unseen.

### What each slice must say

**B1.** As designed: the port sits in Work Items' Contracts, where set-up already asks for a refresh (`IUnitRefresh`). It covers both writers; the design named only the first. The adapter opens the transaction, reads the order, asks set-up for the new sequence and writes only the changed places. The seeder's "only where still empty" check stays inside the write. With both writers gone from the database, set-up's boundary list (13 lines) is empty.

**B2.** The design let Work Items react to `UnitDeleted`. That event exists in set-up's Contracts, but it goes out after the delete is saved; by then the cascade has removed the rows and the reaction would find none. So the explicit delete in `TeamRepository.Remove` simply goes. Tried: deletion, concurrent-delete and unit-lifecycle tests stay green on SQLite; Postgres was not run. The demo write needs a Work Items port and keeps its order (blocked spells before the snapshots).

**B3.** A C# extension property in the test project, used inside the initializer: `new Team { Name = "T", StoredOn = connection }`. Checked: it compiles and works for both unit types. Today it sets the navigation. In C3 it sets the id and remembers the connection, and a save hook on the test databases stores that connection first. The hook goes into the two shared harnesses and about 20 test files that build their own database.

**B4.** The readers that need only the connection, or only its id: write-back, delivery sources and rules, forecast filter, blocked rules, stage rules, connection health. Two become id-only: the "one CSV Team" licence check and the forecast's write-back lookup.

**C3, a trap.** Saving a connection compares what each unit fetches before and after. It reads units and connection **untracked** on purpose. `IConnectionReader.Find` is tracked and would hand back the edited connection both times, so no unit would be refreshed after an edit. C3 adds a "connection as stored" read to the port and a test for exactly this.

**Who may change the connection.** The Jira refresh adds missing predefined fields to the loaded connection and relies on the refresh's save. The connection handed to a refresh must therefore be the tracked one, from the same scope.

## Reads before and after

Measured on SQLite: `FindTeam`, `FindPortfolio`, `AllTeams` and `IConnectionReader.Find` cost 4 database reads each, the Portfolio catalogue reads 3. `Find` reads again every time: twice costs 8. Without the connection a unit read costs 1.
The rows below count unit and connection reads only, and are worked out from the call sites.

| Path | Before | After | Needs a counting test? |
|---|---|---|---|
| Team refresh working in N Portfolios | 36 + 4N | 13 + N, plus 4 per further connection if a Feature needs its default size | **Yes.** The Feature owner field is asked per Feature, inside a loop over Portfolios (`WorkItemService.cs:838`). At most one read per connection |
| Portfolio refresh | 36 | 13 | Same test shape, one case |
| Forecast round | 7 | 5 | **Yes.** One connection read per round |
| Save a Team's or Portfolio's settings | 12 | 10 with one hand-down, 18 if each step asks again | **Yes.** Never more than 12; a move to another connection reads two |
| Metrics page with estimates | 4 | 5 | **Yes.** `WorkItemEstimateDto.For` runs once per row |
| A Feature's child items, several Teams | 0 | 0, or one per connection once M2 is fixed | **Yes**, if M2 is fixed. Never per row |
| Team and Portfolio lists, most metrics, delivery pages | 3 to 4 per unit read | 1 | No |
| Delivery sources and their preview | 4 | 5 | No |
| Read one unit's settings | 4 | 5 | No |

## What was measured

Scratch copy of HEAD, nothing changed in the repository.

**Writes today (W1 to W3).** W1: `FeatureRankingService` (one UPDATE per moved Feature) and `FeatureRankSeeder`, which the design did not name. W2: `TeamRepository.Remove`. W3: `DemoBlockedHistoryBackfillHandler`, two tables. Five entries in all leave the list of 26.

**The connection, production: 129 uses in 30 files.** Counted by the compiler, so it includes 15 lines inside the unit classes that a text search for `.WorkTrackingSystemConnection` misses. Four of the 114 text hits are not the unit's (the secret rotation and three mapping lines) and stay.

| Reader | Uses | Needs | In a loop | How afterwards |
|---|---|---|---|---|
| Five connectors | 53 | Whole connection with secrets | Yes, per item | Handed in once per call (C1) |
| `WorkItemService`, `FetchFingerprint` | 9 | Whole, and the tracker type | Yes | Handed in by the updater (C1) |
| Team, Portfolio and base class | 15 | The connection's defaults and field names | Yes, per row or item | New value answers (C2) |
| `TeamUpdater`, `PortfolioUpdater`, `ForecastUpdater` | 10 | Whole; forecast: id, then the mappings | No | Entry point: by id (C3) |
| Write-back trigger | 2 | Write-back mappings | No | Parameter (B4) |
| Blocked, forecast-filter, delivery and stage rules | 6 | Additional fields | No | Parameter (B4) |
| Delivery sources, resolver, publishing | 8 | Whole | Publishing: per Delivery | Parameter, read once at the entry (B4) |
| Settings DTOs, setting refusals | 7 | Tracker type, fields | No | New value (C2), refusals by parameter (B4) |
| `TeamsController`, `PortfoliosController` | 7 | Tracker type; the CSV check: id | CSV check: per Team | By id (B4, C3) |
| Team and Portfolio repositories | 10 | The includes themselves | – | Removed (C3) |
| Demo loader | 2 | Assigns both connection and id | – | Id only (C3) |

Connector lines cover what a refresh reads tracked. Read without tracking: the Portfolio catalogue and forecast-round reads, and the two "stored on this connection" reads.

**Inherited settings: 97 production uses in 16 files**, 108 test uses in 16 files. Largest: `BaseMetricsService` 18, Azure DevOps connector 17, Jira connector 8, settings DTOs 14.

**How a new unit gets its foreign key.** No production path relies on EF to set it. Create Team and create Portfolio take the id from the request; the demo loader sets both. Tests do rely on it: they add a unit and let EF store the connection with it. `Update` on a loaded unit writes only the unit's row, so a save loses nothing.

**What the mapping must state.** For Team and for Portfolio: one connection, many units, no navigation on either side, foreign key `WorkTrackingSystemConnectionId`, delete cascades. Today all of that comes from EF's naming convention. With those two lines, the pending-changes check passed on both providers.

**The removal for real.** Deleting the property gives 134 production compile errors. Tests: **721 uses in 265 files** (538 assignments in 245 files is the text count).

| Test files | Count | Uses | Fixed by the helper? |
|---|---|---|---|
| Only arrange a unit on a connection | 159 | 349 | Yes, wholly |
| Also call or mock the tracker port | 67 | 170 | The arrange lines; the rest is C1's type swap |
| Test inherited settings, fingerprints or write-back | 15 | 118 | Partly; rewritten in B4 and C2 |
| Read the connection back from a unit | 24 | 84 | Partly; by hand in B4 and C3 |

**At run time** (all tests except the `Architecture` namespace and the live connectors, 15,094 tests): mapping by id only, repositories attaching the connection themselves.
- No helper: 2,375 fail in 291 fixtures, all but one a foreign-key error from a connection nobody stored.
- One save hook that stores the connection first: **16 fail**, in `ConnectionDefaultsUpgradeMigrationTests` (14), `UnitReadsByConnectionTest` and `PortfolioCatalogueReaderRelationalTest`. All three assert the old loading itself.
- The navigation rule then names exactly the two entries to delete.

This trial kept the property as unmapped, so it measures storing and loading. It does not prove the converted readers; that is what C1 to C3 test.

## Choices

| Choice | Recommended | Rejected, and why |
|---|---|---|
| How a connector gets the connection | One value, "unit on its connection" | Connector looks it up itself: 4 reads per port call and a context dependency. A second parameter everywhere: touches every inner method, and settings still need it |
| Test arrange | One extension property | Rewriting 245 files to store the connection by hand; or keeping an unmapped property on the unit, which the rule rightly forbids |
| Where the by-id read sits | At the entry points only | In the inner services: that is how the sister feature got its repeated reads, and it adds module edges |

No formal model: these are static dependencies and one rule (own value, else the default) that existing tests pin. There is no new concurrency or recovery step. Each slice's check is the list that shrinks, the unchanged behaviour tests, and the counting tests above.

Documents to change with the slices: ADR-292's and ADR-291's rows and `ARCHITECTURE.md` sections 4 and 8 (C3), ADR-241 and the "inherits from its connection" paragraph of `ARCHITECTURE.md` (C2).
