---
title: Create/Edit Portfolios
layout: home
parent: Portfolios
nav_order: 2
---

Whether you want to create a new portfolio or edit an existing one, you can use this page to specify all the details that make up your portfolio.

- TOC
{:toc}

# Validation and Save
Lighthouse validates your settings against your work tracking system — it runs a query and makes sure it executes and selects the work you meant. The validation checks the following things:

- The connection to the work tracking system is valid (the connection settings are ok)
- The query can be executed (the query is having a correct syntax)
- The query returns at least one feature

**When you create a portfolio**, validation is a gate: you *Validate* first, and only a portfolio that passes can be created.

**When you edit an existing portfolio**, there is no Save button — every valid change is saved automatically, and the *All changes saved* indicator tells you it was persisted. Lighthouse then validates the saved settings in the background and shows a warning if they don't hold up, for example if a Work Item Type is misspelled and now matches nothing. Your edit is still saved; the warning tells you it won't bring in the work you expect. Correct the setting and the warning disappears.

# General Configuration
The general information contains the name of your portfolio. This can be anything that helps you identify it, for example the name of a specific release, customer project, or iteration you want to track.

## Work Tracking System
In order for Lighthouse to get the data it needs for forecasting, it needs to connect to your Work Tracking System. Work Tracking Systems are stored in the Lighthouse Settings and can be reused across Teams and Portfolios.

When you create a Team or a Portfolio, you choose one of the existing connections. A System Administrator adds connections under [Settings → System → Connections](../settings/worktrackingsystems.html).

