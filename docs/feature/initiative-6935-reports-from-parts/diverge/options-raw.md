# Options (raw): initiative-6935-reports-from-parts (DIVERGE)

This file only describes. Scoring is in `taste-evaluation.md`.

## How might we

How might we help a person put the few flow facts a group needs for a decision in front of that group, in the right order?

## Ideas per lens (probabilities are stated estimates, not measurements; each lens sums to 1)

| Lens | Candidates |
|---|---|
| Substitute | kinds of part, each with its own settings 0.60; one written document with charts in the text 0.25; pages with places to fill 0.15 |
| Combine | chart, list and item details all read from one shared set of items 0.20; report and Metrics tab become one screen 0.30; report and notes in one flow 0.50 |
| Adapt | a dashboard grid 0.65; each block says how it behaves when presented (notebook slides) 0.20; a playlist of whole reports 0.15 |
| Magnify | more choices per metric 0.60; every part can keep its answer as of a day 0.10; a list that fills the screen, item by item 0.30 |
| Put to other use | the same report as a hallway screen 0.55; as a hand-out for a new Team member 0.15; as slides 0.30 |
| Eliminate | no composing: one report type per question, settings on the type 0.45; no list, charts only 0.20; no report, present the Metrics tab 0.35 |
| Reverse | the user starts from a chart on screen and adds it to a report 0.20; the tool proposes the report 0.25; the user composes in a wizard 0.55 |

Quick extra ideas (sum 1): a shared "next" key that moves everybody's own browser 0.15; one long page that scrolls itself
0.45; the daily as a printed sheet 0.40.

## From lens to the six

Raw values of the six sum to 1.70; each is divided by that sum.

| Option | Lens candidate | Raw | Among the six |
|---|---|---|---|
| 1 | Substitute | 0.60 | 0.353 |
| 2 | Eliminate | 0.45 | 0.265 |
| 3 | Reverse | 0.20 | 0.118 |
| 4 | Combine | 0.20 | 0.118 |
| 5 | Substitute | 0.15 | 0.088 |
| 6 | Magnify | 0.10 | 0.059 |

Heads: settings by kind of part, and one report type per question. Tails (at most 0.2 in their lens): the other four.

## Shared by all six

- Data is as of the last update from the work tracking system. No option adds a new chart.
- Live mode is a function on a report. It opens full screen and moves on by key press or timer.
- Frozen Then values already stored are never changed.

---

### Option 1: Kinds of part, each with its own settings

**Core idea**: A report is an ordered list of parts. There are three kinds: a frozen comparison, a chart, an item list. The user opens a part's settings to change what that part shows.
**Key mechanism**: Every part is stored the same way: its kind plus the settings of that kind. The kind also says how many steps it has when presented: a comparison or a chart has one, a list has one per item.
**Key assumption**: People want to change single parts and combine them in ways we did not foresee.
**SCAMPER origin**: Substitute
**Closest competitor**: Azure DevOps dashboards
**name_origin**: coined (names the mechanism)
**stated_probability**: 0.353

| Question | Answer |
|---|---|
| a. Live mode | Part by part. A list opens as a whole, then goes item by item. A setting on the list turns the item steps off. |
| b. Details of a list | A setting of the list: which fields to show. The table uses them as columns; the item step shows the same fields large. |
| c. Start | A ready-made selection (Daily, Flow review) or empty. A ready-made one opens filled in; its settings are reached later. |
| d. Static use | Each part prints with title, range and day. A list prints as a count and a link back. One part per landscape page is possible. |
| e. Existing reports and Epics | Each ticked metric reads as a part without settings and looks as today. #6707: settings on comparison parts. #6299: chart and list kinds, ready-made selections. #6687: the steps. |
| f. Frozen numbers | The Then side offers no items and says why. The Now side opens its items, because Now is worked out on every read. |
| Without Premium (one report per type) | Charts and daily are one type: an owner has one of them. |

### Option 2: One report type per question, settings on the type

**Core idea**: Next to Then & Now stand two more report types: a Daily and a Charts report. Each has a fixed layout and one form.
**Key mechanism**: The product decides the parts and their order for each type. The user ticks parts on or off, as today. Settings such as "top 10 by age" belong to the report, not to a part.
**Key assumption**: A few questions cover what people need, and we can name them in advance.
**SCAMPER origin**: Eliminate
**Closest competitor**: the Jira stand-up (a fixed meeting tool)
**name_origin**: coined
**stated_probability**: 0.265

