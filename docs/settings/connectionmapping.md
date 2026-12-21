---
title: Connection mapping
layout: home
parent: Organization
grand_parent: Settings
nav_order: 2
---

# Connection mapping
Found on **Settings → Organization → Connection mapping**. Only System Administrators open it.

A Work Tracking System names its item types in its own way: a Jira type `Story`, an Azure DevOps type `User Story`. Connection mapping decides, once for each connection, which of those types count on which level: as Work Items, as Features, or as the items of a level above. Every unit on the connection then ticks its types from the list of its own level. See [Structure & terms](terminology.html#levels) for the levels.

{: .note}
The words on this page follow your own words from [Structure & terms](terminology.html): Team, Portfolio, Work Item and Feature are the seeded defaults.

![Connection mapping](../assets/settings/connectionmapping.png)

## One sub-tab per connection
The tab has one sub-tab for each connection, named after the connection's name. Select a sub-tab to see its mapping.

Each level of your organization shows its types as chips, for example *Team level* with `User Story` and `Bug`, and *Portfolio level* with `Epic`. A third level, for example *Strategy level*, shows its own types the same way. The level is named after its unit. A type is meant to sit on one level of a connection.

A connection whose tracker uses no item types, such as Linear, has nothing to map. Its sub-tab says *Linear does not use types; nothing to map.*

## Only the levels a tracker can fill
Not every tracker can fill every level. A sub-tab lists only the levels its tracker can fill; the others do not show, and no hint says they are missing.

| Tracker | Levels it can fill |
|---|---|
| Jira, Azure DevOps, CSV | Every level |
| Linear | The first two levels (Teams and the level above) |
| ServiceNow | The first level (Teams) only |

A Jira connection shows every level of your organization, while a ServiceNow connection shows the Team level only. Types that a connection held on a level its tracker cannot fill are removed without a message. Adding a type through the API on such a level is refused with a *Level not filled by the connector* answer (status 409) that names the highest level the tracker fills. Adding a level to your organization is never blocked by this: see [Structure & terms](terminology.html#levels). When you create a unit on a level, only the connections that can fill it are offered; see [Work Tracking System](../portfolios/edit.html#work-tracking-system).

## Add a type
1. Select **+ Add type** on the level.
2. Enter the type as your tracker spells it.
3. Select **Add**.

The dialog says how many units of that level on this connection could read the type. None reads it until it is ticked in the unit's settings. A type already on the level, in any spelling of upper and lower case, cannot be added again.

## Remove a type
1. Select the remove icon on the chip.
2. The dialog names the units of that level that stop reading the type, or says that no unit reads it. It also says that to move the type to another level, the units must tick it again there.
3. Select **Remove**.

The removal covers exactly the units the dialog showed. A change to the types of one level narrows only the units of that level; units on other levels keep their types. A unit left with no type is not refreshed until you tick a type in its settings, and it shows in the *Configuration issues* box on [Structure & terms](terminology.html#configuration-issues). The units that stop reading a type are refreshed right away.

![Remove a type](../assets/settings/connectionmapping_remove.png)

## A type on two levels
A type listed on two levels of a connection shows a warning on its chips and a line below: *{type} is on both levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each Team's and Portfolio's query decides which {type} items it reads.* The line names the units of the levels that list the type. Lighthouse still accepts it.

## Copy mapping from another connection
If another connection of the same tracker kind exists, **Copy mapping from…** copies its mapping to this one. A Jira connection copies from another Jira connection only.

1. Select **Copy mapping from…** and pick the connection under *From*.
2. Read the preview: the types each level will hold, the types it removes, the units that stop reading a type, and the units left with no type.
3. Select **Copy mapping**.

The copy is all or nothing. If both mappings are already the same, the preview says *The mapping is already the same.* and *Copy mapping* is disabled.

![Copy mapping preview](../assets/settings/connectionmapping_copy.png)

## When the mapping changed meanwhile
Every change checks that the mapping is the one you saw. If somebody else changed it first, Lighthouse does not apply your change, the dialog says *Could not save. Try again.* (*Could not copy. Try again.* for a copy), and the tab reads the mapping again. A copy also counts as a change to the connection it copies from.
