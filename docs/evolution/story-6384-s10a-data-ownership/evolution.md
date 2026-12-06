# Story 6384 S10 A — every table has one owner, only the owner writes it, and no entity reaches into another context

Delivered 2026-12-06. ADO #6384 (S10, data ownership per context, logical only), feature A (design rows S10-1 to
S10-5). Workspace: `docs/feature/story-6384-s10-data-ownership/`. Feature B (S10-6 to S10-9) follows later, after
S13 feature B.

## What was delivered

Backend only, and behaviour-free: no API route, DTO, response, event or snapshot value changed, and there is no
migration. `NoPendingModelChangesTest` stays green and unmodified on SQLite and Postgres.

- **S1. The join tables are pinned.** `FeaturePortfolio` and `DeliveryFeature` are configured explicitly with
  `UsingEntity`, with the same names, keys, indexes and cascades as before. `ForecastFingerprint` loses its
  `Portfolio` navigation and refers to its Portfolio by id; the cascade stays.
- **S2. Every table has one owning context.** `Architecture/DataOwnership/TableOwnership.cs` lists each mapped table
  with its owner and aggregate. A completeness test names a table with no owner, a table claimed twice, an entry
  that names no table, and a module entity whose namespace disagrees with its owner. ADR-292 records the decision,
  and ARCHITECTURE.md §8 "Who owns each table" is the human view.
- **S3. Only the owner writes its tables.** An IL rule finds every write into another context's table: adds,
  updates, attaches and removes on a set or a repository, bulk `ExecuteUpdate` and `ExecuteDelete`, and property
  setters on loaded rows. Today's exceptions are listed by name in three lists, each compared both ways: 26 writes
  into another context's table, 6 Platform-lane writes and 38 writers not yet in a module.
- **S4. No entity navigates into another context's entity.** A model rule finds mapped, private and unmapped
  navigations that cross a context boundary. Today's 12 were listed as a baseline that may only shrink.
- **S5. A Team no longer reaches its Work Items.** `Team.WorkItems` is gone; `WorkItem.Team` keeps `TeamId` as its
  foreign key. The Team refresh logs the number of the Team's Work Items it holds through a new Work Items port,
  `ITrackedWorkItemCount`, with the adapter `TrackedWorkItemCount`. A characterisation test pinned that number on
  both refresh paths before the edit. The navigation baseline is now 11, and the kernel catalogue no longer counts
  Work Item as held by a Team.

## Key commits

- `0d290c803` S1: the join tables are pinned and ForecastFingerprint refers to its Portfolio by id.
- `29735cbad`, `227ef1a43` S2: the ownership catalogue; `a23e6258d` ADR-292 and ARCHITECTURE.md §8.
- `0d265ace1` … `dbb118329` S3: the owner-only-write rule; `6bb67bfef` its three lists.
- `dda968a42`, `769ad2505` S4: the navigation rule; `26955049c` its baseline.
- `d14256393` S5 characterisation oracle; `47a7c05a3` a Team no longer reaches its Work Items; `f4b04a6d7` the
  adapter test.
- `63b50d847` mutation results; `0b72d7c36` whole-candidate review accepted; `b124ed0b1` EXAMINE accepted, E1-E6 met.

## How the tests earn their place

Under the rule the maintainer added on 2026-12-06 (CLAUDE.md, "Every test earns its place"), every self-test row of
the three rules has a recorded deliberate break that makes it fail: `runs/craft.S3.json` and `runs/craft.S4.json`
carry each break as a command with exit 1, and the S5 oracle's breaks are in its acceptance. Two filters in the S3
rule and one row turned out to add nothing under that check: the filters were removed as dead code, and the row was
replaced by one that guards a branch nothing else did. Every new test runs in the fast lane: no web host and no
container.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because nothing a user sees or configures changed. |
| Screenshots | N/A, because no screen changed. |
| Demo data | N/A, because no stored shape or demo-visible behaviour changed. |
| Website assets | N/A, because no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no API route or DTO changed. |
| Context map, `ARCHITECTURE.md` | Done. ADR-270's ownership bullet now says owner-only writes and id-only references are enforced as ratchets (ADR-292); ARCHITECTURE.md §8 gains the two rules beside the ownership table; ADR-292 is marked *Accepted* in the index (`cca4705cc`). No context, edge or glossary term was added. |
| Usage-data event | N/A, because the feature is an internal structure rule with no user action to count. |
| Mutation | Done: S5 93.3 %, every mutant on a changed line killed; S1 to S4 N/A with reasons (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The S3 lists are larger than the design's estimate (26 against 7 writes into another context's table), because a
  setter on a loaded row counts as a write. They are a measured map of today, to shrink in later work; S10 feature B
  and the S08 follow-ups take the first entries off.
- The S2 review's note to place the ownership subsection after the small-tables bullet was not taken: a subsection
  cannot sit between the bullets of §8, so it follows them.
- The S3 and S4 rule supports each build their own made-up contexts and owner map. The candidate review named the
  overlap as foldable, and did not ask for it.
- R3's dev start needed the key ring kept in the project directory (`dev-keys/`): the dev database's credentials were
  written under that ring, not the one `Start-DevServer.ps1` defaults to in `~/.config`. Nothing was changed by the
  refused first start.
