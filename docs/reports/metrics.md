---
title: Metrics
layout: home
parent: Reports
nav_order: 2
---

The Metrics tab shows every chart Lighthouse has for a Team or Portfolio. For a review or a regular meeting you often need only a few of them, in a fixed order, over the same number of days each time.

A **Metrics** report holds exactly the charts you pick, one below the other. It is always up to date: every time you open it, it covers the most recent days up to today. Unlike a [Then & Now](./thenandnow.html) report, it freezes nothing.

![A Metrics report](../assets/features/report_metrics.png)

- TOC
{:toc}

# Creating a Metrics Report

On the Reports tab, click **Create Report**. The wizard has three steps:

1. **Type**: choose *Metrics*.
2. **Start**: say how many days back the report reaches. It starts with 90 days and always ends today. You can enter 1 to 3650 days. You can also [start from a template](#starting-from-a-template).
3. **Sections**: pick the charts. A new report starts without any, and the step says "No sections yet". Click **Add sections** to open the list. It has the same groups as the Metrics tab, and you can search it. **Add** puts a chart at the end of the report, and **Done** closes the list.

You can add the same chart more than once. A chart that is there already reads "in report". Move a chart up or down with its arrow buttons, and take it out with the **✕** at the end of its row. The report cannot be created while it has no section.

## Starting from a Template

On **Start**, *Start from* offers three templates and **Empty**. A template fills in the number of days, the sections and the report's name. Choosing another one replaces all three without asking. You can change everything afterwards, and the report does not remember which template it started from. There is no *Start from* when you edit a report.

| Template | Days | Sections |
|---|---|---|
| **Daily** | 30 | Work Item Aging with the SLE line and a list of the 5 Work Items with the highest SLE Risk; Blocked Over Time as a list only, longest blocked first; Work Items In Progress Over Time with the WIP limit line; Work Items Completed |
| **Are we predictable?** | 90 | Cycle Time Scatterplot with the SLE line; Within SLE Over Time (30 days); the Process Behaviour Charts for Throughput and Cycle Time; Predictability Score |
| **How are we doing?** | 90 | Work Items Completed; Work Items Started; Cycle Time Scatterplot; Cumulative Time per State; Work Items Total Work Item Age Over Time; Work Distribution; above the first level also the Process Behaviour Chart for Features Size |

Percentile lines are 50% and 85%. Above the first level there is no SLE Risk, so the list of Work Item Aging holds the 5 oldest items, and Blocked Over Time lists the names only. A chart the level does not have is left out.

## Creating a Metrics Report for Several Units

With **Create reports** on the [Reports page](./reports.html#creating-reports-for-many-teams-and-portfolios) (Premium), you set up one Metrics report and create it on every unit you pick. Each gets the same days, sections, titles, settings, lists and notes choice.

You pick the units last, so the wizard offers only what every level you may create on has. These need one particular unit and are not offered there: your own Cycle Times, additional fields as list columns, **Size against** and **Filtered Throughput**. You can change these later by editing each report. A unit that is refused is named with the reason, and the others are still created.

## A Title and Settings for Each Section

Every row of **Sections** has a settings button. It opens the section's settings under the row, one section at a time.

![The settings of a section](../assets/features/report_metrics_sections.png)

- **Title**: a title of your own, at most 200 characters. It stands on the report page and in the PDF instead of the chart's name. Leave it empty to use the chart's name.
- **Settings**: the charts below can be told what to show. All other charts have a title only.

| Chart | Settings | A new section starts with |
|---|---|---|
| Cycle Time Scatterplot | **SLE line**, **Percentiles** (50%, 70%, 85%, 95%), **Hide outliers**, **Cycle Time** (the default or one of your own) | SLE line on, the percentiles of the Metrics tab, outliers hidden, the default Cycle Time |
| Work Item Aging | **SLE line**, **Percentiles**, **Percentile lines from** (Cycle Time or Work Item Age), **Pace percentiles** | SLE line off, percentile lines from Cycle Time, no pace percentiles |
| Features Size | **Percentiles**, **Size against** (Estimate, Cycle Time or Closed Date), **States** (To Do, In Progress, Done) | Estimate where estimates are set up, otherwise Cycle Time; Done only |
| Work Items Completed, Predictability Score, Process Behaviour Chart for Throughput | **Filtered Throughput** | All Work Items |
| Work Items In Progress Over Time | **WIP limit line** | On |
| Simplified Cumulative Flow Diagram | **Trend line** | On |
| Cumulative Time per State | **Cycle Time** (the default or one of your own) | The default Cycle Time |
| Percentiles Over Time | **Percentiles of** (Work Item Age, or Cycle Time over 30, 60 or 90 days) | Cycle Time over 30 days |
| Within SLE Over Time | **Horizon** (30, 60 or 90 days) | 30 days |
| PBC Over Time | **Measure** | Throughput |

**Filtered Throughput** is offered only with a Premium license and when a forecast filter is set up. If the license or the filter is gone later, the section says so in place of the chart. A list under a chart set to it holds only the filtered Work Items.

When the same chart is in the report more than once and has no title, its name says what tells the copies apart, for example "Cycle Time Scatterplot (Lead Time)". Copies that do not differ are numbered.

The report's name follows the days, for example "Metrics, last 90 days", until you type your own.

If you go back and choose another Type, the wizard starts anew with that Type. Only your choice for the [notes](./reports.html#notes) is kept.

## A List of the Items Behind a Chart

A section can show a list of the Work Items behind its chart, under the chart or instead of it. In the section's settings, turn **Show list** on. One of **Show chart** and **Show list** always stays on.

| Chart | The list holds |
|---|---|
| Cycle Time Scatterplot, Work Items Completed, their Process Behaviour Charts, Estimation vs. Cycle Time | Work Items finished in the range |
| Work Item Aging | Work Items in progress today |
| Work Items In Progress Over Time, Work Items Total Work Item Age Over Time, their Process Behaviour Charts | Work Items in progress on any day of the range |
| Work Items Started and its Process Behaviour Chart | Work Items started in the range |
| Simplified Cumulative Flow Diagram, Work Distribution | Work Items started or finished in the range |
| Features Size and its Process Behaviour Chart | Features |
| Blocked Over Time | Work Items blocked today |

The other charts have no list.

- **Columns**: ID, Name, Type, State, Tags, your additional fields, and what the Work Item dialog of that chart shows, such as Cycle Time, Work Item Age, SLE Risk, Blocked since, Size or Forecast. The Forecast column says the date with the highest probability, and that probability. A column of a deleted field is left out, and so is SLE Risk without an SLE: a list ordered by it is then ordered by Work Item Age, and a list left without columns shows the Name.
- **Order by**: one of the picked columns, and what comes first. Items without a value come last either way.
  - Numbers, such as Cycle Time, Work Item Age, SLE Risk, Size or Estimate: **Highest first** or **Lowest first**.
  - Dates, such as Started, Closed, Blocked since or Forecast: **Latest first** or **Earliest first**.
  - Text, such as ID, Name, Type, State, Tags or Parent: **Z to A** or **A to Z**.
  - Your additional fields: **High to low, Z to A** or **Low to high, A to Z**.
- **Show**: **All**, or **First** 1 to 500.

A new list starts with name, state and the chart's own measure, the 10 largest or longest first. The measure of Simplified Cumulative Flow Diagram and Work Distribution is the Cycle Time. For Blocked Over Time that is the Work Item blocked the longest.

The line above the table says how many items are shown and in which order, for example "5 of 23 Work Items, highest SLE Risk first", "5 of 23 Work Items, earliest Blocked since first" or "5 of 23 Work Items, by Name, A to Z". It also says how many items you may not open. If nothing matches, it says "No Work Items match".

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

No chart has switches, selectors or clickable legends in a report: each shows what its section is set to and names it where the Metrics tab has its selector, for example "90 days" or "Filtered Throughput". Legends only say what is drawn. Where the Cycle Time Scatterplot hides outliers, a line says how many, for example "3 outliers are not drawn on the chart." If a section cannot show what it is set to, for example because its Cycle Time was deleted, it says so once, in place of the chart and its list.

Each chart loads on its own when you scroll near it. If one cannot be loaded, only that section says so and offers a retry; the others still show.

The report uses today's data and today's settings of the Team or Portfolio. The same report can therefore show different numbers tomorrow. If you need numbers that stay as they were, create a [Then & Now](./thenandnow.html) report.

# Editing a Metrics Report

[Open the report for editing](./reports.html#editing-a-report) from its page or from its row. The wizard opens on **Sections**, with everything as it is stored. You can add, remove and move charts, choose whether the notes are printed, and change the name. Click **Back** to change how many days back the report reaches. The **Type** is locked.

- The name stays as it is when you change the days. If it says "Metrics, last 90 days" and you now want 30, change the name too.
- A chart you remove is gone from the report. You can add it again at any time.
- If you only change the name, the days and the charts stay as they are.

The report shows the new days and charts as soon as you save. Everyone who opens it sees them, because the report is shared.

# The Report as a PDF

Click [**Export PDF**](./reports.html#export-pdf) on the report, or the PDF icon in its row. The PDF holds what the report shows, laid out for paper:

- **Two charts per page** on upright A4 or Letter paper, in the order of the report. A chart is never split: if it does not fit whole, it moves to the next page. The report's name stands above the first chart.
- **A list** stands under its chart, or alone under the section's title. A short list shares the page; a long one goes on to the next page and repeats its header row. A row is never split.
- **The notes** right after the last chart, when the report is set to print them.
- **The line at the top of every page** names the days, for example "Last 90 days, 5 Jul to 2 Oct 2026".

Lighthouse asks for every chart again when you export, so the PDF shows the numbers of that moment, also when the report has been open for a while. Every chart is printed as it looks when you open the report: what you hid or switched in a chart on screen does not change the PDF. Every chart is printed with the title and settings of its section.

If a chart cannot be loaded, or lacks something it is drawn with, such as the blackout periods, no PDF is made, rather than one with a gap. The message names the charts, for example "Work Distribution and Work Item Aging could not be loaded, so no PDF was made.", and **Retry** asks for them again.

# What Is Different from Other Reports

- It freezes nothing: it always shows today's data.

You can add [notes](./reports.html#notes) to it, and [delete](./reports.html#deleting-a-report) it, like any other report.
