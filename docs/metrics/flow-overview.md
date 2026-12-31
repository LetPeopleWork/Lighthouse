---
title: Flow Overview
layout: home
parent: Widgets
grandparent: Metrics
nav_order: 33
---

The **Flow Overview** category answers *how is my system doing right now*. It collects the at-a-glance tiles: a handful of numbers you can read in seconds, each with a [status indicator](./widgets.html#status-indicators) and — where it makes sense — a [trend indicator](./widgets.html#trend-indicators) comparing the selected range to the period before it.

{: .note}
The **Predictability Score** tile also lives in this category. It is documented with its detail chart on the [Predictability](./predictability.html#predictability-score) page.

- TOC
{:toc}

# WIP Overview

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | WIP |
| **Affected by Filtering** | Yes — snapshot as of selected end date |

This widget shows the total number of items currently in progress based on the states you configured as *Doing*.

![WIP Overview](../assets/features/metrics/wipOverview.png)

If a *System WIP Limit* is configured for the Team or Portfolio, the widget visualizes that goal and colors the value accordingly.

Use the **View Data** button to open the full list of in-progress items that currently contribute to the count.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | No System WIP Limit is configured, *or* current WIP exceeds the limit. |
| 🟡 Observe | WIP is below the limit (capacity is available). |
| 🟢 Sustain | WIP exactly matches the System WIP Limit. |

# SLE Risk

|--------------|-------------------------|
| **Applies to** | Teams only |
| **Flow Metric** | Work Item Age |
| **Affected by Filtering** | No — always today |

This widget shows how many of the items in progress are at risk of missing your SLE. An item counts as at risk when your team's own history says it is **70% or more likely** to take longer than the target — see the [SLE Risk column](flow-metrics.html#sle-risk-column) for where that number comes from.

![SLE Risk](../assets/features/metrics/sleRiskWidget.png)

The 70% is fixed and is the same for every team, so you can learn it once. What is *not* fixed is how much of your board being at risk is acceptable, and that is where the status comes from: **it is derived from the target you already published.** Promising 85% is accepting that 15% will miss; promising 70% is accepting 30%. You never set that allowance separately, because you have already set it.

Teams only. The risk is measured against one team's target, and a portfolio has none.

Use the **View Data** button to see every item in progress with its risk — not only the ones at risk. The items just under the line are the ones worth looking at before they cross it.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | No SLE is configured, *or* the share of in-progress items at risk has reached the share your SLE allows. |
| 🟡 Observe | At least one item is at risk, but fewer than the share your SLE allows. |
| 🟢 Sustain | Nothing is at risk — or nothing is in progress. |

{: .note}
On a small board, Observe is hard to reach. With six items in progress and an 85% SLE, a single item at risk is already 16.7% against a 15% allowance, so it reads Act — Observe needs seven or more items. That is intended: on a short board one item in trouble *is* a large share of your work.

# Blocked Overview

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age |
| **Affected by Filtering** | Yes — snapshot as of selected end date |

This widget shows how many items were blocked on the last day of the selected range. The status is driven by the **count** of blocked items — the target is always zero, so even a single blocked item raises a warning. It also shows a previous-period trend (see [Trend Indicators](widgets.html#trend-indicators)).

![Blocked Overview](../assets/features/metrics/blockedOverview.png)

The target is always zero blocked items. Use the **View Data** button to see all currently blocked items.

{: .important}
The blocked **count** is a snapshot as of the **last day of the selected date range**. On a range ending today that is the current blocked state.

On every level, a range that ends in the past is answered from the blocked history Lighthouse recorded — "was this item blocked *then*" — rather than from today's tags and state, so an item unblocked since still counts as blocked on that day.

Blocked since is the day Lighthouse first saw the current block of the item. An item that was unblocked and is blocked again starts at a new day. If the item was already blocked before Lighthouse saw it, the true start can be earlier. The day can be empty for a short time: after an update of Lighthouse, or after you change what counts as blocked, until the next refresh. It is also empty on past days from before Lighthouse recorded any block of the item.

The trend indicator compares against the previous period of the selected date range (see [Trend Indicators](widgets.html#trend-indicators)).

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | No blocked indicators are configured, *or* 2 or more items are blocked. |
| 🟡 Observe | Exactly 1 item is blocked. |
| 🟢 Sustain | No items are blocked. |

# Stale Items Overview

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age |
| **Affected by Filtering** | Yes — snapshot as of selected end date |

This widget shows how many in-progress items had been sitting in their current state longer than the configured **staleness threshold** — items that may be silently stuck even though no one flagged them.

![Stale Items Overview](../assets/features/metrics/staleOverview.png)

The staleness threshold and the blocked staleness threshold (both in days) are configured in your Team or Portfolio settings. The target is always zero stale items. Use the **View Data** button to see all currently stale items.

## What counts as stale

Lighthouse decides which items are stale, once, with one rule. This widget, the red **Time in State** badges in the View Data dialogs and the red dots on the [Work Item Aging Chart](flow-metrics.html#work-item-aging-chart) all show that one answer, and the WIP read of the API carries it too, so a script or an AI assistant reading Lighthouse sees the same stale items you do.

- Only items in progress — in a state you configured as *Doing* — can be stale.
- An item that is not blocked is stale once it has sat in its current state for **more** days than the staleness threshold.
- A blocked item is judged by how long it has been blocked instead, counted from its [Blocked since](#blocked-overview) day: it is stale once it has been blocked for **at least** the blocked staleness threshold. Until then it is not stale, however long it has sat in its state, and it shows up in the [Blocked Overview](#blocked-overview) only.
- A threshold that is not set, or set to 0, turns its check off. With both off, no item is stale.
- Days are counted the way Work Item Age counts them: the day an item entered its state is day 1, and the day boundary is midnight in the time zone of your Lighthouse instance, not of your browser. Close to midnight a badge may therefore read one day differently from what you expect.

A stale item's **Time in State** badge is red, and its tooltip says why, for example `12d in Review — Blocked 6d`.

{: .important}
Staleness is measured against the **last day of the selected date range**, not against today. On a historical range an item that sat still is judged by how long it had been still *on that end date*, so closing a range in the past no longer makes everything in it read as stale. The **days in State** label in the View Data dialogs counts to that end date as well, so on a past range it agrees with the reason in the tooltip.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | No staleness threshold is configured, *or* 2 or more items are stale. |
| 🟡 Observe | Exactly 1 item is stale. |
| 🟢 Sustain | No items are stale. |

# Features Worked On Overview

|--------------|-------------------------|
| **Applies to** | Teams only |
| **Flow Metric** | WIP |
| **Affected by Filtering** | Yes — snapshot as of selected end date |

This widget shows how many parent features currently have at least one child item in progress.

![Features Worked On Overview](../assets/features/metrics/featuresWorkedOnOverview.png)

The team's [Feature WIP](../teams/edit.html#feature-wip) is visualized as a goal on the widget.

{: .note}
The number is based on parent items that are actively being worked on. It does not matter whether the parent feature is in *To Do*, *Doing*, or *Done*.

{: .note}
This metric is only available for Teams.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | The number of features being worked on exceeds the limit. |
| 🟡 Observe | Fewer features are being worked on than the Feature WIP limit. |
| 🟢 Sustain | Feature count exactly matches the Feature WIP limit. |

# Total Work Item Age

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age, WIP |
| **Affected by Filtering** | Yes — snapshot as of selected end date (Widget), Yes (Chart) |

The Total Work Item Age widget shows the cumulative age of all items currently in progress. This metric helps you understand the overall "inventory" age of your work in progress.

![Total Work Item Age Widget](../assets/features/metrics/totalWorkItemAge.png)

The widget displays a single number representing the sum of ages (in days) of all items currently in a *Doing* state. This gives you a quick view of your total WIP "burden" - the higher the number, the more accumulated age you're carrying in your system.

For example, if you have:
- Item A: 5 days old
- Item B: 3 days old  
- Item C: 2 days old

Your Total Work Item Age would be 10 days.

{: .important}
The widget reports the total age as of the **last day of the selected date range**. On a range ending today that is the current total; on a historical range it is the total the items carried on that end date, so the number lines up with the rest of the range instead of silently jumping to today.

## Status Indicator

The reference value is calculated as: **System WIP Limit × SLE days**. This represents the maximum acceptable total age if every in-progress item were exactly at the SLE boundary.

| Status | Condition |
|---|---|
| 🔴 Act | System WIP Limit or SLE is not configured, *or* the current total age already exceeds the reference value. |
| 🟡 Observe | The current total age is within the reference value, but adding today's WIP count (one additional day of aging) would push it over. |
| 🟢 Sustain | The current total age is within the reference value and not projected to exceed it tomorrow. |

# Flow Efficiency

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Cycle Time, Work Item Age |
| **Affected by Filtering** | Yes |

Flow Efficiency is the share of time your work spends **actively progressing** versus **waiting**. A value of 100% would mean work never sat idle; in practice most systems sit far lower, and that gap is where the biggest delivery improvements usually hide.

![Flow Efficiency Overview](../assets/features/metrics/flowEfficiencyConfigured.png)

The figure is derived from the [wait states](../teams/edit.html#wait-states) you configure: time spent in a wait state counts as waiting, all other *Doing* time counts as active. The same number, together with the contributing wait time highlighted on each bar, also appears on the [Cumulative Time per State](flow-metrics.html#cumulative-time-per-state) chart.

{: .important}
This widget shows *Not configured* until you mark at least one [wait state](../teams/edit.html#wait-states) in your Team or Portfolio settings. Without wait states there is no way to tell active time from waiting time.

## Status Indicator

Unlike most widgets, a **higher** value is better here, so the thresholds are inverted.

| Status | Condition |
|---|---|
| 🔴 Act | No wait states are configured — the status reads Act with a *define wait states in settings* prompt, the same pattern used when an SLE is missing elsewhere. |
| 🔴 Act | Flow efficiency is below 40% — waiting dominates; investigate the wait states draining your value-adding time. |
| 🟡 Observe | Flow efficiency is between 40% and 60% — watch which wait states hold work the longest. |
| 🟢 Sustain | Flow efficiency is at or above 60% — a healthy balance between active and waiting time. |

# Cycle Time Percentiles

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Cycle Time |
| **Affected by Filtering** | Yes |

In this widget you can see the different percentiles of your Cycle Time. It's to get a quick view of where you stand, for example if you want to compare it to your Service Level Expectation.

![Cycle Time Percentiles](../assets/features/metrics/percentiles.png)

In case you have defined a [Service Level Expectation](../teams/edit.html#service-level-expectation), you will see the SLE on the top right.

When nothing was closed in the chosen dates there are no percentiles, and the widget says *No data available*.

Use the **View Data** button in the widget header to see all items that were closed in the respective date range, with the day each closed and its Cycle Time, longest first. If you have defined an SLE, the Cycle Time coloring is based on how close (or above) the item got to the SLE.

![Closed Items Dialog](../assets/features/metrics/workitemsdialog.png)

## Named Cycle Times

{: .note}
This is a **Premium** feature. It appears only once you have defined at least one [named Cycle Time](../teams/edit.html#cycle-times-premium) for the Team or Portfolio.

The default Cycle Time measures from the first *Doing* state to *Done*. That is rarely the whole story: your customer's clock may start when the idea lands in the backlog, and your analysts may care only about the stretch from *Analysing* onward. A named Cycle Time lets you define those windows once and read them here.

The selector in the widget header switches which window the percentiles are computed over. **Default** is the regular Cycle Time and behaves exactly as before.

![Named Cycle Time Percentiles](../assets/features/metrics/percentilesNamedCycleTime.png)

Selecting a named Cycle Time changes three things together:

- The **percentiles** recompute over that definition's window. A wider window cannot be faster than a narrower one, so expect the numbers to grow when the definition starts earlier.
- The **status indicator goes neutral**. Your SLE targets the default Cycle Time — it is a single target defined against the default window. Judging a deliberately wider window against it would report a breach you never actually agreed to, so Lighthouse reports no verdict instead of a misleading red. Hover the ℹ️ icon in the widget header for the reminder.
- **View Data** lists the items with a column for that named Cycle Time, showing only items that have a value for it, and draws no SLE line.

The trend indicator follows the selection too, comparing the named window against the same-length preceding period.

The selection is per-widget and not persisted: it does not affect the [Cycle Time Scatterplot](flow-metrics.html#cycle-time-scatterplot)'s own selector, and it resets when you change the date range or reload.

If a definition later becomes invalid — for example because one of its boundary states was removed from the Team's configuration — it is greyed out in the selector, and a selection that pointed at it falls back to **Default**.

## Status Indicator

The status indicator applies to the **Default** selection. Under a named Cycle Time it is neutral, as explained above.

| Status | Condition |
|---|---|
| 🔴 Act | No SLE is configured, *or* no closed items exist in the range, *or* the percentage of items within the SLE is more than 20 percentage points below the SLE target. |
| 🟡 Observe | The percentage of items within the SLE is below the target by up to 20 percentage points. |
| 🟢 Sustain | The percentage of items within the SLE meets or exceeds the configured target percentile. Consider tightening the target. |

# Within SLE

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Cycle Time |
| **Affected by Filtering** | Yes |

This widget answers one question: *did we keep our [Service Level Expectation](../teams/edit.html#service-level-expectation) in this range?* It takes the Work Items closed in the selected date range and shows how many of them finished within the SLE's days.

![Within SLE](../assets/features/metrics/withinSle.png)

Read it from the top:

- **The share** — here *59.4 % (19 / 32)*: 19 of the 32 Work Items closed in the range took the SLE's days or less.
- **The sentence** — *of Work Items closed within 7 days or less* tells you which number of days the share is measured against.
- **The target** — *Target 85 %* is the percentage your SLE promises. **Higher is better**: a share at or above the target means the SLE holds.

The trend indicator in the widget header compares the share with the period of the same length right before the selected range, so you see whether you are getting better or worse at keeping the promise.

Use the **View Data** button to see the Work Items behind the share, with the day each closed and its Cycle Time, longest first. The late ones, at the top, are the Work Items to talk about.

## Too few to judge, and no SLE

- **Fewer than 5 closed Work Items:** the widget shows the count and *too few to judge* instead of a share. A share of 2 out of 3 says very little, so the widget gives no verdict and no status colour.
- **No SLE set:** the widget says so and shows the status **Act**, because there is nothing to keep. Define the SLE in the settings of the Team or Portfolio.

## Status Indicator

The status follows the same rule as [Cycle Time Percentiles](#cycle-time-percentiles).

| Status | Condition |
|---|---|
| 🔴 Act | No SLE is configured, *or* the share within the SLE is more than 20 percentage points below the target. |
| 🟡 Observe | The share is below the target by up to 20 percentage points. |
| 🟢 Sustain | The share meets or exceeds the target. Consider tightening the target. |

Over a longer view of the same question, see [Within SLE Over Time](predictability.html#within-sle-over-time).

# Work Item Age Percentiles

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Work Item Age |
| **Affected by Filtering** | Yes |

This overview widget shows the 50th, 70th, 85th, and 95th percentiles of **Work Item Age** for the items that are currently in progress. Unlike [Cycle Time Percentiles](#cycle-time-percentiles), which summarizes completed work, this is a live snapshot of how long your in-progress work has been ageing right now.

![Work Item Age Percentiles](../assets/features/metrics/workItemAgePercentilesCard.png)

The same percentiles can be overlaid as reference lines on the [Work Item Aging Chart](flow-metrics.html#cycle-time-vs-work-item-age-reference-lines) via its Cycle Time / Work Item Age selector.

When no work is in progress, the widget shows an empty state instead of percentile values.

{: .note}
On a historical date range the widget reports the ages the items had **on the last day of that range**, not their age today — so a range that ends three weeks ago answers "how old was the work back then", which is the only reading that makes the number comparable to the rest of the range.

The trend footer compares the **highest configured percentile** against the same-length window immediately preceding the selected range, and is labelled *Highest Work Item Age Percentile* to distinguish it from the widget's own percentile list.

## Status Indicator

The status bands on how many in-progress items have already outlived your [Service Level Expectation](../teams/edit.html), using the SLE's **day value** only. Counts, not percentages: at the sizes this widget usually sees, a percentage over three or four items is noise rather than signal.

| Status | Condition |
|---|---|
| 🔴 Act | No SLE is configured, *or* more than one in-progress item is older than the SLE day value. Act on the oldest ones first. |
| 🟡 Observe | Exactly one item is older than the SLE day value, *or* one or more items sit exactly on it. |
| 🟢 Sustain | Every in-progress item is younger than the SLE day value — or nothing is in progress in this range, which is not a bad state (an empty board is already reported by the [WIP Overview](#wip-overview)). |

{: .note}
The bands deliberately do **not** scale with WIP: two breaching items read Act whether you are running three items or forty.

# Total Throughput

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Throughput |
| **Affected by Filtering** | Yes |

This overview widget shows the total number of items closed in the selected date range, together with the average number closed per day.

![Total Throughput](../assets/features/metrics/totalThroughput.png)

The trend indicator compares the selected date range against the immediately preceding period of the same length.

Use the **View Data** button to list the items closed in the selected range. For a day-by-day breakdown, use the [Throughput Run Chart](flow-metrics.html#throughput-run-chart).

## Status Indicator

Although the widget displays only closed items, its status is based on the same started-versus-closed balance logic used elsewhere in Lighthouse.

| Status | Condition |
|---|---|
| 🔴 Act | No System WIP Limit is configured, *or* started count exceeds closed count by more than 5%. |
| 🟡 Observe | Closed significantly exceeds started (process may be starving). |
| 🟢 Sustain | Started and closed are balanced (within 5% or an absolute difference of less than 2). |

# Total Arrivals

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Arrivals (items started) |
| **Affected by Filtering** | Yes |

This overview widget shows the total number of items started in the selected date range, together with the average number started per day.

![Total Arrivals](../assets/features/metrics/totalArrivals.png)

The trend indicator compares the selected date range against the immediately preceding period of the same length.

Use the **View Data** button to list the items started in the selected range. For day-level detail and batching patterns, use the [Arrivals Run Chart](flow-metrics.html#arrivals-run-chart).

## Status Indicator

Although the widget displays only started items, its status is based on the same started-versus-closed balance logic used elsewhere in Lighthouse.

| Status | Condition |
|---|---|
| 🔴 Act | No System WIP Limit is configured, *or* started count exceeds closed count by more than 5%. |
| 🟡 Observe | Closed significantly exceeds started (process may be starving). |
| 🟢 Sustain | Started and closed are balanced (within 5% or an absolute difference of less than 2). |

# Feature Size Percentiles

|--------------|-------------------------|
| **Applies to** | Teams and Portfolios |
| **Flow Metric** | Feature Size |
| **Affected by Filtering** | Yes |

This overview widget shows the 50th, 70th, 85th, and 95th percentiles of feature size for completed features in the selected date range. Feature size is measured as the number of child work items linked to each feature.

![Feature Size Percentiles](../assets/features/metrics/featureSizePercentiles.png)

The trend indicator compares the selected date range against the immediately preceding period of the same length. Its direction is derived from the 50th percentile, while the tooltip shows a per-percentile breakdown in `previous → **current**` format.

Use the **View Data** button to list the Features the percentiles are based on: the Features closed in the selected date range, with their size.

{: .note}
On a Team, the size of a Feature is the Team's share of it: only the Team's own Work Items under the Feature are counted. See [Feature Size on a Team](portfolio-features.html#feature-size-on-a-team).

{: .note}
The displayed percentiles summarize historical feature sizes, but the status indicator evaluates your currently active features against the 85th and 70th percentile thresholds derived from those same historical sizes.

## Status Indicator

| Status | Condition |
|---|---|
| 🔴 Act | At least one active (To Do or In Progress) feature has more child items than the 85th percentile size of completed features. |
| 🟡 Observe | No feature exceeds the 85th percentile, but at least one active feature has more child items than the 70th percentile size — it may grow further. |
| 🟢 Sustain | All active features are at or below the 70th percentile size, or no historical size data is available yet. |

{: .note}
If no active features exist, the status defaults to **Sustain**.
