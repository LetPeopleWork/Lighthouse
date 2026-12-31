# Bug 7031: items jump levels

## Maintainer decisions (2026-12-31)

- D1. An item above the Teams counts and lists only the items held by a unit on the level directly below it.
- D2. An item that no unit holds has no level, so it does not count under its parent. This replaces the part of law L2 of
  Epic 6455 feature D that counted such a child in Overall. A child in a unit the reader may not open still counts there.
- D3. No hint about the items left out. It would be new UI and is not part of this bug.
- D4. Rigor: `thorough` (Opus writes, Sonnet reviews).
- D5. Push to `main` without asking again once the gates, the review, the mutation run and EXAMINE are green.
- D6. Lighthouse no longer fetches parents from the tracker by their key, on any level. A parent is named from the items the
  units hold. If the level above is not modelled, or no unit there holds the parent, Lighthouse does not know it. The top level
  is no exception: who wants its parents adds a level. Known and accepted: an organisation with only Teams and Portfolios loses
  the names and links of the parents of its Features. Delivered as the second slice.
- D7. A parent that no unit holds is shown by its reference, as today for an unknown parent, but as a link. This holds
  wherever a parent is shown. The Parent column stays on the top level. The link comes from the item's own link: when that
  ends with the item's own reference, the parent's reference takes its place (Jira, Azure DevOps, and a CSV whose links are
  built that way). Otherwise the reference stays plain text. One function in the frontend, no connector and no new field.
  The maintainer checked that Azure DevOps opens an item of another project under the item's project address.
  Read as: every place that links a known parent (Feature list, items dialog, Refinement, the item list of a report). The list
  beside the Work Distribution chart is not one of them: it links no parent, known or not, and a click on its row opens the
  items. This reading is the agent's, reported to the maintainer.
- D8. Linear: the cheapest way. A Project no longer names its Initiative as parent, and the Initiative queries go. If somebody
  needs Initiatives, they become a level of their own later.

## Root cause

- `FeatureWorkReader.ChildrenOf` finds children by the parent reference alone. It never asks on which level a child sits.
  ADR-293 rule 7 and the public docs already say "one level below"; no code enforced it.
- Wrong items get in two ways. A child can be held by a unit on another level, which adds a row for that unit. A child can be
  held by no unit: `ParentFeatureRefresh` stores the parents of held items, with their own parent reference, and nothing
  takes them. Those count in Overall and have no row, so Overall and the rows disagree.
- `FeaturesController.GetFeatureWorkItems` falls back to the Work Items of the Teams when an item has no child items, on any
  level, so the details of an upper item can list Work Items that skip every level in between.

## Design

- `Feature` owns the rule: whether it is held by a unit on the level directly below a given level. `StructureRead.LevelAbove`
  answers which level that is, by position and never by number arithmetic, because a level id says nothing about its place.
- `IFeatureWorkReader.ChildrenOf` takes the `StructureRead` its callers already hold and answers only such children. The three
  callers (`UpperItemOutlooks`, `ItemSizes`, `FeaturesController`) cannot forget the rule, and no query is added per depth.
- A child can be held on two levels. It counts, but only its units on the level directly below are named as unit rows.
- Before the levels are built there is no level above the second one, so tests that place a unit on level 3 build the levels;
  the rule is not loosened for them.
- The details of an item above the items of the leaf units never fall back to Work Items. An item right above the Teams lists
  its Work Items.
- An item that is itself held by no unit has no level, so nothing can be said about the level below it: its details stay as
  they are today, child items first, then Work Items.
- Hexagonal: one read port gains a parameter; its adapter, two application services and one HTTP adapter change. No new
  port, table, migration or external call. Work Items already reads Organisation Setup through this contract.
- Context map: no new term, edge or event. Surface: unchanged. RBAC: unchanged. Usage data: N/A, a correction adds no
  feature to count. Loading and failure looks: unchanged, no new fetch.
- Clients: no field changes; only the numbers become right.
- Expensive tests in the area: none of the tests of this subject starts a host or a container.

## What a reader will notice

An item whose only children were skipped levels or in no unit now shows `-` and cannot be forecast. Size, dates, Active Work and
Deliveries of items above the Portfolios can change after the update. Past daily snapshots keep the old numbers.

## Design of the second slice

- `ParentFeatureRefresh` goes, with `IFeatureSource.GetParentFeaturesDetails`, `IIncrementalSource.SweepParentFeatures`, their
  implementations in the connectors and the parent half of `FeatureDownload`. Reading the parent reference of an item from
  its ordered sources stays as it is.
- `OrphanedFeatureCleanupService` deletes every item that no unit holds, also one that a held item names as parent. It already
  runs at start and after each refresh of an upper unit, so an existing installation is cleaned without a migration.
- Nothing sets `IsParentFeature` any more. Its column stays, because migrations only add; a held item that carries the old
  mark must report when it gets blocked like any other.
- No tracker request is added; every refresh of an upper unit sends fewer.