The list offers only the connections that can fill the level of the unit you create or edit: a ServiceNow connection fills the Team level only, a Linear connection the first two levels, and Jira, Azure DevOps and CSV connections every level. See [Only the levels a tracker can fill](../settings/connectionmapping.html#only-the-levels-a-tracker-can-fill). If no connection can fill the level, the form says so, for example *No connection can fill the Strategy level. Of your trackers, ServiceNow fills only the Team level and Linear up to the Portfolio level. Add a Jira, Azure DevOps or CSV connection under Settings > Connections.* If the list of connections cannot be loaded, the form says *Could not load the connections. Reload the page to try again.* instead of showing an empty list. The server refuses a connection that cannot fill the level, too.

![Connections offered when you create a unit on a third level](../assets/features/unit_wizard_connections.png)

Each connection has a specific name and a type. Depending on the type, different configuration options have to be specified. Check the detailed pages on [Jira](../../concepts/worktrackingsystems/jira.html#work-tracking-system-connection), [Azure DevOps](../../concepts/worktrackingsystems/azuredevops.html#work-tracking-system-connection) or [Csv](../../concepts/worktrackingsystems/csv.html) for details.

## Work Item Query
The Work Item Query is the query that is executed against your [Work Tracking System](../../concepts/concepts.html#work-tracking-system) to get the features relevant for the portfolio. The specific syntax depends on the Work Tracking System you are using.

See the [Jira](../../concepts/worktrackingsystems/jira.html#projects) and [Azure DevOps](../../concepts/worktrackingsystems/azuredevops.html#portfolios) specific pages for details on the query.

If you chose a file-based Work Tracking system (like CSV), you will see an upload dialog instead of a query, which will allow you to upload the datasource.

## Large Portfolios
A Portfolio that holds more than **100 Features** gets slower: its pages take longer to open and its forecasts take longer to run. When you open the settings of such a Portfolio, an information note at the top says so:

*This Portfolio holds 238 Features (as of its last update). Above 100, its pages and forecasts get slower. If you don't plan with all of them, narrow the query.*

- The number is what the Portfolio held after its last update, not what the [Work Item Query](#work-item-query) would return right now. Change the query and the number follows after the next update.
- Exactly 100 is not noted. A Portfolio that was never updated shows no note.
- If Lighthouse could not check the size, the note says *Couldn't check this Portfolio's size.* instead. That is not a sign the Portfolio is small, only that the check did not come back. Reload the page to try again.
- The note does not stop you from saving, and nothing is limited. It only tells you what the size costs.

Every successful update of a Portfolio over 100 Features also writes one warning to the log: *Portfolio 'Northwind Platform' (3) holds 238 Features after its update, more than 100. Its pages and forecasts get slower; narrowing its query keeps them fast.* Because it is a warning, it also shows under [Recent problems](../settings/taskmanager.html#recent-problems) in the Task Manager, one entry per update, so a large Portfolio updated often can fill that list. Raising the log level to *Error* hides it.

{: .recommendation}
If you do not plan with every one of those Features, narrow the query, for example to the current quarter or to the Teams that matter. A smaller Portfolio opens faster and forecasts sooner.

<a id="cut-off-days"></a>

## Closed Items Cutoff
The *Closed Items Cutoff (days)* setting controls how far back in time Lighthouse will look when fetching features. Features that were closed *before* this date will be ignored. This helps to speed up the update and forecast process.

- Portfolio default: **365 days**
- Pick a value (in days) that makes sense for your portfolio — longer windows smooth variability, shorter windows emphasise recent behaviour.

{: .note}
This only applies to items that are considered done. If you have old items in your backlog, they will still appear. 

# Work Item Types
Independent of the [Work Item Query](#work-item-query), Lighthouse needs to know which item types your Features have. Thus you can define the item types that should be taken into account for this specific portfolio.

{: .recommendation}
Common examples for item types on portfolio level are "Epic" in Jira and Azure DevOps, and additionally "Feature" for Azure DevOps.

![Types as checkboxes](../assets/features/portfolio_types_checkboxes.png)

You tick the types from a list. You do not type them and there is no *Add* button. The list is headed *From the Portfolio level on this connection*: the types the connection's [Connection mapping](../settings/connectionmapping.html) holds for Portfolios. A type that is also on the Team level shows a warning icon.

{: .note}
While you can tick multiple types, usually it makes sense to focus on a single one. Either use "Epics" or "Features" of your tracker, but do not mix them up.

### The types a connection lists for its Portfolios
Each Work Tracking System connection keeps one list of the item types its Portfolios read. When you upgrade, the list holds every type the Portfolios of that connection read before, so no Portfolio reads anything different.

A type that is not on the list is refused: Lighthouse does not save it. This applies to everyone, System Administrators included, and to changes made through the API.

A System Administrator adds a missing type on [Connection mapping](../settings/connectionmapping.html).

### When a type is not mapped
- When *Load from board* finds a type the connection does not map, the type stays unticked and a line says *{type} is not mapped on this connection. A System Admin can add it in Organization.*
- When you change the connection, ticked types the new connection does not map are unticked, and a line says *{type} is not mapped on this connection, so it was unticked. A System Admin can add it in Organization.*

While the list loads, the field shows your current types with a spinner. If the list cannot be loaded, it says *Could not load the types. Your selection is kept.*

A Portfolio with no type ticked shows *Pick at least one type.* and cannot be saved or created. A Jira, Azure DevOps or CSV Portfolio that reads no item types is not updated, neither on schedule nor when you start an update, and keeps the Features it has. Tick at least one type and update it again.

# States
In order for Lighthouse to judge whether an item is *done*, *in progress*, or not even started, you must specify which *states* map to which *category*.

| State Category | Description |
|-------|-------------|
| To Do | Items that are in this state are discovered as *pending* for this team. It is important to have all those states mapped as so Lighthouse can discover pending work for features in a portfolio. |
| Doing | Items that are in this state are actively being worked on. Lighthouse will mark features as *In Progress* based on these states. |
| Done | Items that are done contribute to the Throughput. Based on this value forecasts are made. |

You don't have to add every state to one of the categories. For example you might have a *Removed* or *Canceled* state, which is not mapping to any of the categories. You don't have to specify it, then the item will not be existing for Lighthouse (only items that are in any of the mentioned states are discovered by Lighthouse).

{: .recommendation}
For Azure DevOps, the common states are: *New* or *Backlog* (To Do), *Active*, *Resolved*, *Comitted* (Doing), and *Closed* or *Done* (Done).  
For Jira, the common states are: *To Do* (To Do), *In Progress* (Doing), *Done* (Done).

{: .important}
While Azure DevOps can handle if you specify states that don't exist, Jira will not execute a query with a state that is not in its system. That means for Jira you have make sure everything you mention does exist exactly as specified, as otherwise the [Validation](#validation-and-save) will fail.

## State Mappings
State Mappings group several of your Doing states under one name. The group shows as one chip in your Doing list and in the charts, while Lighthouse still reads each of its states from your tracker.

This gives you a two-step setup:
1. Add your tracker's states to **Doing**, as usual.
2. Define a mapping in the **State Mappings** section and pick the Doing states it groups.

The Doing list keeps your tracker's states. A mapping only changes how they are shown: the chip carries a group icon, and its tooltip names the states it groups. A mapping chip has no cross; delete the mapping under **State Mappings** to see its states separately again. Dragging the chip moves all its states together.

### Examples
- Single-state rename: map `Active` to `Implementation`.
- Multi-state grouping: map `In Progress`, `Code Review`, and `QA Review` to `Implementation`.
- Grouping under the name of one of its own states: map `In Arbeit` and `In Progress` to `In Arbeit`, for a workflow that has the same state in two languages. The mapping may reuse the name because it groups that state.

After mapping, Lighthouse shows the mapped name in its charts and Work Item lists. In the API, the `toDoStates`, `doingStates` and `doneStates` lists hold your tracker's states, and `toDoDisplayStates`, `doingDisplayStates` and `doneDisplayStates` show the lists the way the settings page and the charts do.

### Validation Rules
- Mapping names must be unique.
- A mapping must contain at least one source state.
- A source state can only exist in one mapping.
- A mapping's states must all sit in one category. A mapping that groups a To Do state and a Doing state is refused, and the message names both states.
- A mapping name must not be the name of a state it does not group: not a state in To Do, Doing or Done, and not a source state of another mapping. Lighthouse would read that name as the mapping, so the state of the same name would stop being counted. The editor names the clash and pauses saving until you rename the mapping, or (for a Doing state) add that state to it.

### Notes
- Existing configurations without mappings continue to work unchanged.
- Cloning a portfolio copies State Mappings together with the other portfolio settings.
- Updating mappings is treated as a work-item-related change and triggers refresh/invalidation behavior.

# Tags
Tags allow you to add any kind of additional information that may be helpful for you to identify this portfolio. This may be a specific customer, a department, business unit, or tribe, or anything else that somehow might be useful. You can add as many tags as you want. Existing tags will be shown as proposal.

Tags are checked when you use the search functionality.

# Default Feature Size
Not every Feature will be broken down already. This is great, because it might not be worth the effort. However, when we run a forecast, we need to know the approximate size.
Lighthouse offers a functionality to define a *Default Feature Size* that is applied to Features that don't have any child Work Items yet. It applies only while [default Feature sizing](#switching-default-feature-sizing-on-and-off) is switched on, which a new Portfolio is not unless its connection names a Size Estimate Field.

The default feature size can be defined either as a [fixed number](#default-feature-size), using [historical data](#historical-feature-size), or using an [estimate](#estimated-size).

Lighthouse will determine the size in this order:
1. Number of Child Items read from your Work Tracking System
2. Estimation of Size per Feature
3. Default/Historical Feature Size

If no child items are defined, it will fall back to the estimation. If no field is defined, or the field is defined but no estimate is found for a feature, it will fall back to the default or historical value (depending on your configuration).

## Switching default Feature sizing on and off
Some teams would rather see a Feature as empty than give it a size nobody counted. The switch **Infer a size for Features without child Work Items** sits at the top of this group.

![The default Feature sizing switch](../assets/features/portfolio_default_sizing.png)

- A **new** Portfolio starts with the switch **off**.
- If its connection names a **Size Estimate Field** for Portfolios when you create it, the new Portfolio starts with the switch **on**, so its Features read the size the field holds.
- A cloned Portfolio keeps the setting of the Portfolio it copies.
- A Portfolio that existed before keeps its setting. Nothing changes for it when you upgrade.

While the switch is off:
- A Feature without child Work Items counts as **0**. No Team carries remaining work for it, and every forecast that contains it, its own and a Delivery's, counts it as 0.
- The State Override no longer applies. A Feature in one of those states keeps its real child Work Items.
- The Default Feature Size, the historical percentile, the Size Estimate Field and the override states are greyed out. Lighthouse keeps their values, and they apply again as soon as you switch sizing back on.
- In the Feature list and on the Delivery timeline, such a Feature shows **0 of 0**, and its warning reads *No child Work Items yet*.

Features that are done, and Features that already have child Work Items, are counted exactly as before. The change applies on the next refresh of the Portfolio.

## Default Feature Size
The easiest way is to define a fix number, for example 10 items. You can base this number on your historical data or just go with your gut.

## Historical Feature Size
Instead of a default size, you can also chose to let Lighthouse calculate your historical feature size. If you do so, you have to define a percentile and a time range.

The percentile is a number between 50 and 100. If you chose for example 80, it means that it uses the size that 80% of your Features had. If you go for 50, it uses the size that at least 50% of your features had.
The features that are used for this calculation are based on the closed features within the specified time range. So this will be a sliding window, that adjusts over time.

## Estimated Size
On top of the default size, which will be similar for any feature, you can also specify a field that would include an estimate. This allows you to use the default size for features you have not looked at at all, while providing more details for some things that you may have started to refine, but have no child items yet.

{: .note}
The Size Estimate Field is configured by selecting an Additional Field that has been defined on your Work Tracking System connection. Go to **Settings → Organization → Connection mapping** to define Additional Fields, then return here to select the appropriate field.

If the field is empty or 0 for a feature, it will fall back to the default/historical feature size.

The Size Estimate Field can also follow the connection's default. Its first entry reads **Connection default (*field*)**, and it is offered on Jira and Azure DevOps connections. Pick another entry, **None** included, to set the Portfolio's own field.

## State Override
Sometimes we may have child items already, but we are in the process of still refining. So instead of using the 3 child items that are already there, we may still want to use the estimate (which may say 12 for a feature) for some time.
In order to achieve this, you can define which states should ignore the real child items. For those states, the estimate or default size will be used **unless the actual child item count exceeds it**.

Concretely, Lighthouse applies the following logic for features in a state override:

- If the actual child item count is **greater than** the default/estimated size, the actual count is used. This prevents larger-than-expected features from being underestimated.
- If the actual child item count is **less than or equal to** the default/estimated size, the real child items are ignored and the estimate or default size is used instead.

**Example:** Your default feature size is 7. A feature in "Analysis in Progress" already has 11 child stories. Because 11 > 7, Lighthouse uses 11 — not 7 — to ensure the forecast reflects the real scope discovered so far.

## Visual Indication
In the [Portfolio Detail](./detail.html) and [Team Detail](../teams/detail.html) pages you will see a visual indication for every item that is using the default/estimated size.
That helps you identifying where you have pending work to refine the features.

# Ownership Settings
Lighthouse will forecast the portion of work for each team individually. If we have child items, they belong to a team and it's clear how this is done.
However, if we use the default size, this does not work like that (as the work does not yet exist). In order to forecast, Lighthouse will assume that the work will be evenly split between all involved teams.

{: .note}
If your portfolio is only having one involved team, these settings can safely be ignored, as nothing will effectively change. Only if there are two or more teams this may be relevant.

Usually a split between all involved teams equally will not reflect your reality. So what you can do is to specify more details.

## Owning Team
You can pick the *Owning Team* from all teams that are involved in the portfolio. The owning team will get *all* the default work assigned to them, instead of it being distributed among the teams.
This makes sense if you have one team that is driving most topics, while some other team(s) are involved occasionally only.

If defined, the owning team will be used unless a [Feature Owner](#feature-owner-field) is defined.

## Feature Owner field
You can specify a Feature Owner field that contains information about a team that owns a Feature.

{: .note}
The Feature Owner Field is configured by selecting an Additional Field that has been defined on your Work Tracking System connection. Go to **Settings → Organization → Connection mapping** to define Additional Fields, then return here to select the appropriate field.

If defined, Lighthouse will get the data in this field for every feature. It will then check if the name of any team is included in the data (so it does not need to **match**, it just needs to be **contained**).

{: .note}
This means you may have to specify your teams exactly as you do it in your work tracking system.

Lighthouse will use the **Feature Owner** to assign the work to a specific team. If not defined, it will fall back to the **Owning Team** of this portfolio. If this is neither defined, it will distribute the work across all the teams.

The Feature Owner Field can also follow the connection's default. Its first entry reads **Connection default (*field*)**, and it is offered on Jira, Azure DevOps and CSV connections. Pick another entry, **None** included, to set the Portfolio's own field.

# Flow Metrics Configuration
Under this section, you'll find all configuration options related to Flow Metrics.

## System WIP Limit
If you want to work with WIP limits, Lighthouse allows you to specify one for the overall system you are working in. This configuration has **no** impact on any forecasting, but it will show up in your metrics section and helps you identify if you are above or below your limit. If set, the limit will show up:
- In the header of a team
- In the Work In Progress Widget as a *Goal*
- In the WIP Run Chart as a horizontal line

Lighthouse is not allowing you to set state specific limits, it will check everything that is in progress, independent of the states (but based on your [state configuration](#states)).

{: .note}
A WIP limit is not just a maximum you should not exceed. It is what we think is our optimum capacity. Meaning that, while we should not exceed it, we should also not be below it, as this means, we're not running at our optimum. While we should take natural variability into account, we should aim to be **at** the limit we set, and neither below nor above.


## Service Level Expectation
You can enable a Service Level Expectation (SLE) for your teams. If you do, you must define a *probability* and a range in days. You can use this for forecast single item delivery and to communicate with your stakeholders, as well as to inspect your delivery performance.

If you enable the SLE, you will get additional information in the [Metrics View](../metrics/metrics.html).

## Blocked Items
Enable **Configure Blocked Items** to define what "blocked" means for your process. Lighthouse uses a **rule builder** ("Mark work items as blocked where…") — the same rule engine used elsewhere in the product. Add one or more conditions on a field (for example a tag/label, a state, or any other work item field), pick an operator and a value, and combine them with **and** / **or**. An item counts as blocked when the rule matches.

{: .important}
We do not recommend identifying blocked work by *state* alone. Tags/labels work better from a Flow perspective. [More Details here](https://www.prokanban.org/blog/whats-wrong-with-having-a-blocked-column).

### Blocked Staleness Threshold
Optionally enable **Set Blocked Items Staleness Threshold** and set a number of days. This calibrates the [Blocked Over Time](../metrics/flow-metrics.html#blocked-over-time) status indicator: it turns amber once the oldest blocked item ages past 75% of the threshold and red once it reaches the threshold. Without a threshold configured, that widget prompts you to set one. It also decides when a blocked Work Item counts as [stale](../metrics/flow-overview.html#what-counts-as-stale): once it has been blocked for at least this many days.

## Process Behaviour Chart Baseline
Lighthouse can show **Process Behaviour Charts (PBC)** in the Metrics view. To enable them, configure a **baseline start** and **baseline end** date.

{: .important}
If no baseline is set, Lighthouse will **not** show Process Behaviour Charts.

The baseline is used as the reference period to calculate the average and natural process limits and to highlight special-cause signals.

See [Process Behaviour Charts](../metrics/predictability.html#process-behaviour-charts) for examples and screenshots.

## Wait States
As with teams, you can mark which *Doing* states represent waiting rather than active work to drive the **Flow Efficiency** metric at portfolio level. The setup is identical — see [Wait States](../teams/edit.html#wait-states) on the team configuration page for details.

## Cycle Times (Premium)
As with teams, you can define **named cycle times** — additional start→end measurements over the portfolio workflow — that then appear as choices on the Cycle Time Scatterplot and the Cumulative Time per State chart. The setup is identical — see [Cycle Times](../teams/edit.html#cycle-times-premium) on the team configuration page for details.

# Estimation
Chose an additional field that represents the estimation (if you have any). Additionally you can define the *unit*, for example Story Points, Ideal Days, T-Shirt Size, or whatever you use. If an estimation is configured, an additional chart will be rendered, that compares the Estimates with the Cycle Time.

The assumption is that your estimate is numerical. However, if you have categorical values (like *T-Shirt Sizes*), you can specify the categories and drag them in order from lowest to highest.

### Connection default

On Jira, Azure DevOps and CSV connections the Estimation can follow the connection's Estimation default. The first entry reads **Connection default (*field*, *unit*)**, with the unit only when the default has one, for example `Connection default (Story Points, Points)`. Following takes the whole estimation with it: the field, the unit, and the categories when the values are categories. Pick another entry, **None** included, to set the Portfolio's own.

A change to the connection's Estimation default does not update the Portfolio. Its pages show the new estimation the next time they load.

# Advanced Configuration
There are a few options that are optional. This means that they have an impact, but you can save a portfolio without bothering.

<a id="parent-override-field"></a>

## Parent sources
Lighthouse uses the parent-child relationships of your work tracking system to decide what each Feature hangs under, which is what the [Parent](detail.html#parent) column shows. If your hierarchy sits somewhere else, or in more than one place, list those places here.

**Parent sources** is an ordered list of one to five sources. For each Feature, Lighthouse reads the list from the top, and the first source that yields a parent wins. The sources below it are ignored for that Feature.

A source is one of two things:

- **The tracker's own Parent**, the parent the tracker itself records, shown as *Parent (default)*. A list you have not changed holds this one row.
- **An Additional Field** of the connection. On Jira it may [name an issue link type](#naming-an-issue-link-type-on-a-jira-connection) instead of a field.

The tracker's own Parent is a row like any other: you can move it or remove it. It is read only when it is in the list, and only at its place in the order. Without it, Features that no other source places get no parent, and the page warns you of that below the list.

For example, with this list:

1. `Is caused by`, an Additional Field naming a Jira link type
2. `Program Ref`, an Additional Field holding a key
3. *Parent (default)*

![Parent sources](../assets/features/parent_sources.png)

A Feature with an *is caused by* link hangs under the issue at the other end. One without such a link but with a value in `Program Ref` hangs under that value. One with neither hangs under its Jira parent. One with none of the three has no parent.

What counts as yielding a parent depends on the source:

- **A field** yields a parent when it holds a value. Lighthouse takes the value as it stands, even if it names nothing Lighthouse holds, and reads no further.
- **The tracker's own Parent** yields a parent when the Feature has one.
- **A Jira link type** yields a parent when it has a link. Unlike on a Team, the issue at the other end does not have to be a Feature, because a Feature's parent is not itself one of your Features — see [below](#when-a-features-links-name-more-than-one-issue).
- **A source Lighthouse cannot read** yields nothing, so the next source is read and [Refresh History](../settings/refreshhistory.html) says so. That is a reference matching no field and no link type or, on Azure DevOps, a relation type.

Use **Add a source** to add the tracker's own Parent or an Additional Field not yet in the list, and the arrows on each row to change the order. A list holds at most five sources and names each of them once. The only remaining row cannot be removed, because a list needs at least one source.

{: .note}
Go to **Settings → Organization → Connection mapping** to define Additional Fields, then return here to add them to the list.

A changed list costs one full update, see [Faster Updates](../settings/refresh.html#faster-updates).

### Connection default

When the connection holds Parent sources for Portfolios, you choose where the list comes from:

- **Connection default: *Is caused by, then Parent (default)*** names the default. Leave it selected and the Portfolio follows the connection, so a change to the default changes this Portfolio too. The rows and **Add a source** stay hidden while it follows. If the default leaves out the tracker's own Parent, the warning about it still shows.
- **Override** gives the Portfolio its own list, starting from a copy of the default. The Portfolio keeps its list when the connection's default changes.

A Portfolio that follows a connection with no default reads the tracker's own Parent.

See [Defaults](../settings/connectionmapping.html#defaults) for what Lighthouse asks when the default changes.

### Which work tracking systems read this setting

| Work Tracking System | Parent sources |
|---|---|
| **Jira** | **Read.** A source may be Jira's own Parent, a field, or an issue link type — see [below](#naming-an-issue-link-type-on-a-jira-connection). On Jira Data Center the own Parent is the parent key and, when that is empty, the instance's own parent field. |
| **Azure DevOps** | **Read.** A source may be the native parent link, or a field holding the parent's ID. A relation type reads nothing — see [Parent sources on Azure DevOps](../concepts/worktrackingsystems/azuredevops.html#parent-sources). |
| **Linear** | Not read. A Feature's parent is always the Linear initiative its project belongs to. |
| **CSV** | Not read. The parent comes from the column named on the connection — see [Parent Reference Id Column](../concepts/worktrackingsystems/csv.html#work-tracking-system-options). |
| **ServiceNow** | Not applicable. A Portfolio cannot be pointed at a ServiceNow connection at all — see [Portfolios](../concepts/worktrackingsystems/servicenow.html#portfolios). |

{: .note}
The list is shown on Jira and Azure DevOps connections only. On the others it is hidden, and the parent comes from the place the table names.

### Upgrading from the Parent Override Field

Earlier versions read one field here and always fell back to the tracker's own Parent. The upgrade turns what you had set into a list, so there is nothing for you to do:

- A Portfolio that named a field lists that field, then the tracker's own Parent.
- A Portfolio that had chosen no field lists the tracker's own Parent.
- A Portfolio that followed the connection still follows it, and the connection's default became the same kind of list.

The first update after the upgrade downloads everything once, for every Portfolio on a Jira connection and for every Portfolio on an Azure DevOps connection whose list holds a field.

Some Features move once at that point, so Feature sizes and forecasts can change once too:

- **On Jira Data Center**, a Feature of a Portfolio that named a field, with no value there and no parent key, now hangs under what the instance's own parent field holds.
- **On Azure DevOps**, a Feature of a Portfolio that named a field, with no value there, now hangs under its native parent.

### Naming an issue link type on a Jira connection

On a Jira connection the **Field Reference** of an Additional Field in the list may name an issue link type instead of a field. Lighthouse matches the reference against the connection's fields first, and only asks Jira for its link types when no field answers to it.

A link type shows you three phrases — its own name, and the sentence a link reads as from each end. Type one you actually see in your Jira; capitalisation is ignored. Which one you type decides which end of the links is read. For a link type whose two ends read `Caused by` and `Results in`:

- **`Caused by`**, the phrase a Feature reads towards its parent, reads only that end. Use it when the same link type also joins each parent to a level above it: a parent then holds the link up to its own parent and the links down to its Features at once, and only the phrase pointing up tells them apart.
- **`Results in`**, the other end's phrase, reads the opposite way round and would place each parent under its Features.
- **The type's own name**, or a phrase both ends share (such as *relates to*), reads both ends. That is enough for a single level, and it is what to type when you do not know which end is which.

Jira writes a link once and offers it from both ends, so it does not matter which issue a link was created on. With `Caused by` typed, these two set-ups are the same set-up as far as this source is concerned:

- **The Feature names its parent.** `LH-42` carries a link reading *Caused by* `LH-7`. `LH-42` is grouped under `LH-7`.
- **The parent names its Features.** `LH-7` carries links reading *Results in* `LH-42` and *Results in* `LH-43`. Both Features are grouped under `LH-7`, because each of them sees the other end of the very same link.

{: .note}
A link type holds no value of its own, so once the reference resolves to one, the Additional Field shows the key it placed each Feature under, and stays empty on a Feature that another source placed. That is the quickest way to check the setting is reading what you expected without opening Jira.

#### When a Feature's links name more than one issue

When one Feature's links of that type name two or more different issues, Lighthouse places it under one of them, deciding the same way on every refresh. Unlike on a Team, every issue stays a candidate, because a Feature's parent is not itself one of your Features:

1. The **oldest link** wins, the link made first according to the Feature's history in Jira. A link whose date Jira's history does not show loses to one whose date it shows.
2. When that does not decide, the parent **created first** wins. Only a parent Lighthouse also holds as a Feature has a creation date it knows about.
3. After that, the **lowest key** wins, compared character by character (so `PAY-100` comes before `PAY-99`).

Every refresh that had to decide writes a warning listing what it did, for example:

`Portfolio "Payments" placed 1 record whose links name more than one issue: PAY-88 under PAY-7 (oldest link, 2026-03-04; set aside PAY-9, 2026-06-17)`

The day is the UTC day the link was made. **Settings → System → System Info** shows, in the refresh history, the most Features one refresh placed this way. See [Refresh History](../settings/refreshhistory.html).

{: .note}
A Feature that already had several parent links is placed the first time Lighthouse reads it again after an update. It can move once at that point, to the parent these rules pick.

{: .note}
A link is dated from the Feature's own history. When the issue at the other end of a link was moved to another project or renamed, the history names it by its old key, so that link counts as undated. When Jira hands over only part of a long history, none of the Feature's links are dated, because the missing part could have removed and re-added any of them.

When the parents picked are consistently one level off, or the issues set aside are exactly the ones with children of their own, the phrase you typed is reading the links down to the children as well. Type the phrase that points up instead.

If two *different* link types both answer to the phrase you typed, Lighthouse resolves neither, for the same reason. Pick a phrase that belongs to only one of them.

## Dependency Settings
These two settings decide what Lighthouse reads as a dependency for this portfolio, and whether it acts on what it read. Both settings are available on every instance, including the community edition; letting a dependency move a forecast date needs a premium licence. What a dependency looks like once it has been read is described on the [Features page](../features/features.html#dependencies).

### Dependency Field
By default, Lighthouse reads what a Feature waits on from the native link in your work tracking system — see [Azure DevOps](../concepts/worktrackingsystems/azuredevops.html#dependencies), [Jira](../concepts/worktrackingsystems/jira.html#dependencies) and [Linear](../concepts/worktrackingsystems/linear.html#dependencies).

If your teams record dependencies in a custom field instead — a list of work item ids or keys, separated by commas or semicolons — select that field as the **Dependency Field**. The field must be defined as an Additional Field on your Work Tracking System connection first.

While a Dependency Field is set, the native links are **not read at all** for this portfolio: the field replaces them, it does not add to them. Entries that don't resolve to a Feature Lighthouse knows are skipped, and the remaining ones are still read.

{: .note}
Go to **Settings → Organization → Connection mapping** to define Additional Fields, then return here to select the appropriate field.

{: .important}
The Dependency Field is read for **Azure DevOps** and **Jira** portfolios. Linear exposes no fields of its own for a portfolio to point at, so a Linear portfolio keeps reading its Project relations whatever is selected here. A CSV upload names its column on the connection instead — see [Depends On Column](../concepts/worktrackingsystems/csv.html#dependencies).

The Dependency Field can also be the connection's default. Its first entry reads **Connection default (*field*)**, and a Portfolio that leaves it selected follows the connection. Pick another entry, **None** included, to set the Portfolio's own.

On a Jira or Azure DevOps connection the Dependency Field can name a link type or a relation type instead of a field. Lighthouse then reads the waits from that link or relation type alone. See [Jira](../concepts/worktrackingsystems/jira.html#naming-a-different-link-type) and [Azure DevOps](../concepts/worktrackingsystems/azuredevops.html#naming-a-different-relation-type) for how to name one.

### Ignore Dependencies
Turn this on to have Lighthouse keep reading dependencies but stop acting on them — useful when you want to look at a plan as if those links weren't there, without deleting a single one in your work tracking system.

Nothing is hidden: the dependencies stay in the Dependencies column, greyed out, with the reason on hover, and they stop raising warnings. Turning the toggle back off restores them immediately.

On an instance with a premium licence this also takes the waits out of the forecast, so the dates read as they would if none of those links existed — which is the question the toggle is there to answer. Without a premium licence the dates never waited for a dependency in the first place, so the toggle only changes the column and its warnings. See [Dependencies](../concepts/howlighthouseforecasts.html#dependencies).
