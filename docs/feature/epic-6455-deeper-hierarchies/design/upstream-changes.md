# Proposed changes to other documents

Nothing here is applied.

## feature-delta.md: replace the slice table

| Slice | What someone observes | Needs | Size | Story |
|---|---|---|---|---|
| **P. Preparation** (first nwdes feature) | | | | |
| A1 | Level addresses are numbers. Delivered on its own, before the next release | - | S | new |
| P1 | Nothing: throughput becomes a value object; the forecast window moves to Forecasting | - | M | new |
| P2 | Nothing: settings kept twice are read from their owner | P1 | M | new |
| P3 | Nothing: every stored unit also says its level id | A1 | S | new |
| **A. One kind of unit** (second nwdes feature) | | | | |
| A2 | Nothing: every unit lives in one table; new ones take numbers from one counter | P1 to P3, #6785 | L | new |
| A3 | A Feature two Portfolios read belongs to one; the other names the owner; upgrade note; warning when two Teams read one Work Item | A2, #6377 | M | #6838 |
| A4 | An API client reads and changes any unit through one set of routes | A2, #6714 | M | #6839 |
| A5 | Every unit opens at one kind of address; old links redirect | A4 | M | #6840, retitled |
| **B. As many levels as needed** | | | | |
| B1 | A Premium System Admin adds a level anywhere above the Teams | A | M | new |
| B2 | **Walking skeleton.** A unit on it, made from the Overview, lists its items (Jira, Azure DevOps) | B1 | L | #6841, retitled |
| B3 | A Delivery's date says why there is none; a Feature without Work Items stops it | A | M | new |
| B4 | Items on upper levels show their progress and a date, or why there is none | B2, B3 | M | #6842 |
| B5 | Each connection sets how items find their parent, per level; each unit counts items without one | B2 | M | #6844 and #6845, merged |
| **C. Everything a unit has** | | | | |
| C1 | Metrics and their history on an upper unit | B2, #6386 | M | later |
| C2 | Roles and reports on an upper unit | B2 | M | later |
| C3 | Deliveries chosen by hand on an upper unit | B4 | M | later |
| C4 | Deliveries by rule and from the tracker on an upper unit | C3 | M | later |
| C5 | An empty level can be removed; the free tier on many levels | B1 | S | later |
| **D. Every tracker and client** | | | | |
| D1 | Linear initiatives as a level | B4 | M | later |
| D2 | CSV items of any level | B4 | S | later |
| D3 | CLI and MCP on any level (major version) | C | M | later |
| D4 | Write-back on any level: moved to Epic #6349 (DD27) | | | removed |

#6843 (default size on upper levels) is removed (DD9).

## feature-delta.md: corrections

- **D38:** superseded by DD9.
- **D43, last sentence:** replace with "Blending level by level gives the same date as blending all items beneath directly,
  because the rows stay apart until display."
- **Sad path "No children: default size" (B3 of DISCUSS):** replace with "No children: no date, and the reason" (DD9, DD16).
- **C5 of DISCUSS** (Overview, set-up sentence) is part of B1 and B2.

## ADR-270

- Glossary, Work Items: **Holder**: the one unit above the Teams that an item belongs to.
- Glossary, Forecasting: **Completion outlook**: when a set of items is likely done, or why that cannot be said.
- Glossary, Work Items: **Item progress**: how many of the items one level below are done.
- Organisation set-up, **Level**: add "It has a fixed id and a position. Only the position changes when a level is inserted."
- Glossary, Flow metrics: **Throughput**: the items a unit finished on each day. Every level has it; only the Teams' drives forecasts.
- Flow metrics to Forecasting: the forecast window and filter belong to Forecasting (P1). The edges stay; `Metrics.RunChartData` is for charts.
- Organisation set-up: **Unit** holds all unit state; Forecasting, Work Items and Refinement keep theirs by (level, unit).
- Events: `LevelIntroduced` stops being target only with B1. Add `ItemLeftUnit`, Work Items to Promises, with A3.

## ADR-271

Addresses become `/levels/{id}/units/{id}`; otherwise unchanged.

## ADR-273, ADR-275

Status line: "Revised by ADR-293".

## ARCHITECTURE.md

- Section 4: levels are any number, the leaf is required; one table holds every unit; an item has one holder.
- Section 6: an upper date is worked out on read and not stored.
- Section 8: the `Units` table, its number counter, and the two old tables that wait to be dropped.
- Section 16: ADR-293 to ADR-296.

## Release notes and docs, with A2

"Back up your database and stop Lighthouse before this upgrade. Going back to an earlier version needs the backup."
`docs/Installation/kubernetes.md`: this upgrade is not a rolling one.

## Release notes, with A3 and B3

- A3: a Feature belongs to one Portfolio; a second Linear Portfolio on one connection becomes empty.
- B3: a Delivery that holds a Feature with no Work Items and no default size shows no date, and says why.
