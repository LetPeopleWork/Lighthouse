---
title: Connection mapping
layout: home
parent: Organization
grand_parent: Settings
nav_order: 2
---

# Connection mapping
Found on **Settings → Organization → Connection mapping**. Only System Administrators open it.

A **level** is one step of your organization: Teams work on Work Items on the first level, Portfolios hold Features on the second, and each further level groups the items of the level below. A **unit** is one Team, one Portfolio, or one of the units of a level above. See [Structure & terms](terminology.html#levels).

Connection mapping holds what the units of one connection share:

- which item types count on which level,
- the [additional fields](#additional-fields) Lighthouse reads through the connection,
- the [defaults](#defaults) of each level,
- the [write-back](#write-back) of the Teams and of the level right above them.

A Work Tracking System names its item types in its own way: a Jira type `Story`, an Azure DevOps type `User Story`. You decide here, once for each connection, which of those types count as Work Items, as Features, or as the items of a level above. Every unit on the connection then ticks its types from the list of its own level.

{: .note}
The words on this page follow your own words from [Structure & terms](terminology.html): Team, Portfolio, Work Item and Feature are the seeded defaults.

![Connection mapping](../assets/settings/connectionmapping.png)

## One sub-tab per connection
The tab has one sub-tab for each connection, named after the connection's name. Select a sub-tab to see its additional fields at the top and, below them, one box for each level with the level's types, its **Defaults** and, on the first two levels, its **Write-back**. Each of these is saved on its own; there is no save button for the whole page. A connection's page under **Settings → System → Connections** has a link to its sub-tab.

Each level of your organization shows its types as chips, for example *Team level* with `User Story` and `Bug`, and *Portfolio level* with `Epic`. A third level, for example *Strategy level*, shows its own types the same way. The level is named after its unit. A type is meant to sit on one level of a connection.

A connection whose tracker uses no item types, such as Linear, has nothing to map. Its sub-tab says *Linear does not use types; nothing to map.* and has no level boxes.

### What a new connection starts with
When you add a connection, the step **Item types per level** proposes types. You can change them there, or later on this tab.

| Tracker | Team level | Level above | Third level and higher |
|---|---|---|---|
| Jira | `Story`, `Bug` | `Epic` | Empty |
| Azure DevOps | `User Story`, `Bug` | `Feature` | Empty |
| ServiceNow | `Incident` | Not filled | Not filled |

Linear and CSV connections skip the step and start with no types.

## Additional fields
Additional Fields let you read or write custom fields of your work tracking system, for example a *Size Estimate* field, a field for the [Parent sources](../teams/edit.html#parent-sources), or a field that names the owner of a Feature. They are listed at the top of the sub-tab, under **Additional fields (all levels)**, because every level of the connection can use them.

![Additional fields of a connection](../assets/settings/connectionmapping_additionalfields.png)

Use **Add Field** to add one with a *Display Name* and a *Field Reference*, and the icons on a row to edit or delete it. Every change is saved on its own. See the details for [Jira](../concepts/worktrackingsystems/jira.html#additional-fields) and [Azure DevOps](../concepts/worktrackingsystems/azuredevops.html#additional-fields). Linear, ServiceNow and CSV connections do not take new fields here.

{: .note}
Without a [Premium license](../licensing/licensing.html#licensed-features), a connection takes one additional field. A connection that already holds more keeps them: you can edit and delete them, but not add another.

On a Jira connection the **Field Reference** may also name an issue link type, and on an Azure DevOps connection a relation type. A Portfolio then names that field as its Dependency Field to read its waits from that link or relation type. See [Jira](../concepts/worktrackingsystems/jira.html#naming-a-different-link-type) and [Azure DevOps](../concepts/worktrackingsystems/azuredevops.html#naming-a-different-relation-type). A Jira link type can also be one of the [Parent sources](../teams/edit.html#parent-sources). An Azure DevOps relation type cannot.

A new or changed field only has values once the units on the connection have been updated. When the connection is in use, saving the change asks how many of them to update. **Save and update** updates them now, **Save only** leaves them to their next scheduled update, and **Cancel** changes nothing. A change saved through the API updates them right away.

You cannot delete a field that a level default or a unit still uses. Nothing is saved, and the message names who uses it, for example:

> "Business Value" cannot be removed. It is the Teams' Parent sources default, and Payments uses it as its own. Nothing was saved.

Point the default and the units at another field first.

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
If another connection of the same tracker kind exists, **Copy mapping from…** copies its item types to this one. Additional fields, defaults and write-back are not copied. A Jira connection copies from another Jira connection only.

1. Select **Copy mapping from…** and pick the connection under *From*.
2. Read the preview: the types each level will hold, the types it removes, the units that stop reading a type, and the units left with no type.
3. Select **Copy mapping**.

The copy is all or nothing. If both mappings are already the same, the preview says *The mapping is already the same.* and *Copy mapping* is disabled.

![Copy mapping preview](../assets/settings/connectionmapping_copy.png)

## Defaults
Some settings point at additional fields and are usually the same for every unit of one level on one connection. Set them once, under **Defaults** in the level's box. A unit then *follows* the level's default, unless it *owns* its own choice.

Which settings a level lists depends on the level and the tracker:

| Connection type | Team level | Level right above the Teams | Third level and higher |
|---|---|---|---|
| Jira and Azure DevOps | Parent sources, Estimation | Parent sources, Estimation, Size Estimate, Feature Owner, Dependency | Parent sources, Estimation |
| CSV | Estimation | Estimation, Feature Owner | Estimation |
| Linear and ServiceNow | None | None | None |

A CSV file has no parent, dependency or size field to point at, so only the Feature Owner and the Estimation can come from a column.

Select **Edit** on a row, change the value and select **Save**. The Parent sources default is the same ordered list a unit holds: one to five sources, the first that yields a parent wins, and the tracker's own Parent is a row you can move or remove. See [Parent sources](../teams/edit.html#parent-sources). To clear it, leave only the tracker's own Parent in the list.

![Connection defaults with the Estimation editor open](../assets/settings/worktrackingsystems/connection-defaults.png)

### Following and owning
In a unit's settings, the first entry of each of these settings reads **Connection default (*field*)**, with *Set on the Jira connection* (or the Azure DevOps or CSV connection) underneath. While it is selected, the unit follows its level's default on this connection. Pick any other entry, **None** included, and the unit owns the setting and keeps it when the default changes. Picking the same field as the default does not make a unit follow again. Choose **Connection default** for that.

An Estimation default is followed as one piece: its field, its unit and, for categories, the categories in their order.

The Parent sources work differently: they offer **Override** and **Connection default**, and a list is followed whole, in its order. **Override** starts from a copy of the default.

A unit that owns a setting with a field of its current connection cannot move to a connection that lacks that field. Pick a field of the new connection, or choose **Connection default**, in the same save.

### Saving a changed default
Lighthouse asks before it saves:

- For Parent sources, Size Estimate, Feature Owner and Dependency it asks, for example, **Update the Teams that follow this default?**. **Save and update** saves and updates the units whose data the change affects now. **Save only** leaves them to their next scheduled update. **Cancel** keeps your edit on screen.
- For an Estimation it asks **Change the Estimation default?**, with **Cancel** and **Save**. Nothing is updated: the pages show the new estimation the next time they load.

The [log](logs.html#connection-default-changes) records each save.

## Write-back
{: .recommendation}
Write-back requires a [Premium license](../licensing/licensing.html#licensed-features).

Lighthouse can write flow metrics and Forecasts back into your work tracking system, so that people see them in Jira or Azure DevOps without opening Lighthouse. It writes whenever a Team or Portfolio refresh or a forecast completes.

Only two levels write back, and each has its own **Write-back** list in its box: the Team level, for the Work Items of the Teams, and the level right above it, for Features. Units on the third level and higher write nothing back. Write-back works with Jira and Azure DevOps connections; the other connections show no **Write-back**. A System Administrator sets it up.

![Write-back under the level above the Teams](../assets/settings/connectionmapping_writeback.png)

### Add a write-back
Add the [additional field](#additional-fields) that should receive the value first. Then select **Add write-back** in the level's box and fill in:

| Field | Meaning |
|---|---|
| **Target Field** | The additional field the value is written to. Each field can be used once per level. |
| **Sync Value** | What is written, see below. |
| **Value Type** | For the forecast values only: `Date` (for example `2026-03-15`) or `Text` (a date in a pattern of your own). |
| **Date Format** | Required for `Text`, for example `dd MMM yyyy`. |

Each add, edit and delete is saved at once. If it cannot be saved, the dialog stays open with what you typed.

| Sync Value | Written for | What is written |
|---|---|---|
| Work Item Age/Cycle Time | Teams and the level above | Age in days of each item in progress, or its Cycle Time once it is finished |
| SLE Risk | Teams | The chance each Work Item in progress has of missing the Team's SLE, as a whole number (`86`, not `86%`) |
| Feature Size | The level above the Teams | Number of child items of each Feature |
| Forecasted Completion (50th, 70th, 85th or 95th Percentile) | The level above the Teams | The forecast completion date of each Feature |
| Forecasted Start (50th, 70th, 85th or 95th Percentile) | The level above the Teams | The forecast start date of each Feature |

### About the Forecasted Start values

These write the day work on a feature is forecast to *begin* — the same date the [Forecasted Start](../portfolios/detail.html#forecasted-start) column shows.

- **A feature that has already started writes the day it actually started**, whichever percentile the write-back names. A date that has happened is not a forecast, so all four say the same thing about it.
- **A feature nothing can be said about gets no write at all** — the field is left exactly as it was. Writing anything there would fill it with today's date, in the same shape a real answer arrives in.

### Forecasts more than five years out

A percentile that Lighthouse shows as *More than 5 years* gets **no write at all**, for every forecast value above, completion and start alike: the field keeps whatever it held. A tracker field can only hold a date, and any date written there would be one nobody forecast. See [When a Forecast Reaches Beyond Five Years](../concepts/howlighthouseforecasts.html#when-a-forecast-reaches-beyond-five-years).

### About `SLE Risk`

It is written only for Teams: it is the chance that a Work Item in progress misses its Team's SLE.

Three things follow from how the number is worked out, and they are worth knowing before you write it back:

- **Only in-progress items get a value.** Finished items are never written to.
- **An item that gets no value gets no write at all** — the field is left exactly as it was, rather
  than cleared or set to zero. There is no way to write "no answer" into a tracker field, and
  clearing one you filter on would say something louder and less true than leaving it alone. In
  practice this covers a finished item and an item that has not started yet.
- **The evidence is the Team's configured history, read as of today**, not whatever date range you
  last had open in the browser — and the screens now read it the same way, so the field and the
  column agree. See [SLE Risk Column](../metrics/flow-metrics.html#sle-risk-column).

The value is refreshed on every Team update, so the field changes as an item ages. If your tracker
notifies on field changes, see [Notifications](#notifications) below.

{: .note}
Deleting the write-back stops future writes immediately. It does **not** clear values already written —
those stay in your work tracking system until you remove them yourself.

### Rights of the sign-in
A connection that signs in with OAuth can hold a sign-in that may only read. A level with a write-back then shows *Write-back needs more rights.* with **Sign in again**; the connection's card in the connections list shows the same. Until you sign in again, Lighthouse writes nothing for that connection. See [Jira](../concepts/worktrackingsystems/jira.html#write-back-rights) and [Azure DevOps](../concepts/worktrackingsystems/azuredevops.html#write-back-rights).

### Without Premium
Write-backs that are left over from a Premium time are not written. You can delete them, but not add or change one. Deleting them also frees the fields they use.

### Notifications

Lighthouse asks your work tracking system to keep quiet about the values it writes. A forecast Lighthouse
recalculated is not news anyone needs mailed, and without suppression a portfolio-wide refresh reaches
every watcher of every item it touches.

**Azure DevOps** suppresses notifications on every write, and needs no extra permission for it.

**Jira** only allows it if the account Lighthouse connects with has **Administer Jira** globally, or
**Administer Projects** on the project the work item lives in — and because that second one is granted
*per project*, the same connection can be silent in one project and noisy in another.

If the account does not have it, Lighthouse still writes the value — the write is never dropped — but the
watchers of that work item are emailed, and a warning naming the affected projects appears in the
[logs](logs.html#view-logs). See
[Quiet write-back on Jira](../concepts/worktrackingsystems/jira.html#quiet-data-sync-notifications) for how
to check whether your account has the permission and how to grant it.

{: .important}
Suppression covers **email notifications only**. Every write still appears in the work item's history,
still bumps its *Updated* timestamp, and still triggers webhooks and automation rules. If an automation
rule of yours reacts to field changes, it will react to Lighthouse's writes whether notifications are
suppressed or not.

## When somebody else changed it first
Every change checks that what you changed is still what is stored. If somebody else changed the connection first, Lighthouse does not apply your change:

- **Item types**: the dialog says *Could not save. Try again.* (*Could not copy. Try again.* for a copy) and the tab reads the mapping again. A copy also counts as a change to the connection it copies from.
- **Additional fields and write-back**: *Someone changed this meanwhile. Check the list and save again.* The list is read again, and the dialog keeps what you typed.
- **Defaults**: *Someone changed this meanwhile. Reload to see the current value.*
