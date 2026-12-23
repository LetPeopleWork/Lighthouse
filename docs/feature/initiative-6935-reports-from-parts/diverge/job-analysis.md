# Job analysis: initiative-6935-reports-from-parts (DIVERGE)

Raw request: `request.md` in this folder (host-written; read only). Evidence E1 to E6 and decisions R1 to R8:
`../feature-delta.md`. Grades used here: **observed**, **inferred**, **assumed**. All scores are desk estimates.

## 1. From the request to the job

| Layer | Question | Answer | Grade |
|---|---|---|---|
| Tactical | What was asked? | Settings for report parts, charts in reports, a live mode (three proposed solutions) | observed |
| Operational | Why parts, charts and live mode? | One group walks through items in a daily; another takes charts into decks. Neither can choose what Lighthouse puts in front of the audience. | observed (E1, E2, E6) |
| Strategic | What decision is behind it? | A group must decide something from flow data: what to work on today, or whether to act on a trend. What is on the screen decides what they talk about. | inferred |
| Physical | What cannot be removed? | Choose, put in order, show, one thing at a time, to someone who has to decide. | inferred |

**Higher job.** "Know what needs a decision without anybody choosing it." Rules that say what needs attention would remove
part of the choosing. That is Signals (#5935) and comes later (R5). It does not remove the deck use.

## 2. Job statements

- **Functional**: When a group has to decide something from flow data, I want to put the few facts that matter to that
  decision in front of them, in the order we should talk about them, so the time goes into deciding.
- **Emotional** (proposal, not observed): from "sorry, ignore these numbers" to "everything here has a reason to be here".
- **Social** (proposal, not observed): be the person whose meeting or deck needs no guided tour.

Two situations share the job:

| | Live (the daily) | Static (the deck) |
|---|---|---|
| Who decides | The Team, in the room | A manager or sponsor, often later |
| What they look at | A few Work Items, one after another | A few charts, on slides |
| How fresh | As of the last update | As of a stated day |
| Job in `jobs.yaml` | `job-facilitator-run-the-daily-from-the-work` | `job-share-numbers-outside-lighthouse` |
| Evidence | E1, E2; may be one organisation | E6; several people, second hand, no count |

`job-flow-coach-put-together-the-report-a-reader-needs` covers the choosing for both. `job-flow-coach-show-whether-flow-changed`
owns the frozen Then values and must not get worse.

## 3. Outcome statements

| # | Outcome | From |
|---|---|---|
| O1 | Minimize the time it takes a group to start discussing the first Work Item that needs a decision | E1, E2 |
| O2 | Minimize the likelihood that a Work Item needing a decision today is left out of the discussion | E1, E2 |
| O3 | Minimize the number of values shown that do not matter to the audience's question | E3 |
| O4 | Minimize the time it takes to get a chart, with its range and its day, into a slide | E6, job-share-numbers |
| O5 | Minimize the number of choices to make before the first useful view appears | E4 (a wish), anxiety in the job entry |
| O6 | Minimize the likelihood that a list of items disagrees with the number it is said to explain | E5, trap in `request.md` |

## 4. Which outcomes are least served (desk estimates, 1 to 10; not surveyed)

Score = importance + max(0, importance - satisfaction).

| Outcome | Importance | Satisfaction | Score | Reading |
|---|---|---|---|---|
| O1 | 8 | 3 | 13 | Under-served: people built or keep their own tool |
| O4 | 8 | 3 | 13 | Under-served: screenshots, cropped and dated by hand |
| O2 | 7 | 3 | 11 | Appropriately served: age, SLE risk and blocked exist on the Metrics tab, spread over dialogs |
| O6 | 7 | 4 | 10 | Appropriately served today, because no report lists items yet. It becomes a risk with this initiative |
| O5 | 6 | 3 | 9 | Not a reason to build; a limit on what we build |
| O3 | 6 | 4 | 8 | One informant; low |

## 5. What the evidence does not say

- E2's tool shows **no chart**. That a chart belongs in a daily is the maintainer's direction (R3), not an observation.
- E6 names charts in decks. It does not say people want to *compose* a report, or that a PDF is good enough for a slide.
- E3, the reason for #6707, is one person.
- Nothing says how many parts people would combine, or how often they would change one.
