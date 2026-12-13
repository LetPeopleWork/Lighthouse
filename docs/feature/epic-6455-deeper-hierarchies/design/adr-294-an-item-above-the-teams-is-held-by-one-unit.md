# ADR-294: An item above the Teams is held by one unit

- **Status**: **Proposed** (draft)
- **Date**: 2026-12-11
- **Feature**: epic-6455-deeper-hierarchies

## Context

Two Portfolios may read the same Feature. Both refreshes write the one shared row, so it takes the settings of
whichever ran last. With more levels, the unit that holds an item also says which level it is on, so there must be one.

## Decision

1. An item names the one unit that holds it. That is written by one database update that succeeds only while it is empty,
   and never saved through a tracked entity.
2. The join table keeps every unit whose query returns the item. It grants nothing; it names the other unit and keeps the
   row alive when the holder is deleted.
3. Only the holder's refresh writes the item.
4. The holder gives it up when its refresh no longer finds it, or when it is deleted. Another unit takes it at its next refresh.
5. On upgrade the lowest unit number holds it.
6. Items with the same key on two connections are one item, as before.
7. When a unit loses items, Work Items publishes `ItemLeftUpperUnit`; Promises removes them from that unit's active
   Deliveries. Archived ones keep theirs.
8. Work Items of Teams are not covered. A Team refresh logs one warning with the number also read by another Team.

## Alternatives

- **Only the holder, no join table.** The other unit could not name the holder, and deleting the holder would delete the history.
- **Work it out on each read.** The lowest number would always win, so a holder would not keep its item.

## Checked

`models/item_ownership.qnt`: no violation in 20,000 random runs of 30 steps, nor in any run of up to 11 steps. Six wrong
rules are refuted. Not modelled: time, several items, an unreachable tracker. It assumes two replicas do not
insert the same new key at once, which is today's situation too.

## Consequences

- Positive: an item has one set of settings and is counted once.
- Negative: a unit may show fewer items after the upgrade. A second Linear Portfolio on one connection shows none;
  accepted, no filter is added.
