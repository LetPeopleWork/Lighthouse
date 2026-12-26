---
title: Refresh History
layout: home
parent: System
grand_parent: Settings
nav_order: 8
---

# Refresh History
Found on **Settings → System → Refresh History**, open to everyone.

In order to observe the refresh times of your units, on every level, Lighthouse is tracking the last 30 runs and visualizing them:

![Refresh History](../assets/settings/RefreshHistory.png)

You can see when you refreshed, how many items were fetched, and how long it took.

The *Entity* list and the bars of the overview show each unit as the name your organisation gave its level, followed by the unit's own name, for example *Team: Falcon*. The level names are the ones under *Settings → Organization → Structure & terms*, in the [Levels](terminology.html#levels) box. Units are listed from the lowest level up and by name within a level, with the forecasts, shown as *Forecast: name*, at the end. For a chosen unit, the captions of its figures, its chart and the sentences under them use the word its level gives to an item, such as *Work Items* or *Features*. The overview mixes levels, so it says *Items*. If the level names cannot be loaded, the terms under *Structure & terms* stand in until you reload the page; they have one word for the lowest level and one for every level above it.

## Forecasts that were confirmed, not recalculated
When a background update finds that nothing a Portfolio's forecast reads has changed since its last forecast, Lighthouse confirms the existing forecast instead of recalculating it. That takes seconds rather than minutes on a large Portfolio. The Features keep their forecasted dates, and their forecast's "last updated" time moves to that update, so it says when the forecast was last known to be current.

Refresh History tells these runs apart from the ones that recalculated:

- The *Last Run* of such a run reads, for example, *23/10/2026, 10:15:02 · skipped (nothing changed)*.
- A line *Skipped (nothing changed): 3 of the last 30 runs* counts them. It only shows when there is at least one.
- *Avg*, *Min* and *Max Duration*, and the duration line in the chart, count only the runs that recalculated, so they keep telling you how long a real forecast takes. The chart leaves a gap where a run was skipped, and the three figures read *—* when none of the runs in the history recalculated.

Only background updates confirm a forecast this way. Whatever you start yourself recalculates:

- Saving a Team's throughput or Feature WIP quick setting, on a Team's or a Portfolio's page, asks for a new forecast straight away, and that forecast is always recalculated in full. So is a forecast asked for through the API.
- A refresh you start, on a Team or a Portfolio or with the *Update All* button, recalculates the forecasts it leads to, unless another forecast of that Portfolio ran in between. That one recalculates instead, and the refresh's own forecast then recalculates only if the refresh changed something the forecast reads.
- The first forecast of each Portfolio after Lighthouse starts is always recalculated.

See [Data Freshness](refresh.html#data-freshness) for when background updates run.

On a Jira connection whose Parent sources name an issue link type, two more figures can appear: the most items a single refresh placed although their links named more than one parent, and the most it could not place. Each figure shows only when it is above zero. They are the highest count in any one refresh, not a total, because every refresh reads the same untidy records again. How such a record is placed is described for [Teams](../teams/edit.html#when-a-work-items-links-name-more-than-one-issue) and [Portfolios](../portfolios/edit.html#when-a-features-links-name-more-than-one-issue).

Under the figures of a unit above the lowest level, Refresh History also lists what its latest full download could not read as configured in the Dependency Field. Each sentence names the setting and what to change, for example:

- *The Dependency Field names "depends on", and no Feature carries that link. Links seen: is blocked by, relates to.*
- *The Dependency Field names "Blocks", which points both ways. Name one end: "blocks" or "is blocked by".*
- *The Dependency Field names "System.LinkTypes.Related", which has no direction. Name a relation type with two ends, such as "System.LinkTypes.Dependency-Reverse".*
- *The Dependency Field names "Contoso.DependsOn" without its end. Name one end: "Contoso.DependsOn-Forward" or "Contoso.DependsOn-Reverse".*

The line beneath them gives the day of the full download they come from. A unit that ignores dependencies shows none, and nothing is listed when the Dependency Field reads what it should.

For a unit on any level on Jira or Azure DevOps, the same place lists every one of the [Parent sources](../teams/edit.html#parent-sources) that could not be read, one sentence each:

- *Parent source "Program Ref" matched no field and no link type. The next source in the list was read instead.* The second sentence is left out when that source is the last in the list.
- *One of the Parent sources points at an Azure DevOps relation type, which only the Dependency Field reads.*

Such a source is skipped, and the update carries on with the next one. A source that simply holds no value on a Work Item is ordinary and is not listed. A full download whose query returned nothing has no Work Item to report on, so it lists nothing about the Parent sources, and neither does one that could not ask the tracker for its link or relation types.

While the history is loading, a spinner shows in its place. If it cannot be loaded, the section says *Could not load refresh history.*
