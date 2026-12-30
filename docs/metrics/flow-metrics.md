---
title: Flow Metrics
layout: home
parent: Widgets
grandparent: Metrics
nav_order: 34
---

The **Flow Metrics** category answers *what do the detailed trends look like*. Where [Flow Overview](./flow-overview.html) gives you one number per question, these charts show the distribution and the movement behind that number — every item, every day, over the selected range.

Most charts here are clickable: selecting a bubble, bar, or data point opens the work items behind it.

- TOC
{:toc}

# Cycle Time Scatterplot

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Cycle Time |
| **Affected by Filtering** | Yes |

The Scatterplot shows the individual items in a chart, where the x-axis shows the dates the items were closed, and the y-axis how long they were in progress.
If there are items that were closed on the same day with the same cycle time, they are represented in a single bubble. The more items a bubble is representing, the bigger it is.

![Cycle Time Scatterplot](../assets/features/metrics/cycleScatter.png)

This visual allows you to see patterns or outliers. Hovering over a dot will give you additional information, and with a click you'll get a more detailed view about the item(s) represented by the specific dot.

You can click on the percentiles on top in the legend to show/hide them. If you have defined an SLE, its line is drawn by default, and you can switch it off in the legend.

The chart also distinguishes items by type, using different colors for each item type. The legend allows you to show or hide specific item types.

## Outliers

