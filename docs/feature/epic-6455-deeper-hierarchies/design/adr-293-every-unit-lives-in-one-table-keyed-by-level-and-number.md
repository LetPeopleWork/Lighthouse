# ADR-293: Every unit lives in one table, keyed by level and number

- **Status**: **Proposed** (draft; the table and key are the maintainer's decision of 2026-12-11)
- **Date**: 2026-12-11
- **Feature**: epic-6455-deeper-hierarchies
- **Revises**: ADR-273, ADR-275 (two unit tables; text level keys)

## Context

Teams and Portfolios have a table each, and both may have a unit number 3. An organization needs any number of levels.
Unit numbers are stored in foreign keys, roles, snapshots, reports, logs and links.

## Decision

1. One table `Units`, key (level id, unit id), both integers. Every reference carries the level id.
2. A level id is given once: Teams 1, today's Portfolios 2, then the next number. The position is separate.
3. Existing units keep their number. New ones take the next from one counter for all levels, so code that still passes
   a bare number stays right until it is touched.
4. One class, `Unit`. What belongs to one context (forecast settings, default size, refinement) is kept there, keyed by (level,
   unit). `Team` and `Portfolio` stay for a while as empty subclasses, told apart by a column that no code reads.
   A reference only a Team can have is checked to carry level id 1.
5. One EF migration with plain SQL moves the rows and the foreign keys. The old tables stay, unread and unwritten, and
   are dropped later.
6. This is an exception to expand-only migrations. Going back means restoring a backup. Every running copy must stop
   before the upgrade: a short outage, once, the only exception to zero-downtime upgrades.
7. An item's children are the items one level below that name it as parent.
8. Rules that depend on position ask one value, `LevelPosition`.

## Alternatives

- **Keep the Portfolios table and add a level.** Expand-only and smaller; rejected by the maintainer, because the
  code would keep two kinds of storage.
- **A start-up step in C#.** Runs after the code already reads; slower; hard to make whole.
- **Numbers counted per level.** (2, 8) and (3, 8) would both exist while about 220 files still pass a bare 8.
- **Write both tables for one release.** Rejected by the maintainer.

## Checked

`models/units_migration_probe.py` on SQLite: no reference changed in 500 random databases; 653 MB moved in 3.6 s; 8
writers got 400 different numbers. Counter start: SQLite forgets a sequence when EF rebuilds a table, so
role and snapshot tables are asked too. Not checked: Postgres, and EF's mapping.

## Consequences

- Positive: one shape for any number of levels.
- Negative: a short outage, and no way back without a backup.
- Negative: unit numbers have gaps.
