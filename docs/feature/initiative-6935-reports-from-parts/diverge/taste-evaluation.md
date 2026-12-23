# Taste evaluation: initiative-6935-reports-from-parts (DIVERGE, rev. 1)

Input: the six options in `options-raw.md`. All scores are desk estimates. **Rev. 1 re-scored every option more strictly
after review. The ranking of the first two flipped.** Section 6 shows what changed.

## 1. Weights (unchanged since before the first scoring)

The default column of `nw-taste-evaluation`, as in Epic 5878, Story 6535 and Story 6564.

| DVF average | T1 Subtraction | T2 Concept count | T3 Progressive disclosure | T4 Speed-as-trust |
|---|---|---|---|---|
| 30% | 20% | 20% | 15% | 15% |

Concepts are counted beyond what all options share: reports, ticked metrics, live mode, choosing what a list shows.

## 2. Limits every option must meet

**Pass**: the mechanism meets the limit as described. **Fail**: it could only meet it by turning into another option. One
Fail removes the option.

| Limit | Source |
|---|---|
| (i) No second concept beside parts | R2 |
| (ii) One stored idea describes a frozen metric, a chart and an item list | the question of this wave |
| (iii) A chart, then the top X items in a chosen order | R3 |
| (iv) Each Epic is worth shipping alone, in the order #6707, #6299, #6687 | `request.md` |

| Mechanism | (i) | (ii) | (iii) | (iv) | Result |
|---|---|---|---|---|---|
| settings on each part, by kind | Pass | Pass | Pass | Pass | scored |
| one report type per question | Pass | Pass: a part stays a name, settings sit on the report | Pass | Pass | scored |
| saved screen state | Pass | Pass: a name plus the state it was saved with | Pass | Pass | scored |
| one shared set of items | Pass | **Fail**: a frozen metric was stored without items (ADR-219), so it cannot be a view on them | Pass | **Fail**: it needs #6299 before #6707, because the set of items first exists with #6299 | removed |
| pages that hold parts | **Fail**: a page is a second concept beside the part. With one part per page it is "settings on each part" | Pass | Pass | Pass | removed |
| answers kept or fresh | Pass | Pass | Pass | Pass | scored |

## 3. DVF (1 to 5 each; below 6 in total is out)

D counts what **users** showed or asked for: charts for decks (R7, E6), the daily (E1, E2), fewer numbers (E3). The
maintainer's wish for something more generic is not user evidence. It is weighed in `recommendation.md`, not here.

| Mechanism | D | F | V | Total | Average | Why |
|---|---|---|---|---|---|---|
| settings on each part, by kind | 4 | 3 | 3 | 10 | 3.33 | D: serves decks, daily and fewer numbers; combining freely adds nothing a user asked for. F: chart loading, print and list work, plus settings per part, adding and ordering. V: a new kind of part needs a release; a new combination does not, but nobody asked for one. |
| one report type per question | 4 | 4 | 3 | 11 | 3.67 | D: serves the same three. F: the same chart, print and list work, without composing; ADR-219 made a new type cheap. V: a new question needs a release. |
| saved screen state | 3 | 2 | 3 | 8 | 2.67 | D: good for decks (close to the screenshot habit), weak for the daily. F: every chart's choices must be storable; some live only in the screen today. V: no evidence either way. |
| answers kept or fresh | 2 | 2 | 3 | 7 | 2.33 | D: a dated deck gains; no voice asked to keep lists. F: needs stored rows and new rules for titles. V: no evidence either way. |

## 4. Taste scores

| Mechanism | T1 Subtraction | T2 Concept count | T3 Progressive disclosure | T4 Speed-as-trust |
|---|---|---|---|---|
| settings on each part, by kind | 3: order by hand, empty start, the switch for item steps and the field choice could all go | 3: two new ideas, settings on a part and putting parts together yourself | 4: a filled report first, the rest one step away | 3: several charts load at once |
| one report type per question | 3: the ticks per type and the field choice could go | 4: one new idea, a type per question; today there is one type | 4: pick the question, then the form | 3: same |
| saved screen state | 3: the wizard and "Add to report" stay side by side | 3: two new ideas, adding from the screen, and a part that no longer follows the screen | 4: one click, then a report must be picked or named | 3: same |
| answers kept or fresh | 3: the keep action and the mix of days could go, but then little is left | 3: two new ideas, a kept answer and several days in one report | 4: fresh first, keep later | 3: kept answers open at once, fresh ones load |

## 5. Scoring table

| Rank | Option | name_origin | DVF | T1 | T2 | T3 | T4 | **Weighted** |
|---|---|---|---|---|---|---|---|---|
| 1 | 2 One report type per question, settings on the type | coined | 3.67 | 3 | 4 | 4 | 3 | **3.55** |
| 2 | 1 Kinds of part, each with its own settings | coined | 3.33 | 3 | 3 | 4 | 3 | **3.25** |
| 3 | 3 Add what is on the screen to a report | coined | 2.67 | 3 | 3 | 4 | 3 | **3.05** |
| 4 | 6 Every part can keep its answer as of a day | coined | 2.33 | 3 | 3 | 4 | 3 | **2.95** |

- First: 1.10 + 0.60 + 0.80 + 0.60 + 0.45 = 3.55
- Second: 1.00 + 0.60 + 0.60 + 0.60 + 0.45 = 3.25
- Third: 0.80 + 0.60 + 0.60 + 0.60 + 0.45 = 3.05
- Fourth: 0.70 + 0.60 + 0.60 + 0.60 + 0.45 = 2.95

**The staged path in `recommendation.md` is not one of the six.** A reader sees fixed report types, but settings are stored
per part. Scored the same way it gets the first row's values, with feasibility 3 instead of 4:
1.00 + 0.60 + 0.80 + 0.60 + 0.45 = **3.45**. It was scored after the ranking was known, so it is not ranked.

## 6. How much the result can bear

One point is worth 0.10 in D, F or V, 0.20 in T1 or T2, and 0.15 in T3 or T4.

| Pair | Gap | Single-point changes that flip it |
|---|---|---|
| fixed types over settings per part | 0.30 | **None.** Two are needed. Example: concept count of settings per part 4 and its viability 4 give a tie at 3.55 |
| settings per part over saved screen state | 0.20 | None flips; one point on T1 or T2 of either gives a tie |
| saved screen state over kept answers | 0.10 | One point on T1, T2, T3 or T4 of either flips it; one point on D, F or V gives a tie |
| fixed types over the staged path (not ranked) | 0.10 | One point on T1, T2, T3 or T4 of either flips it; one point on D, F or V gives a tie |

**What changed from the first scoring.** Settings per part went from 3.75 to 3.25: T1 and T2 from 4 to 3, V from 4 to 3.
Fixed types went from 3.65 to 3.55: T1 from 4 to 3, D from 3 to 4. The first scoring counted the maintainer's wish as
user demand and overlooked the ideas that composing adds. Saved screen state went from 3.50 to 3.05, kept answers from
3.20 to 2.95.

**What the scores cannot see.** They judge each direction as finished. They do not price a later move from fixed types to
settings per part, which is the point the recommendation turns on.
