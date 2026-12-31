# Bug 7032: small display errors around parents and levels, and a wrong Blocked since

Route: worked directly, size M. Tests first with their RED seen, one independent review of the whole change, mutation run, then a stop before
the push. Rigor `thorough`: Opus writes, Sonnet reviews.

## Maintainer decisions

- D1. An item with nothing below it says "No child Changes yet for this Goal. It counts as 0." in the words of its own level and of the level
  directly below.
- D2. Nothing is tied to a Team or a Portfolio. Levels are 1, 2, ... x, each with its own words for its unit and its items. The rule holds on
  every level, and level 2 is only one of them. A word such as Portfolio never stands in the text unless the level is named so.
- D3. Blocked since is the start of the block, as ADR-068 decided, not the day the item entered its state. It is corrected in this Bug, on every
  level, for the lists and for the stale marks.
- D4. An item that was already blocked when Lighthouse first saw it is blocked since that day, on every level, as level 1 does today. This changes
  the rule of ADR-068 and ADR-104 that such an item has no start.
- D5. Reports offer the Blocked since column on every level, and a new Daily report starts with it there too. Saved reports stay as they are.
- D6. The help text of the stale items says that a blocked item is stale once it has been blocked for the blocked staleness threshold. Until now
  it said that blocked items are left out.

## What follows from them

- The hint about the default size stays only where the level has that setting: the level right above the units that do the work. It names that
  level's unit and items.
- "Marked as done but still has remaining ..." and the default-size warning use the words of the same two levels.
- The level of an item is the level of the unit that holds it, also when queries of units on other levels return it too.
- The date can be later than the true start, never earlier. It is never the day the item entered its state.

## The five points

1. The warnings on an item above level 2 speak of Work Items and of a setting its level does not have.
2. "1 Features have no parent on the next level up."
3. A known parent without an address is a link that leads nowhere. It becomes plain text with its name.
4. The metrics report leaves the parent cell empty. It says No Parent.
5. Blocked since shows the day the item entered its state, and the stale rule counts from there.
