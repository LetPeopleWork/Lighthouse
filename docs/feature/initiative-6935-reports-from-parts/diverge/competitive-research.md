# Competitive research: initiative-6935-reports-from-parts (DIVERGE)

Done directly with web search and page fetches on 2026-12-23; no researcher was dispatched. No product was tried.
No customer, person or project name went into any search.

**How each source was read**
- **Full**: the page text came back whole and was read.
- **Extract**: the page was fetched, but the tool returned quotes from it, not the whole page.
- **Summary**: only a search result summary was seen. Treat as a lead, not as a fact.

## 1. Products

| Product | Same job, how | Does well | Falls short for this job | What it assumes about people | Read |
|---|---|---|---|---|---|
| [Azure DevOps dashboards](https://learn.microsoft.com/en-us/azure/devops/report/dashboards/widget-catalog) | A dashboard holds widgets. Each kind has its own configuration dialog; *Query Results* is "A configurable tile that lists the results of a shared query" | One idea holds charts and lists; each kind brings its own settings | Which items a list shows lives outside the widget, in a shared query. The page describes no way to step through items | Somebody writes and keeps the query first | Full |
| [Grafana playlists](https://grafana.com/docs/grafana/latest/visualizations/dashboards/create-manage-playlists.md) | "A *playlist* is a list of dashboards that are displayed in a sequence", with an interval, Next, Back, Stop and Esc, and a kiosk mode | Presenting is a function over things that exist already, by timer or by hand | The unit is a whole dashboard; the page mentions no stepping inside one | Watched from a distance, not discussed item by item | Extract |
| [Power BI, export to PowerPoint](https://learn.microsoft.com/en-us/power-bi/collaborate-share/end-user-powerpoint) | "Each page in the Power BI report becomes an individual slide". Each page is one image. The deck carries "Last data refresh", "Downloaded at" and a link back | A direct answer to the deck use, dated and linked | Someone has to lay out pages; a page is a picture and cannot scroll | People design pages as they design slides | Full |
| [Power BI, copy a visual as an image](https://learn.microsoft.com/en-us/power-bi/visuals/power-bi-visualization-copy-paste) | One visual goes to the clipboard with a caption: link, report title, time stamp, filters in words | The smallest unit people take into a deck is one chart, and its date travels with it. The page warns that long tables are cut off | Nothing for a live meeting | People already have a deck and need one picture | Full |
| [Jira stand-up](https://support.atlassian.com/jira-software-cloud/docs/run-a-standup-meeting-in-jira/) | Goes person by person: a list of team members, a two-minute countdown for the speaker, the board filtered to that person | One key moves the meeting on; needs no set-up | Goes by person, not by Work Item. This is the status round the job wants to leave | A daily is people reporting | Extract |
| [Notion views](https://www.notion.com/help/views-filters-and-sorts) | "Show or hide database properties for each view"; one item opens beside the list, in the centre or as a full page | Which details show is a setting of the view; opening one item is a way of looking, not another block | No flow metrics; the page mentions no presenting | People tune a view once and share it | Extract |
| [Airtable, record review layout](https://support.airtable.com/docs/interface-layout-record-review) | A list on the left; the chosen record's details on the right, with a choice of fields | Close to "a list, then its details, choosing what to see" | The fetch failed | People work through records one by one | Summary |
| [Metabase X-rays](https://www.metabase.com/docs/latest/exploration-and-organization/x-rays) | The tool makes a set of charts by itself; "Save this" makes it a dashboard | Something to look at before any choice | It guesses from data types, not from a question | People recognise what they want faster than they can specify it | Extract |
| **Not obvious**: [Jupyter notebook to slides](https://nbconvert.readthedocs.io/en/latest/usage.html) | Each cell gets a slide type: "Slide," "Sub-Slide", "Fragment", "Skip", "Notes" | One document is both the page to read and the talk. Each cell says how it behaves when presented, so a cell can be a step inside another | Every cell must be marked by hand | The author plans the talk | Extract |
| **Not obvious**: a screenshot pasted into PowerPoint | Crop, paste, type the date by hand (habit recorded in `job-share-numbers-outside-lighthouse`) | Free, works with every chart today | Undated, blurry, done again every month | The deck exists already | From `jobs.yaml` |

[Tableau stories](https://help.tableau.com/current/pro/online/en-us/stories.htm) (extract): a story is "a sequence of
visualizations"; each sheet in it is a story point. It is the same shape as an ordered list of parts, shown one at a time.

On what to open a daily with: a [Scrum.org article](https://www.scrum.org/resources/blog/want-be-more-predictable-do-these-two-things-every-day)
and a [Jira aging app](https://marketplace.atlassian.com/apps/3751717248/work-item-aging-for-jira) came up in a search whose
summary says to start with the oldest work and read age against the team's own percentiles (**summary** only, pages not
opened). This agrees with E1 and is not independent proof.

## 2. What the pages have in common

1. **One container, several kinds of block, settings per kind** (Azure DevOps). It is the common shape, not the only one.
2. **Presenting is a function over existing content** (Grafana, Tableau, Jupyter), not another place to build things.
3. **None of the pages read shows one tool stepping through charts and then through the items of a list.** Absent from
   the pages read; not verified absent elsewhere. Jupyter comes closest, because a cell can be a step below another one.
4. **Which details of an item show is a setting of the list or view** (Notion; Airtable from a summary). None of the
   pages read makes the details a block of their own.
5. **The deck use has two answers**: whole pages as pictures, or one chart as a picture with its date and link.

## 3. Facts from our own code that bear on the options (read 2026-12-23)

Frontend paths start at `Lighthouse.Frontend/src/`, backend paths at `Lighthouse.Backend/Lighthouse.Backend/`.

| # | Fact | Where |
|---|---|---|
| C1 | Only **Then** is frozen. Now is worked out again on every read, from the same service as the Metrics tab. | `Modules/Reports/Application/ThenAndNowTemplate.cs`, `LeafUnitReportMetricSeries.cs` |
| C2 | A stored report holds "no Work Item ids, titles or people". | ADR-219, question 5 |
| C3 | Many charts only draw the data they are given, such as the Work Item Aging chart. What is tied to the Metrics tab is the loading and the wiring: one view loads the data, one function hands it to all widgets. Some choices, such as the filtered view of a chart, live only in that screen. | `pages/Common/MetricsView/BaseMetricsView.tsx`, `widgetNodes.tsx` (aging: lines 417-428) |
| C4 | The print page may read three things: the report, the Team and the Portfolio. That limit is a decision with a test behind it. Printing a live chart means widening it, and then also waiting for the added data. | `pages/Common/Reports/print/printReadPort.ts`, ADR-245 decisions 2 and 3 |
| C5 | The chart library's own image export needs a paid plan ([MUI X export page](https://mui.com/x/react-charts/export/), extract). We use the free package. | `Lighthouse.Frontend/package.json` line 34 |
| C6 | Items in progress can be asked for as of a past day, with the age they had then. | `API/TeamMetricsController.cs` (`GetCurrentWipForTeam`), `API/DTO/WorkItemDto.cs` |
| C7 | Without Premium, an owner may hold **one** report per report type, not two. | `Modules/Reports/Domain/ReportCapPolicy.cs` line 9 |
| C8 | The item list already has a starting set of columns and a sort per situation: in progress, aging, blocked, stale. Of the additional fields it shows only the one set as the estimate. | `components/Common/WorkItemsDialog/workItemsDialogContexts.ts`, `Services/Implementation/EstimateNormalizer.cs` line 96 |
| C9 | Metrics are sorted into a fixed order each time a report is drawn, whatever order they were ticked in. | `pages/Common/Reports/panels/reportPanelRegistry.ts` lines 104-108 |
| C10 | Copying a table to the clipboard exists; copying a chart does not. | `components/Common/DataGrid/DataGridToolbar.tsx` line 116 |
