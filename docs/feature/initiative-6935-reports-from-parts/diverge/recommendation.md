# Recommendation: initiative-6935-reports-from-parts (DIVERGE, rev. 1, text corrected by the host after review round 2)

> **Replaced on 2026-12-23.** The maintainer chose one new report type with parts the user picks and orders, and templates such as a
> Daily, instead of the two fixed types recommended below. See R9 to R13 in `../feature-delta.md`.

Inputs: `job-analysis.md`, `competitive-research.md`, `options-raw.md`, `taste-evaluation.md`. Scores are desk estimates.

## Decision for DISCUSS

Proceed in two steps. **First**: two more report types [new], Charts and Daily, with parts we chose in an order we chose.
Charts serves PowerPoint and management decks: its PDF has one part per page [new]. Daily serves the meeting: live mode goes
through its item list [new] item by item. Every part is stored with its own settings from the start. **Later, only if
people ask for it**: users add, remove and reorder parts themselves. This assumes that Charts and Daily, with ticks and
settings, cover most of what people need at first.

## Recommended: fixed report types first, on parts that carry their own settings [new] (3.45, not ranked)

**This is not the top score, and we say why.**
- The top score is a fixed report type for each question, with the settings on the type: 3.55.
- The direction where users put parts together themselves scores 3.25.
- In the first step, the user gets almost what the top score describes: the same two types, with our parts in our order. The
  difference is where settings live: per part here, per report there. We charged one point of feasibility for it, so 3.45.
  That point is a guess; if #6707 stores settings per part anyway, the extra cost may be close to nothing.

The reason that carries it: **#6707 needs it anyway.** It gives each now and then metric its own choice of numbers, which is a
setting on a part. The top score has one switch for the whole report ("two or all measures"), so it does not fully deliver
#6707.

Two smaller reasons:
- A daily may want the same kind of part twice, as in E1 (the oldest items, later the blocked ones). Whether ours does is open.
- Moving later leaves two places for settings, one on the report and one on the part. It does not force a conversion of stored
  reports: ADR-219 allows adding values, and an absent one can fall back to the report's setting.

**This departure needs the maintainer's yes**; see D3.

The maintainer asked for something "more generic" and for parts that can be configured. The first step gives the settings.
It does not give free combination, and it is **close to the second choice below** in what a user sees.

### What a part is

