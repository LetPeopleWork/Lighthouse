---
title: Metrics
layout: home
parent: Reports
nav_order: 2
---

The Metrics tab shows every chart Lighthouse has for a Team or Portfolio. For a review or a regular meeting you often need only a few of them, in a fixed order, over the same number of days each time.

A **Metrics** report holds exactly the charts you pick, one below the other. It is always up to date: every time you open it, it covers the most recent days up to today. Unlike a [Then & Now](./thenandnow.html) report, it freezes nothing.

- TOC
{:toc}

# Creating a Metrics Report

On the Reports tab, click **Create Report**. The wizard has three steps:

1. **Type**: choose *Metrics*.
2. **Start**: say how many days back the report reaches. It starts with 90 days and always ends today. You can enter 1 to 3650 days.
3. **Sections**: pick the charts. A new report starts without any, and the step says "No sections yet". Click **Add sections** to open the list. It has the same groups as the Metrics tab, and you can search it. **Add** puts a chart at the end of the report, and **Done** closes the list.

You can add the same chart more than once. A chart that is there already reads "in report". Move a chart up or down with its arrow buttons, and take it out with the **✕** at the end of its row. The report cannot be created while it has no section.

The report's name follows the days, for example "Metrics, last 90 days", until you type your own.

If you go back and choose another Type, the wizard starts anew with that Type. Only your choice for the [notes](./reports.html#notes) is kept.

## The Charts You Can Pick

The list offers the large charts of the Metrics tab, in your own [terminology](../settings/terminology.html):

| Group | Charts |
|---|---|
| **Flow Metrics** | Cycle Time Scatterplot, Work Item Aging, Work Items Completed, Work Items In Progress Over Time, Work Items Total Work Item Age Over Time, Work Items Started, Simplified Cumulative Flow Diagram, Load Balance Matrix, Cumulative Time per State, Blocked Over Time |
| **Predictability** | Predictability Score, Percentiles Over Time, Within SLE Over Time, PBC Over Time, and the Process Behaviour Charts for Throughput, Arrivals, Work In Progress, Total Work Item Age, Cycle Time and Features Size |
| **Features** | Work Distribution, Features Size, Estimation vs. Cycle Time |

The Process Behaviour Chart for Features Size is not offered for a Team. What each chart shows and how to read it is described under [Metrics](../metrics/metrics.html).

# Reading the Report

Under the report's name, one line says which days the report covers and when Lighthouse last updated the data, for example "Last 90 days, 5 Jul to 2 Oct 2026" and "Data updated 2 Oct 2026, 09:14". The charts follow at full width, in the order you gave them.

Each chart loads on its own when you scroll near it. If one cannot be loaded, only that section says so and offers a retry; the others still show.

The report uses today's data and today's settings of the Team or Portfolio. The same report can therefore show different numbers tomorrow. If you need numbers that stay as they were, create a [Then & Now](./thenandnow.html) report.

# What Is Different from Other Reports

- A Metrics report **cannot be edited** once it exists. To change its charts or its days, create a new one and delete the old one.
- It **cannot be exported as a PDF**. On the [Reports page](./reports.html#the-reports-page), **Export PDF** is held back while a Metrics report is among the selected ones, and its hint says which report to unselect.
- It is created for **one Team or Portfolio at a time**. *Create reports* on the Reports page does not offer it.

You can add [notes](./reports.html#notes) to it, and [delete](./reports.html#deleting-a-report) it, like any other report.