| Question | Answer |
|---|---|
| a. Live mode | The type decides. The Daily goes chart, then item by item. The other two go part by part. |
| b. Details of a list | A field choice in the Daily's form. |
| c. Start | The user picks the question. All ticks are set. |
| d. Static use | The Charts report has a print layout of its own, one chart per page. |
| e. Existing reports and Epics | Then & Now stays as it is and gets a "two or all measures" switch (#6707). #6299 adds Charts, then Daily. #6687 adds live mode per type. |
| f. Frozen numbers | Only the Daily lists items, and it holds nothing frozen. Then & Now lists none. |
| Without Premium (one report per type) | One Then & Now, one Charts and one Daily per owner. |

### Option 3: Add what is on the screen to a report

**Core idea**: Every chart on the Metrics tab and every item list has "Add to report". The report shows it as it looked: same chart, same choices, same columns, same sort.
**Key mechanism**: A part is the saved state of something that exists elsewhere. A report has no settings form; to change a part, the user opens it on the Metrics tab and saves it again.
**Key assumption**: People find what they want to show while they look at the data, not in a form.
**SCAMPER origin**: Reverse
**Closest competitor**: pinning a tile to a dashboard; the screenshot habit
**name_origin**: coined
**stated_probability**: 0.118

| Question | Answer |
|---|---|
| a. Live mode | Part by part. A list is one step, with its table on the screen. |
| b. Details of a list | The columns the list had when it was added. |
| c. Start | A chart the user is looking at. The first part is there after one click. |
| d. Static use | The report prints what was collected. The same button could put a chart on the clipboard. |
| e. Existing reports and Epics | Then & Now keeps its wizard. #6707 saves the measures shown at the moment of saving. #6299 adds "Add to report". #6687 presents the collection. |
| f. Frozen numbers | A list can be added only from a live number. A Then value has no list to add. |
| Without Premium (one report per type) | One collected report per owner, for charts or for the daily. |

### Option 4: One set of items that every part looks at

**Core idea**: The report first says which items it is about, for example "in progress, oldest ten". The chart, the list and the details all show that set. In live mode the current item is marked on the aging chart.
**Key mechanism**: One selection per report. Parts are views on it and have no selection of their own.
**Key assumption**: A report is about one group of items.
**SCAMPER origin**: Combine
**Closest competitor**: Airtable record review (known from a search summary)
**name_origin**: coined
**stated_probability**: 0.118

| Question | Answer |
|---|---|
| a. Live mode | Item by item from the first step. The chart stays on the screen and marks the item. |
| b. Details of a list | A part of their own, beside the chart, showing the current item. |
| c. Start | A choice of items: oldest, blocked, at risk against the SLE. |
| d. Static use | The chart with the set marked in it. |
| e. Existing reports and Epics | Then & Now stays outside this idea. #6299 would come first and bring the set; #6687 next; #6707 on its own. |
| f. Frozen numbers | A frozen metric has no set of items, so it cannot be a part here. |
| Without Premium (one report per type) | One Then & Now and one report on a set of items per owner. |

### Option 5: Pages that hold parts

**Core idea**: The user builds pages, as in PowerPoint. A page has a layout with one, two or four places, and each place takes a chart, a comparison or a list.
**Key mechanism**: The page is the unit for the screen, for live mode and for the slide. A page can repeat itself, once per item of a list.
**Key assumption**: People think in slides, and two facts side by side often belong together.
**SCAMPER origin**: Substitute
**Closest competitor**: Power BI report pages
**name_origin**: coined
**stated_probability**: 0.088

| Question | Answer |
|---|---|
| a. Live mode | Page by page. An item page repeats for each item. |
| b. Details of a list | A page layout for one item. |
| c. Start | A set of ready-made pages. |
| d. Static use | One page is one landscape sheet or one slide image. |
| e. Existing reports and Epics | Then & Now becomes one page or one page per metric. #6707 brings pages, #6299 charts in them, #6687 the presentation. |
| f. Frozen numbers | A frozen page has no item page behind it. |
| Without Premium (one report per type) | One report built from pages per owner. |

### Option 6: Every part can keep its answer as of a day

**Core idea**: Each part is a question, such as "Cycle Time over 90 days" or "ten oldest items". Its answer is either fresh or kept from a day the user chose. Then & Now is one question with one kept and one fresh answer.
**Key mechanism**: A "keep this answer" action on every part. For a list it keeps the rows as they were.
**Key assumption**: People need to go back to exactly what a group saw on a day.
**SCAMPER origin**: Magnify
**Closest competitor**: Power BI's export of current values
**name_origin**: coined
**stated_probability**: 0.059

| Question | Answer |
|---|---|
| a. Live mode | Part by part; kept answers carry their day. |
| b. Details of a list | The fields kept with the rows. |
| c. Start | A fresh report; the user keeps answers later. |
| d. Static use | The deck and the report show the same kept day. |
| e. Existing reports and Epics | Stored Then values become kept answers. #6707 brings keep and fresh, #6299 charts and lists, #6687 the presentation. |
| f. Frozen numbers | The rows are kept with the number, so both show the same day. For Then values stored without rows, no list exists. |
| Without Premium (one report per type) | One report per owner in all, because Then & Now is the same type. |

---

## Diversity check

| Option | Mechanism | Assumes | Cost sits in |
|---|---|---|---|
| 1 | settings stored on each part, by kind | people combine and change parts | part storage, settings form per kind |
| 2 | fixed layouts, settings on the type | the questions are known | one layout and form per question |
| 3 | saved screen state, no form | people choose while looking | making every chart's state storable |
| 4 | one shared selection, parts are views on it | a report is about one group of items | selection logic, chart marking |
| 5 | pages with places | people think in slides | layout editor |
| 6 | answers kept or fresh | people return to what was seen | keeping rows and names, new data rules |

**Where the probabilities sit**: the two heads hold 0.618 together. They differ in where settings live and who decides the
parts, so this is not one mechanism twice. Four options come from the tails, each with a mechanism neither head has.

## Merged or left out

- A document with charts in the text; report and notes in one flow: the notes of Story #6564 cover free text today.
- A dashboard grid: settings by kind of part, with positions added; the PDF and live mode need an order, not positions.
- Blocks that say how they behave when presented: taken into the kinds of part as "a kind says how many steps it has".
- A list that fills the screen: an answer to question a, used in both heads.
- No report, present the Metrics tab; report and Metrics tab as one screen: #6687 is a function of reports.
- The tool proposes the report: this is Signals (#5935), later.
- No list, charts only: drops the daily. A playlist of whole reports: a step above this question.
- A shared "next" key, a self-scrolling page, a printed daily sheet, a hand-out: other ways to show the same parts.
