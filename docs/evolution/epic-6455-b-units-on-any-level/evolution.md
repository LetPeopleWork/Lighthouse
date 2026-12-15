# Epic 6455, feature B: units on any level

Delivered 2026-12-15 (slices B1 to B5 of Epic 6455 "Levels, as many as needed", Stories 6851, 6841, 6852, 6842 and
6844, recorded in nwdes as S1 to S5), with the maintainer's review fixes R1 to R3. The whole-candidate review was first
rejected (`ad54fc909`), then accepted after the fix round (`505d3c292`). The EXAMINE rows E4 to E6 were waived as
observation gaps, and P1 was narrowed to add-on-top (`74321c8f3`).

## What was delivered

| Slice | Delivered | Main commits |
|---|---|---|
| S1 (B1 #6851) | A System Admin adds a named level; the structure holds any number of levels; the third level and higher need Premium; `LevelIntroduced` is published and Work Items and Forecasting clear what upper items no longer right above the Teams held. First built as "add above any level", then narrowed to add-on-top by R2 | `699843456`, `2d5835460`, `0e79aa638`, `f61c83ee5`, `071b43b39` |
| S2 (B2 #6841) | A unit on any level above the Teams: created, refreshed and opened like a Portfolio; the Overview has one table per level, highest first, each with its own Add | `44e91e4c0`, `097b463fc`, `10733ad65`, `b5e38b9e0`, `81ec26afc`, `00970aff8`, `ed7415e4e` |
| S3 (B3 #6852) | One completion outlook (Forecasting's published language) gives a Delivery its date; a Feature with no Work Items and no default size stops the date and is named | `7cb4c72d2`, `06a86572a`, `3cf5e2e78` |
| S4 (B4 #6842) | Items above the Teams show a date blended from the Teams' forecasts beneath them, a "Cannot forecast" tooltip that groups every reason in the organization's words, and progress over the items one level below ("-" when none) | `d653e284b`, `d6f5625af`, `839533e63`, `3c775bf34` |
| S5 (B5 #6844, narrowed by DL18) | An upper unit's page says how many of its items have no parent on the next level up, with Retry on failure | `dafc70098`, `d24a439c9`, `2c997b205` |
| R3 | The create and edit forms read the unit's own level, not level 2 | `158609e96`, `5d4f65f1a`, `8b9f75797` |
| R1 | A connection-mapping change narrows only the units of the edited level; the "After the upgrade" box is "Configuration issues" | `ccb6e2e13`, `90494c6fd` |
| R2 | One button adds a level on top; the Levels table lists the top level first; the API adds only on top (`below` is read and ignored) | `c07f86e95`, `d13ca1510`, `f5ab18ef0` |
| Final round | Leaf-unit and upper-unit renames, the candidate-review blockers, the Three Levels demo scenario, UI words of each level, the level's place sent as a plain number, tab openings counted on every upper level | `5b7ca55cd`, `129e6d7f8`, `a8409cc32`, `3b995dfec`, `c718201a1`, `33f5f1d28`, `40cf3d242`, `97435200f`, `35b867074`, `c912fa777`, `f925e4475`, `fa6a98e31`, `fae9ed420`, `89f386aba`, `3e4456e58`, `1db1c784c` |

Docs: `10fa8bc79`, `315b1c5c9` and the finalize commit.

Mutation: per slice in `results-6851.md`, `results-6841.md`, `results-6852.md`, `results-6842.md` and `results-6844.md`,
and the final run in `results-final.md`, all under `docs/feature/epic-6455-b-units-on-any-level/mutation/`.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done: `10fa8bc79` (Structure & terms, Connection mapping, concepts, forecasts above the Portfolios, unit pages, Overview, usage data), `315b1c5c9` (context map), and the finalize commit (usage data place as a number and tab openings on every upper level, the Three Levels demo scenario). |
| Screenshots | Deferred to the end of Epic 6455 (maintainer, 2026-12-15), including `structureandterms.png`. |
| Demo data | Done: the in-app *Three Levels* scenario (id 16, Premium; Programs on a third level, items called Objectives), `c912fa777`. Third levels on the real Jira and ADO demo boards wait until the boards get a type above Features (`5125e7903` reverted the board items; DL20 note in the feature delta). |
| Website assets | N/A, because the only changed asset, `structureandterms.png`, is deferred with the screenshots. |
| Clients (CLI, MCP) | N/A, because no route or field a client wraps changed shape: the DTOs only gained fields (outlook reasons, progress done and total, the count without a parent), the level add body takes names and ignores `below`, and units on level 3 and higher are reachable only through `/levels/{level}/units/{unit}`. Client support for those follows with clients D3 and Epic #6749. |
| Context map, `ARCHITECTURE.md` | Done in `315b1c5c9`: ADR-270 (Organisation set-up and Forecasting rows, `LevelIntroduced`, glossary rows Upper unit, Completion outlook, Item without a parent, Level and Removing and adding a level) and `ARCHITECTURE.md` §4 modules 3 and 4. |
| Usage-data event | Done: `LevelAdded` (36) and `LevelRemoved` (35) carry the level's place counted from the Teams as a plain whole number from 2 to 100 (`3e4456e58`), listed in `docs/settings/usagedata.md`. |
| Mutation | Done: backend 85.19 % across the 5 whole files of the final run, changed members 7 of 7 killed; frontend not run, because the final round changed only names there (`results-final.md`). |
| Release notes | N/A; written at /release. |
| Maintainer decisions | Audited against DL4 to DL27 and DD/DO. Departures first: **DL13** the usage-data route keys knew level 2 only: fixed test-first (`1db1c784c`). **DL14** partly done; the remaining renames are deferred by the maintainer (2026-12-15), timing open: `Feature.Portfolios` EF navigation (about 165 files and the model snapshot), `IFeatureListReader.FeaturesOfPortfolio` and `FeaturesOfTeam` (38 and 9 files), `IUnitReader.FindPortfolio` (56), `GetReadablePortfolioIdsAsync` (28), `PortfolioCountsByConnection` (5), `TEAM_LEVEL`; frontend `CreateTeamWizard`, `ModifyTeamSettings`, `EditTeam`, `TeamFeatureList`, `TeamMetricsView`, `PortfolioMetricsView`, `PortfolioFeatureWipQuickSetting`, `services/Api/PortfolioService.ts`; `Models/Portfolio.cs`; the test classes `LevelsControllerAddAnywhereTest` and `LevelAddAnywhereServiceTest`, pinned as approved oracle paths. **DL17** reason copy: the tooltip appends "Forecast unavailable until that team has data." to the team reason (`cannotForecast.ts:36`) while the item reasons follow the decision's wording: fixed test-first, the suffix is gone (`24832f17c`). **DL20** boards: narrowed by the maintainer (2026-12-15). Followed: DL12 (the shared `LevelNamesDialog`), DO5 (`3e4456e58`), DL15/R1, DL16/R2, R3, DL18, DL5, DL4/DL9, DD6, DD9, DD10, DD11, DD12, DD14, DD16, DD18. **DD27** (write-back) departed, reported to the maintainer (2026-12-15), accepted for this push with no fix (known gap, Epic #6349): nothing gates write-back on a unit's level, so a unit on level 3 or higher on a write-back connection writes back with the Portfolio mappings (`PortfolioUpdater.cs:146-151`, `ForecastUpdater.cs:335-346`, `WriteBackTriggerService.cs:81-125`); a small test-first fix is proposed. **DL10** (rights) followed (`RbacGuardAttribute.cs:94-125`, `RoleInScope.cs:26-29`, `EffectiveAccess.cs:120`); unchecked risk: scope ids are bare integers while the `Units` key is (level id, id); C2 replaces it. |

## Knowingly open

- `LicenseGuardAttribute.cs:62` and `:98` still tie the free-tier rule to `level == Portfolio`, so it matters only after a lapsed Premium licence (DL26 freeze, feature C).
- `TerminologyWords.HasRowsFor` still assumes the seeded structure rows.
- `useMetricsData.ts:530` has a cast that is always true.
- `UnitCountsPerLevelTest` has a weak row for the removal case.
- OpenAPI: `LevelAddRequest.below` stays in the committed document as an optional, nullable int with no description; the server reads and ignores it.
- `RenameLevelTest` takes 42.6 s, over the CI budget. Feature B did not change the test file (last changed by `2b2eb15ad`, feature A, 2026-12-12). Whether feature B's production changes made it slower is not measured.
- R1 root cause: whether `UnitTypeLossNotices` on the maintainer's dev database explains the three Portfolios that lost their types is the maintainer's check.
- CI flake `RoleBasedAccessControl.spec.ts:86` (run 49527169904): proposed as a Story tagged `ci`, waiting for the maintainer's yes.
- E2E `pnpm run lint`: 42 warnings and 1 info with the new `no-redundant-type-alias` plugin, registered in `f936f25ec` (2026-12-14, during feature B). Whether the flagged code is older than the plugin was not checked: no lint was run for this record.
- DD27: a unit on level 3 or higher writes back with the Portfolio mappings; accepted by the maintainer for this push (2026-12-15), no fix: a known gap, to be sorted out in Epic #6349.
- The deferred DL14 renames listed above (timing open).
- The wrap-up list of the feature delta (DD3 reminder Story for the old tables, the deprecated routes under Epic #6749, DD21 names left).