| Kind of part | Settings in the first step | In live mode (#6687) |
|---|---|---|
| Now and then metric | Which numbers to show; new reports show two | One step |
| Chart from the Metrics tab | On or off. One time range for the whole report | One step |
| Item list [new] | Which items (in progress, blocked, stale), ordered by, how many, which details | The list, then one step per item; can be switched off |

The Epic text of #6299 has ready-made selections driven by a question. Charts and Daily take their place in the first step;
a selection for another question would be a further type or a further set of ticks. DISCUSS decides whether that is enough.

### The six questions

| Question | Answer |
|---|---|
| a. Live mode | Part by part, and item by item inside a list |
| b. Details of a list | A setting of the list: the fields to show. Not a part of its own, because it would depend on the list beside it |
| c. Start | Pick Charts or Daily. Both open filled in; name and time range have defaults. No empty start in the first step |
| d. Decks | Charts prints one part per landscape page, with title, time range and day. In a PDF a list is a count and a link back |
| e. Existing reports | A metric without settings is read as "show all numbers", so every existing report looks as today. No Then value is touched |
| f. Frozen numbers | Items open from Now, which is worked out on every read, never from Then. Where Then is clicked, the report says it was kept as numbers only |

### Which Epic brings what

| Epic | Ships | For the daily | For the deck | Alone worth it for |
|---|---|---|---|---|
| #6707 | Choice of numbers per now and then metric. Items open from Now. Notes can be printed. Order stays fixed | nothing yet | A shorter Then & Now PDF, with notes | people who show too many numbers (E3) |
| #6299, first | **Charts** report: tick charts, one time range, PDF with one part per landscape page | nothing yet | **The main gain** (E6, R7) | people who build management decks |
| #6299, then | **Daily** report: the Work Item Aging chart and the ten oldest Work Items, with a choice of details | Read from top to bottom on a shared screen | nothing more | a Team without live mode |
| #6687 | Full screen, key press, timer. The item steps, their switch and the large view of one item | **The main gain** (E1, E2) | Present instead of making slides | dailies, reviews, a hallway screen |
| None of the three | Adding, removing and reordering parts; an empty start; charts or lists inside a Then & Now report | | | the later step below |

Switching parts off by ticks exists today and stays. A user-set order would be new behaviour: the report sorts its metrics
into a fixed order each time it is drawn
(`Lighthouse.Frontend/src/pages/Common/Reports/panels/reportPanelRegistry.ts:104-108`).

### What decides the later step

Build it as its own Epic when, after #6299 is out, **two people from different organisations** ask for a combination or an
order that Charts and Daily cannot give. The number is a suggestion for DISCUSS. If only new questions come up, add a type
instead. If neither happens, stop: the first step is a complete product.

## Copying one chart as a picture [new]

This may be the cheapest help for PowerPoint. A PDF page still has to be cut into a slide. One chart on the clipboard does
not. Power BI does this, with the title, the time stamp and a link in the caption.

| | |
|---|---|
| Where it could go | On every chart of the Metrics tab, before any report exists. Later on chart parts too. It fits as the first Story of #6299 or as a Story on its own |
| What it takes, way 1 | Turn the drawn chart into an image in the browser, with title, time range, day and typeface drawn in. No licence cost. Whether every chart comes out right is not known; try it on two charts first |
| What it takes, way 2 | The paid package of the chart library, which has image export. A licence cost, and charts must change to its components |
| Limit | Browsers allow copying only on a secure (https) address or on localhost. Others need "save as file" (known in general, no source checked) |
| Already there | The item table copies to the clipboard today (`Lighthouse.Frontend/src/components/Common/DataGrid/DataGridToolbar.tsx:116`), with Premium only (`:89-92`) |

It does not replace a Charts report: one picture is not a set over the same time range to use again next month.

## Costs seen in the code

- **Loading data for charts.** Many charts only draw what they are given; the Work Item Aging chart is one. What is tied to
  the Metrics tab is the loading and the wiring around them (`BaseMetricsView.tsx`, `widgetNodes.tsx`). A report needs its
  own.
- **Printing charts changes ADR-245.** Decision 2 limits the print page to three reads (report, Team, Portfolio), and a test
  guards that. Charts need more reads, and the page must then wait for them too. That is a change of a decision.
- **Fields the user picks for a list are new work.** The list shows one additional field today, the one set as the estimate.
  Others are stored, but the user cannot pick them for the list. Community has one additional field per connection.

## The case against this recommendation

1. **It departs from the top score** by 0.10, to prepare for a wish no user has voiced. If the later step never comes, part
   of that cost was wasted. #6707 still uses it.
2. **It is less generic than asked.** Someone who wants blocked items before the chart has to wait.
3. **The tool a customer built has no chart, and says why each item is there.** The Daily says it only through order and
   details. If the reason is what they value, it is weaker than what they have until Signals (#5935) arrives.
4. **The deck gain rests on a PDF.** Nobody has confirmed that a PDF page is what deck builders want.

## The scored directions

### A fixed report type for each question, with the settings on the type [new] (3.55, top score)
- **Why it scores well**: one new idea, the least to build, serves the same user evidence.
- **Core trade-off**: the parts and their order are ours; the same kind of part twice needs special handling.
- **Key risk**: it does not fully deliver #6707, and a later move to settings per part leaves two places for settings.
- **Hire when**: we are sure users will never put parts together themselves.

### Users put parts together themselves from the start [new] (3.25)
- **Why it scores well**: serves decks, daily and fewer numbers, and new combinations need no release.
- **Core trade-off**: two new ideas, and more to build before the first report with a chart.
- **Key risk**: nobody uses the freedom.
- **Hire when**: people already name combinations we cannot foresee.

### Adding a chart or list to a report from the Metrics tab, as it looks at that moment [new] (3.05)
- **Why it scores well**: starts from what is on the screen; close to taking a screenshot.
- **Core trade-off**: to change a part, the user goes back to where it came from. Weak for the daily.
- **Key risk**: every chart's choices must be storable.
- **Hire when**: decks are the only use that counts.

Fourth: keeping any part's answer as of a day [new] (2.95). Removed by a limit: one shared set of items for the whole report
[new], and pages that hold parts [new].

## Dissent: settings on the type, nothing prepared (3.55)

This is the top score. It would be right if the later step is unlikely: it gives the user the same first release for less. We
decline it because #6707 already puts settings on single metrics. We would change our mind if DESIGN shows that settings per
part cost much more than one point of feasibility.

**Cheapest test**: show a sketch of Daily and of Charts to the customer and to two people who asked for charts. Ask what they
would change. If nobody changes parts or order, the later step can be dropped now.

## Decisions for the requester

**D1. Are Charts and Daily two report types or one?** Without Premium, a Team or Portfolio may have one report per type.

| Direction | Effect without Premium |
|---|---|
| Two types (recommended) | One Then & Now, one Charts, one Daily. They do not push each other out |
| One type for both | One Then & Now, and **either** Charts **or** Daily |
| Users put parts together themselves | As "one type", unless the count rule changes |
| Added from the Metrics tab | As "one type" |
| Kept answers | One report in all, because Then & Now is the same type |

Two types gives more away for free. It follows the rule set for Epic 5878, that the limit grows with each type (D57).

**D2. Copying a chart as a picture**: before the Charts report, together with it, or not now? Suggested: try it on two charts
first, then decide. If yes: free, or Premium like copying the item table?

**D3. Accept the departure from the top score?** Settings are stored per part (3.45, not ranked) instead of per report (3.55).
The gap is 0.10, and one point on one criterion either way changes the order. **Open: the maintainer has not answered yet.**

## Open for DISCUSS

1. Which two numbers does each now and then metric show by default? Epic #6707 holds a proposal for four of the five metrics;
   Arrivals is missing.
2. Is the time range rolling ("last 30 days") or fixed? A daily needs rolling; a deck may need fixed.
3. Does the Daily carry a second list for blocked items? An old and blocked item would appear twice.
4. Is data as of the last update fresh enough for a daily? Show that time on the report in any case.
5. What does a list with no items show, and does live mode skip it?
6. What is a part based on: only the time range, or also item types and a filter? #6707 leaves it open, and it changes the size.

## For the requester

**Recommended: two steps.**
- **First**: two more report types [new], Charts and Daily. We choose their parts and the order. You tick parts on and off
  and change their settings.
- **Later, only if people ask**: users add, remove and reorder parts themselves. None of the three Epics brings that.

**What the first step gives.**
- **Charts, for PowerPoint and management decks**: pick charts and one time range. The PDF has one part per page [new].
- **Daily**: the Work Item Aging chart, then an item list [new]. It starts with the ten oldest Work Items. You can change which
  items, how many, the order and the details.
- **Live mode** goes part by part. In the item list it goes item by item.
- **Now and then reports** look the same until you change them. Items open from Now, not from Then, because Then was kept as
  numbers only.

**Limits.** Charts and lists are only in the two new types, not in a now and then report. The order is fixed. This is less
generic than you asked for. Inside, each part keeps its own settings, so the later step stays possible.

**The Epics keep their order.**
- #6707: choose the numbers of each metric, open the items behind Now, print notes. A small step.
- #6299: Charts first, then Daily. The main gain for decks.
- #6687: full screen, one step at a time. The main gain for the daily.

**How sure we are.** The scores are desk estimates. The top score is the second choice: the same two report types, with
nothing prepared for later (3.55). Ours has 3.45, scored afterwards and not ranked; one point either way changes the order.
We prefer ours because #6707 needs settings on single parts anyway. Putting parts together freely from the start scored 3.25: no user has asked
for it.

**What you should know.**
- The customer's tool has no chart and says why each item is there. The Daily shows only the order and the details you pick.
- Showing additional fields of your choice in a list is new work. So are loading and printing charts outside the Metrics tab.

**Your decisions.**
1. **Two report types or one for Charts and Daily?** Without Premium, a Team can have one report per type. With one type, a
   Team would have to choose between Charts and Daily. We suggest two.
2. **A button that copies one chart as a picture [new]?** It may be the cheapest help for PowerPoint, and it works without
   any report. We suggest trying it on two charts before #6299 starts. If yes: free or Premium?
3. **Is it fine that we do not take the top score?** We suggest yes, for the reason above.

**Next.** Show a sketch of both reports to the customer and to two people who asked for charts. If nobody wants to change the
parts or the order, drop the later step.