One very long Work Item would stretch the y-axis and squeeze every other dot into the bottom of the chart. So by default the chart does not draw outliers. An outlier is a closed Work Item whose Cycle Time is above the **upper natural process limit** of the Cycle Time [Process Behaviour Chart](predictability.html#process-behaviour-charts) for the same date range: the same limit, from the same [baseline](predictability.html#process-behaviour-charts), that the Process Behaviour Chart draws. A Work Item exactly on the limit is not an outlier. With a named Cycle Time selected, the rule uses that Cycle Time's own Process Behaviour Chart.

The y-axis then fits the rest of the Work Items. When there are outliers, a chip such as **(!) 2 outliers** appears in the widget header (on a phone it reads **(!) 2**). The chip is amber. Select it to open the list of the outliers in the Work Items dialog, longest first; its title names the limit, for example "Work Items with a Cycle Time above the upper natural process limit (30 days)". Hiding them changes the picture only, never a number: outliers stay in the percentiles, the SLE and **View Data**.

### Show every Work Item

The **Hide outliers** switch next to the Cycle Time selector is on whenever you open the chart. Switch it off to draw every closed Work Item: the y-axis grows to fit the longest one and the chip goes away. Switch it on again to set the outliers apart once more. The switch is not stored, so the chart starts with it on the next time you open it.

### When there are no limits

If the Process Behaviour Chart has no limits for the date range (for example, the [baseline](predictability.html#process-behaviour-charts) is not valid or holds fewer than two Work Items), nothing is set apart: every Work Item is drawn, no count is shown, and the header says "No outliers: the Cycle Time process behaviour chart has no limits for this date range".

While Lighthouse works out which Work Items are outliers, the chip reads **Outliers** without a count and nothing is set apart yet. If that answer cannot be loaded, the widget shows its could-not-load message.

If a percentile or SLE line lies above the top of the axis, it is shown as a labelled marker at the top edge of the plot, for example "▲ 95%: 34 days". The chip's accessible name and its tooltip name that line too, for example "2 outliers not drawn on the chart. Above the axis: 95% at 34 days. Show the list."

When every visible Work Item is an outlier, the plot says "All visible Work Items are outliers." When you have hidden all Work Item types in the legend, it says "All types are hidden." If there are no outliers, there is no chip and the chart looks as before.

{: .note}
If [Blackout Periods](../settings/calendar.html) are configured, the corresponding date ranges are highlighted with a hatched overlay on this chart, helping you distinguish expected gaps from anomalies.

![Cycle Time with Blackout](../assets/features/metrics/cycletime_blackout.png)

## Named Cycle Times (Premium)

The built-in Cycle Time measures the whole in-progress span. Often you also want to track a *different* start→end window — for example a "Lead Time" from Backlog all the way to Done, or an "Analysis to Done" from your analysis state onwards. Define these as **named cycle times** in your [Team](../teams/edit.html#cycle-times-premium) or [Portfolio](../portfolios/edit.html#cycle-times-premium) settings, and a selector appears in the top-left of the scatterplot.

![Cycle Time Scatterplot with a named cycle time selected](../assets/features/metrics/cycleScatterNamedCycleTime.png)

Pick **Default** for the built-in Cycle Time, or any named cycle time to plot that measure's own Work Items. The chart then shows every Work Item that reached the named cycle time's end state within the selected dates, whether or not it is closed yet, each placed on the day it reached the end state; the x-axis reads **Date reached** and the end state's name. A Work Item that has not reached the end state is not shown. The percentiles, the Cycle Time Percentiles widget and its **View Data** list use the same Work Items. A definition whose start or end state you have since removed is shown disabled with a hint to fix its states; the chart simply stays on the Default until you do.

{: .note}
A named cycle time runs from the day an item first reaches the start state to the day it reaches the end state. Both days count, and a day ends at midnight in the time zone of your Lighthouse instance, as for the default Cycle Time. Time spent in the end state does not count.

## Status Indicator

The allowed percentage of items above the SLE is `100% − SLE percentile` (e.g. 15% for an 85th-percentile SLE).

| Status | Condition |
|---|---|
| 🔴 Act | No SLE is configured, *or* the percentage of items exceeding the SLE is more than 10 percentage points above the allowed threshold. |
| 🟡 Observe | The percentage of items exceeding the SLE is above the allowed threshold but within 10 percentage points of it. |
| 🟢 Sustain | The percentage of items exceeding the SLE is within the expected threshold. |

# Work Item Aging Chart

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | WIP, Work Item Age |
| **Affected by Filtering** | Yes |

The Work Item Aging Chart shows you all in progress items on a scatter plot:

![Work Item Aging Chart](../assets/features/metrics/aging.png)

On the x-axis you will find the different states you've configured in the settings of your team/portfolio.
On the y-axis, you'll see how long each particular item is in progress already.

Similar to the [Cycle Time Scatterplot](#cycle-time-scatterplot), multiple items are grouped in a bubble that is shown bigger. If you want more details, you can click on a specific bubble.
You can selectively show various percentiles from your cycle time for the selected range, as well as the Service Level Expectation if you have configured it.

The chart distinguishes items by type, using different colors for each item type. The legend allows you to show or hide specific item types.

{: .note}
If there is a blocked item, it will appear as a red dot in the chart.

## Cycle Time vs. Work Item Age Reference Lines

The **Cycle Time / Work Item Age** selector in the top-right of the chart swaps the horizontal reference lines between two sources:

- **Cycle Time** — the historical cycle-time percentiles of completed work for the selected range (the default).
- **Work Item Age** — the [Work Item Age percentiles](flow-overview.html#work-item-age-percentiles) of the current in-progress items, letting you compare each item against how long today's work in progress is actually taking.

![Work Item Aging Chart with Work Item Age reference lines](../assets/features/metrics/agingWorkItemAgeReferenceLines.png)

The y-axis stays anchored to cycle time regardless of the selection, so the [pace percentile bands](#pace-percentile-bands) keep their scale when you switch. When two percentiles fall on the same value, only the highest percentile's line and label are drawn.

## Pace Percentile Bands

Toggle the **pace percentiles** control in the top-right of the chart to overlay per-state background bands.

![Work Item Aging Chart with pace percentile bands](../assets/features/metrics/aging_pace_percentiles.png)

For each *Doing* state, Lighthouse draws horizontal background bands at that state's historical cycle-time percentiles, shaded from cool (faster than typical) at the bottom to red (slower than typical) at the top. Unlike the SLE line — which is a single threshold across the whole chart — these bands let you judge whether an item is aging faster or slower than your usual pace **for the specific state it is currently in**. States without their own percentile data inherit the bands carried over from the previous state.

{: .note}
A **stale** item appears red in the chart, just like a blocked item. Clicking its bubble shows the item's **Time in State** highlighted in red. Which items are stale is Lighthouse's own answer, the same one the [Stale Items Overview](flow-overview.html#what-counts-as-stale) counts: a blocked item is judged by how long it has been blocked, not by how long it has sat in its state.

## Work Item Age Band Column

The chart paints a pace zone behind every dot. The work item dialogs put the same judgement into words: open one from the **View Data** button in the widget header, or by clicking a single bubble, and every row carries a **Work Item Age Band**. The header follows whatever you have renamed Work Item Age to under [Terminology Configuration](../settings/terminology.html).

The band names are read off the percentile numbers themselves — with the default percentiles that is `Below 50th`, `50th-70th`, `70th-85th`, `85th-95th` and `Above 95th` — and each is coloured to match the zone the chart draws at that height. An age landing exactly on a boundary belongs to the band beneath it. An item sitting in a state with no completed history to measure against reads `No history`: uncoloured, because not knowing how long the work usually takes is not the same as doing well, and ordered below the calmest band rather than above it.

Sort the column to bring the worst-aging items to the top, filter it to a single band through the grid's own column filter, or export the list to CSV, where the band reads in words. When no state in the workflow has any history at all, the column is not shown — a column reading `No history` on every row says nothing the chart is not already saying by drawing no zones.

## At-Risk Count

How many of your in-progress items are at risk of missing the target has a widget of its own on the Flow Overview — **[SLE Risk](flow-overview.html#sle-risk)** — with a status derived from the SLE you already published.

"At risk" means a risk of **70% or more**. An item that has already outlasted the target counts too: it reads 100%, because the miss has happened. Every item in progress carries a number, so nothing is left out of the count for want of history.

Clicking **View Data** on that widget opens every item in progress with its risk — not only the ones at risk — with the `SLE Risk` column on every row, so the count and the work behind it are one click apart.

## SLE Risk Column

The SLE line tells you which items have **already** missed the target. The **SLE Risk** column tells you which ones are about to, while you can still do something about it. It sits beside the Age Band in the same dialogs — **View Data** in the widget header, or a click on a single bubble — and is shown only for teams that have published an SLE. The header follows whatever you have renamed SLE to under [Terminology Configuration](../settings/terminology.html).

![The SLE Risk column in the work item dialog](../assets/features/metrics/sle_risk_column.png)

The number answers one question: *of every item that was still open at this age, what share went on to take longer than the target?* So an item that has been open 9 days, on a team where six of the seven items that ever reached day 9 ended up past the target, reads `86%`.

**The column does not follow the date range picker.** The evidence is the throughput history your team has configured, and the question is about today — so the number stays put when you widen or narrow the range. That is deliberate: the range picker is for looking at past metrics, and a risk that changed when you moved it would be telling you about a control rather than about your work. It is also what lets the same number be written into your work tracking system, where there is no date range at all.

Four consequences worth knowing:

- An item older than the target reads `100%`. Past the target a miss has already happened, so this needs no history to be true — it is the one answer that holds even for a team that has finished nothing.
- An item that finished in exactly the target number of days **met** the target and is not counted as a miss. An item sitting *on* its target day is still asked of the history, because it can close today and meet it.
- **A thin history reads as a cliff rather than a curve.** If nothing your team finished ever ran as long as an item has, and the item is still inside its target, it reads `0%` — there is nothing to build a gradient from, so it stays at zero right up to the target and reads `100%` the day after. A team with little finished work will see that shape rather than a smooth rise.
- **Where your team has finished little at a given age, the number moves sharply.** It is a share of the items that got that far, so when only a handful did, one finishing or ageing out shifts it by a lot. This bites hardest at the target day itself, and hardest of all for teams that usually hit their target — few of their items ever reach it. The number is shown anyway, because a coach can weigh a share of four items but cannot act on a blank.

**Hover a risk to see how much finished work it rests on** — *"4 Work Items the team finished were still open at this age."* That is what tells a share of four apart from a share of forty, which otherwise read identically. It is a fact about your history rather than an explanation of the number: an item past its target reads `100%` without the history being consulted at all, and it will still tell you truthfully that nothing your team finished ever ran that long.

Items that have since closed are not in the column at all, so a past date range shows gaps where those rows are. A closed item has no risk of missing anything.

Sort the column to bring the items most likely to breach to the top, or export the list to CSV, where the value reads as the percentage you see rather than as a bare number. The hovered sentence stays out of both: it is not part of the column's value, so it neither changes the sort order nor appears in the exported file.

The dialog opens wide enough to show the column without scrolling sideways, and the **Enlarge** control in its title bar takes it full screen for the columns that still do not fit. Lighthouse remembers that choice, so the dialog opens the way you left it.

{: .note}
The risk uses the SLE **range** — the number of days — and not the probability half of the pair. The probability is a statement about the team's whole population and is already reported by the widget's status indicator; the risk is a statement about one item, measured against what actually happened.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | No SLE is configured, *or* no blocked indicators are configured, *or* the percentage of items exceeding the SLE is greater than the allowed percentage (100% − SLE percentile) *and* at least one item is also blocked. |
| 🟡 Observe | Some items exceed the SLE or at least one item is blocked, but not both conditions together. |
| 🟢 Sustain | All in-progress items are within the SLE and no items are blocked. |

# Throughput Run Chart

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Throughput |
| **Affected by Filtering** | Yes |

To visualize the Throughput, there is a Run Chart shows the Throughput over time, sampled by days.

You can see how many items were closed each day over the last several days. The more 'stable' your throughput is, the more accurate your forecast will be.

![Throughput Run Chart](../assets/features/metrics/throughput.png)

This widget will adjust based on the selected time range. If you want to know which exact items were closed, you can click on a specific day and get more details.

{: .note}
If [Blackout Periods](../settings/calendar.html) are configured, those days are highlighted with a hatched overlay on this chart, so you can immediately see why Throughput was zero on certain days:

![Throughput with Blackout](../assets/features/metrics/throughput_blackout.png)

On the top right, you will see the *Predictability Score*. If you click on it, another widget is brought up:

## Status Indicator

The Throughput Run Chart checks for runs of 3 or more consecutive zero-throughput days (excluding configured Blackout Periods).

| Status | Condition |
|---|---|
| 🔴 Act | 2 or more separate runs of 3+ consecutive zero-throughput days detected. |
| 🟡 Observe | Exactly 1 run of 3 consecutive zero-throughput days detected. |
| 🟢 Sustain | No extended zero-throughput runs detected. |

# WIP Over Time

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | WIP |
| **Affected by Filtering** | Yes |

The WIP Over Time chart shows you how the WIP evolved over the selected time range. You can spot whether you increased, decreased, or stayed stable. It also helps to see patterns in WIP.

![WIP Run Chart](../assets/features/metrics/wipOverTime.png)

If you click on a specific day, it will show you the details of which items were in progress on that specific day.

If you have defined a *System WIP Limit*, you can show this as a horizontal line on your chart.

{: .note}
If [Blackout Periods](../settings/calendar.html) are configured, those days are highlighted with a hatched overlay on this chart, making it easy to identify expected gaps in your WIP data.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | No System WIP Limit is configured, *or* WIP exceeded the limit on more days than it was at or below the limit. |
| 🟡 Observe | WIP was below the limit on more days than it was at or above it, *or* the distribution across above/at/below is uneven without a clear majority. |
| 🟢 Sustain | WIP was exactly at the System WIP Limit on more than 50% of days. |

# Total Work Item Age Over Time

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age, WIP |
| **Affected by Filtering** | Yes |


To see how your total work item age has evolved, there's also a run chart showing the historical trend:

![Total Work Item Age Run Chart](../assets/features/metrics/totalWorkItemAgeOverTime.png)

This chart visualizes how the cumulative age of your WIP has changed over the selected time period. You can use this to:
- Identify periods where age accumulated (indicating items getting stuck)
- See the impact of finishing old items (sharp drops in total age)
- Monitor whether your overall WIP age is trending up or down

If you click on a specific day, it will show you which items contributed to the total age on that date, along with each item's individual age at that point in time.

{: .note}
The age calculation for historical dates shows how old each item was on that specific date, not its current age. An item started 10 days ago would show age 1 on its first day, age 2 on its second day, and so on.

## Status Indicator

The over-time chart compares the total work item age at the **start** of the selected period to the value at the **end**.

| Status | Condition |
|---|---|
| 🔴 Act | Total age grew from 0 to a positive value, *or* it grew by more than 10% over the period. |
| 🟡 Observe | Total age dropped by more than 10% — items may have been removed or completed in a burst; verify the data. |
| 🟢 Sustain | Total age is stable (within ±10% change), or is 0 throughout. |

# Arrivals Run Chart

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Arrivals (items started) |
| **Affected by Filtering** | Yes |

The Arrivals Run Chart shows the daily count of work items that were started (arrived into the system) over the selected date range. This complements the Throughput Run Chart by visualizing the intake side of flow: how much new work is entering the system each day.

Comparing Arrivals with Throughput helps you understand whether your flow is balanced — whether you are starting work at roughly the same rate you finish it — and whether arrivals are continuous or batched.

![Arrivals Run Chart](../assets/features/metrics/arrivals.png)

If you click on a specific day, it will show you which items were started on that day.

{: .note}
If [Blackout Periods](../settings/calendar.html) are configured, those days are highlighted with a hatched overlay on this chart, so you can immediately see why arrivals were zero on certain days.

## Status Indicator

The Arrivals Run Chart uses a two-factor status:

1. **Primary signal:** Arrivals-versus-departures balance (using the same thresholds as Started vs. Closed).
2. **Secondary signal:** Batching detection — 3-day windows with zero arrivals (excluding Blackout Periods) suggest work is starting in bursts rather than continuously.

| Status | Condition |
|---|---|
| 🔴 Act | No System WIP Limit is configured, *or* started count exceeds closed count by more than 5%. |
| 🟡 Observe | Closed significantly exceeds started (process may be starving), *or* started and closed are otherwise balanced but 2 or more 3-day windows with zero arrivals are detected (excluding Blackout Periods). |
| 🟢 Sustain | Started and closed are balanced (within 5% or an absolute difference of less than 2) and no significant batching is detected. |

# Simplified Cumulative Flow Diagram (CFD)

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Cycle Time, WIP, Throughput |
| **Affected by Filtering** | Yes |

This simplified version of a Cumulative Flow Diagram shows you how many items were in which state category (*Doing* or *Done*) over the selected time period. This helps you see patterns and problems with your flow. It's a *simplified* CFD because you will not see the detailed state itself, but just the overall category.

![Simplified CFD](../assets/features/metrics/stacked.png)

If you enable the trend lines, the start and end points of both areas will be connected. In general you want to aim for:
1. Making the lines parallel - this means you control your WIP well. If the lines are not parallel, you either start more than you finish or finish more than you start.
2. Bring the lines closer together - this means you will decrease your Cycle Time.
3. Increase the *angle* of the lines - this means you will increase your Throughput.

## Status Indicator

The CFD uses the same logic as [Started vs. Closed](flow-overview.html#total-throughput): it compares the total number of items started against the total number of items closed over the selected period.

| Status | Condition |
|---|---|
| 🔴 Act | No System WIP Limit is configured, *or* started count exceeds closed count by more than 5%. |
| 🟡 Observe | Closed significantly exceeds started (process may be starving). |
| 🟢 Sustain | Started and closed are balanced (within 5% or an absolute difference of less than 2). |

# Load Balance Matrix

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | WIP, Total Work Item Age |
| **Affected by Filtering** | Yes |

The Load Balance Matrix visualizes current load and short-term inventory risk in a single view:

![Load-Balance Matrix](../assets/features/metrics/loadBalanceMatrix.png)

- X-axis: Total Work Item Age
- Y-axis: Work in Progress (WIP)
- Divider lines: baseline averages from WIP PBC and Total Work Item Age PBC
- Points: one selected end-date snapshot plus 5 projected days

The first point always represents the currently selected **end date** in the date range selector. The five projected points assume WIP remains constant and Total Work Item Age increases by the current WIP each day.

This interpretation intentionally favors a slightly higher-than-average WIP while keeping Total Work Item Age below average. The goal is to keep flow from running dry while staying conservative on inventory age.

{: .note}
You can find more details on this approach in our blog posts: [Exploring Alternatives to WIP Limits using Total Work Item Age](https://blog.letpeople.work/p/limit-work-in-progress-without-work-in-progress-limits-08325db60a0b) and [Limit Work in Progress without Work In Progress Limits - A Case Study](https://blog.letpeople.work/p/limit-work-in-progress-without-work-in-progress-limits-33ee889f661d)

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | Baseline is missing, *or* today's Total Work Item Age is above the baseline average. Close ongoing work before starting new things. |
| 🟡 Observe | Today's WIP is at or below the baseline average while today's Total Work Item Age is at or below baseline. Consider starting more work. |
| 🟢 Sustain | Today's WIP is above the baseline average while today's Total Work Item Age is at or below baseline. |

# Cumulative Time per State

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age, Cycle Time |
| **Affected by Filtering** | Yes |

This chart shows how much **total time** your work spends in each workflow state, making it easy to see where work waits and where bottlenecks form.

![Cumulative Time per State](../assets/features/metrics/stateTimeCumulativeWaitStates.png)

Each bar represents one *Doing* state. Every item that accumulated time in that state within the selected range contributes to the bar, split into two segments:

- **Completed segment** (solid): time contributed by items that have since moved out of the state.
- **Ongoing segment** (hatched): time still accumulating on items that are currently in the state.

Hovering over a state shows its breakdown — total, completed, and ongoing time, plus the mean, median, and item counts. Clicking the constraint (tallest) bar opens a drill-in dialog listing the items that contributed to it.

## Wait States and Flow Efficiency

When you configure [wait states](../teams/edit.html#wait-states), the bars for those states are colour-highlighted and the chart header shows the resulting **Flow Efficiency** — the share of time spent actively working rather than waiting.

![Cumulative Time per State with wait states highlighted](../assets/features/metrics/stateTimeCumulativeWaitStates.png)

This makes the cost of waiting tangible: you can see at a glance how much of your total state time is consumed by queues and hand-offs versus value-adding work. The same headline figure is also available as a standalone [Flow Efficiency](flow-overview.html#flow-efficiency) overview tile.

## Filtering to specific items

Use the work-item picker above the chart to scope it to one or more selected items. This is useful to trace how a specific item — or a small set of them — spent its time across the states.

![Cumulative Time per State scoped to a filtered item](../assets/features/metrics/stateTimeCumulative_filtered.png)

## Scope to a Named Cycle Time (Premium)

If you have defined [named cycle times](#named-cycle-times-premium), a **Scope to cycle time** selector appears in the chart header. By default the chart bars all *Doing* states; choose a named cycle time to narrow it to exactly the states in that window's span — from its start state up to (but not including) its end state.

![Cumulative Time per State scoped to a named cycle time](../assets/features/metrics/stateTimeCumulativeScoped.png)

Scoping changes *which* states are shown — earlier states that the default view omits (for example a Backlog state) appear, and the end state drops out — while keeping the same completed/ongoing split. This lets you see where time accumulates within a specific lead-time window rather than across the whole workflow. You can combine it with the [item picker](#filtering-to-specific-items): the chart then shows the time the selected items spent in the states of that window.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | One state holds more than 60% of the total time, *or* no time is in scope. Investigate the bottleneck or widen the filter. |
| 🟡 Observe | One state holds between 40% and 60% of the total time. |
| 🟢 Sustain | No single state holds 40% or more of the total time. |

# Blocked Over Time

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age |
| **Affected by Filtering** | Yes — bars span the selected date range |

This chart plots how many items were blocked on each recorded day, so you can see whether blocking is trending up or down over time. Values come from the forward-only blocked-count snapshots Lighthouse records each sync — history begins when the instance first started recording, not retroactively.

![Blocked Over Time](../assets/features/metrics/blockedCountHistory.png)

Click any bar to drill into the items that were blocked on that date. Lighthouse reconstructs the point-in-time membership from its blocked-transition history and lists those items in the standard **View Data** dialog. When the reconstructed list is smaller than the recorded count for that day — because capture began part-way through, or a sync gap dropped a transition — the dialog title carries an honest capture-gap note so the number is never silently misrepresented.

![Blocked Over Time drill-through](../assets/features/metrics/blockedOverTimeDrilldown.png)

The chart's own **View Data** lists the Work Items that are blocked today.

## Status Indicator
The status reflects how long the oldest currently-blocked item has been blocked, relative to the blocked staleness threshold (`t` days). The amber band starts at 75% of the threshold.

| Status | Condition |
|---|---|
| 🔴 Act | No blocked staleness threshold is configured, *or* the oldest blocked item has been blocked ≥ `t` days. |
| 🟡 Observe | The oldest blocked item has been blocked ≥ 75% of `t` (aging toward the threshold) but less than `t`. |
| 🟢 Sustain | No items are blocked, *or* the oldest blocked item is well within the threshold. |
