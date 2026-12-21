# ADR-299: A shared setting's default is held per connection and level, and a unit follows it or owns its value

- **Status**: Proposed (DESIGN, 2026-12-21, AFK propose mode)
- **Feature**: epic-6349-shared-settings, Story #6923 (S1)
- **Extends**: ADR-241 (an inherited setting is the owner's own value plus a source). **Keys** its default by level
  instead of by kind (Teams, Portfolios).

## Context

Today a connection holds one default per kind: parent sources and estimation for its Teams; parent sources, estimation,
Dependency, Size Estimate and Feature Owner field for its Portfolios. Every unit above the Teams is a `Portfolio`
instance, so units on levels 3 and higher read the Portfolio defaults too. The maintainer moved the defaults to
Organization, Connection mapping, one block per level (M5, M25): every level offers Parent sources and Estimation; the
level right above the Teams also offers the three field defaults (M27). Units keep follow or own per setting (M8).

## Decision

1. One row per (connection, level id) in a new table `ConnectionLevelDefaults`, with one typed column per setting and a
   concurrency token. The connection carries the rows as an owned collection; only the level-defaults service and the
   upgrade seeder write them (owner: Organisation set-up).
2. Which setting a level offers is one domain rule, `SharedSettingCatalogue`, asked with the level's place
   (`LevelPosition`), never a level number. Tracker support stays a separate rule.
3. A unit that follows a setting reads its level's default; a setting its level does not offer reads as no value; an
   own value always wins.
4. The upgrade copies today's Team defaults to the leaf level and today's Portfolio defaults to every upper level that
   exists at the upgrade (the three field defaults only to the level right above the leaf). No unit is written. A level
   added later starts empty.
5. Expand-only: the kind columns stay and are written for the leaf level and the level right above it for one release,
   and the connection DTO keeps its `defaults` member for that release.

## Alternatives

- **A key/value row per (connection, level, setting).** Fewer migrations when settings are added; rejected: after M25 the
  set is fixed, and the Estimation bundle and the ordered parent list would need a second serialization and validation.
- **Typed columns on `ConnectionLevelMappings`.** One row fewer; rejected: that row exists only once item types are
  stored, and its token guards the type list, so a default edit would conflict with a type edit.
- **A SQL data migration.** Rejected: the place rule and the parent-list text are domain code; SQL would own them twice.

## Checked

`models/level_default_rekey.qnt` (Quint 0.33.1, simulator and Apalache): no unit switches follow/own; every setting a
unit holds and its level offers keeps its effective value. Refuted, as expected: the same over settings the level does
not offer (a level-3 unit following the Portfolio Dependency default). Not checked: EF/SQL behaviour, Postgres.

## Consequences

- Positive: levels 3 and higher get their own Parent sources and Estimation; the defaults sit where the mapping is.
- Negative: units on levels 3+ that followed the Portfolio Dependency, Size Estimate or Feature Owner default read none
  (levels 3+ are not released yet; see DQ1).
- Negative: a reminder Story drops the kind columns and the DTO shim one release later.
