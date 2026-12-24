# Design F1: ADO backfill and card checker

Part of Epic #6427. Decisions D1 to D23 are in `../feature-delta.md`. Status: proposed, 2026-12-24.

**Paradigm:** Python, small pure functions with thin edges, as in the existing `backfill-from-git.py`.
**Lighthouse code:** none changes. ADR-270 stays as it is.

## Where things live

| Repo | Holds |
|---|---|
| `kanban-as-code` (public), `tools/` | the reader, the writer, the checker, tests, an example mapping with made-up names |
| `lighthouse-backlog` (private) | `mapping.yaml`, three workflow files, the cards, the CI that runs the checker |

```
lighthouse-backlog/
├── mapping.yaml
├── initiatives/  workflow.md  cards/LHI-6935.md
├── epics/        workflow.md  cards/LHE-6427.md
└── features/     workflow.md  cards/LH-6870.md
```

A card file is named by its ID only. A title change then never renames a file, and two people who take the same new
number get a git conflict instead of two cards with one ID.

## Parts

```
        run by a person                                     run by a person, CI, later the skill
              │                                                        │
     ┌────────▼────────┐                                      ┌────────▼────────┐
     │ backfill-from-ado│                                     │   check-cards   │
     └────────┬────────┘                                      └────────┬────────┘
              │                                                        │
 ADO ──► reader ──► source items ──► PLAN (pure) ──► writer ──► card files ──► RULES (pure)
 (az)    (ado)      (no ADO terms)   mapping +       (files,       │              ▲
                                     files on disk    git commit)  └──────────────┘
                                          │                        checked before the commit
                                          └──► report
```

| Part | Kind | Job |
|---|---|---|
| Reader | driven adapter, new | reads ADO through `az devops`, returns plain *source items*: number, type, fields, history of columns. The only part that knows ADO. A Jira reader would replace it. |
| Plan | domain, new | from source items, mapping and the files on disk to: add, change, delete, and a report. No input or output of its own. |
| Card format | domain, new | writes one card always the same way; reads cards and workflow files with a real YAML parser |
| Rules | domain, new | says what is wrong with a card or workflow file, and on which line where possible |
| Writer | driven adapter, new | writes only files whose content differs, then makes one commit. It never pushes. |

`backfill-from-git.py` stays as it is. It repairs history from git and shares no rule with this tool except the card
format, which it edits as text.

## Decisions

| # | Decision | Why |
|---|---|---|
| DD1 | Every run reads all of ADO. There is no stored sync state. | The bulk history call returned 28,118 revisions of 1,532 items in 73 seconds. Nothing can get out of step. |
| DD2 | History comes from the bulk revisions call, current fields from a query. | Reading item by item cuts off after 200 changes per page; 29 items have more. |
| DD3 | `status` is the last entry of the history, never the current field. | The two reads happen at different moments. A card whose status and history disagree is invalid. |
| DD4 | Nothing is written until the read is complete. | A partial read would look like removed items and delete their cards. |
| DD5 | More than 20 deletions stop the run unless they are allowed explicitly. | Second guard for the same danger. |
| DD6 | Columns map to states by name in `mapping.yaml`. A state can list several old names. An unknown column stops the run and is named. | Old columns are renames, so the history keeps its meaning and no retired state is needed. Guessing would hide a mistake. |
| DD7 | A revision without a column uses the ADO state, through the same mapping. | 6 items have such revisions. |
| DD8 | Revisions that do not change the state are dropped. | A card stores moves, not edits. |
| DD9 | If a time is earlier than the one before it, it becomes equal to that one. | 6 items go back in time; the spec wants time order. |
| DD10 | Times are written in UTC with `Z`; text ends with one newline; keys have a fixed order. | The same input gives the same bytes. |
| DD11 | `order` is the ADO rank as it is, not 1, 2, 3. | Moving one item changes one card, not all of them. |
| DD12 | People are mapped to short names in `mapping.yaml`. Email addresses are never written. | A card should not carry personal data it does not need. |
| DD13 | `mapping.yaml` says that ADO is the source of truth. After the switch this line changes and the backfill refuses to run. | A run after the switch would overwrite real work. |
| DD14 | YAML values are read as text, and a repeated key is an error. | The usual YAML reader turns dates and `yes` into other types, and silently keeps the last of two equal keys. |
| DD15 | Every planned card passes the checker before the commit. | The tool cannot commit what CI would refuse. |

## Column mapping for our board

The dates show that each old name stopped on the day the next one started.

| Level | State | ADO columns |
|---|---|---|
| Feature | `backlog` | Backlog |
| | `next` | Planned (until 2026-01), Next Release (until 2026-10), Next |
| | `implementation` | Implementation, one mistyped name on 2025-08-26 |
| | `verification` | Deployed (2025-03), Verification |
| | `done` | Done |
| Epic | `ideas` | Ideas, one test name on 2025-09-05 |
| | `options` | Evaluation, Consideration, Options |
| | `research` | Research |
| | `planned` | Next (until 2025-09), Planned |
| | `implementation` | Ongoing (until 2025-06), Implementation |
| | `documentation` | Documentation |
| | `ready_to_release` | Ready to Release |
| | `released` | Released, Released - Waiting for Feedback |
| | `done` | Done |
| Initiative | `new`, `active`, `closed` | New, Active, Closed |

Two items changed type. Their old columns are read with the mapping of the level they are on now: `Backlog` counts as
`ideas` for an Epic.

## What the checker reports

**Error (exit code 1):** unreadable YAML; a repeated key; a missing `id`, `title`, `status` or `transitions`; an ID without
the workflow key; two cards with one ID; an unknown state; a status that differs from the last move; times out of order or
without a time zone; a workflow without `key`, `states`, or a body; a state without a category; a `wip` limit that names an
unknown state or has `min` above `max`.
**Warning (exit code 0):** a `parent` or `dependencies` entry that is not found; a workflow without `sle` (assumption A9);
a card file not named by its ID.

It does not check whether WIP limits are kept. That is about how work flows, not about valid files.

## What must always hold

| # | Law | Checked by |
|---|---|---|
| L1 | Two runs without a change in between: the second changes no byte and makes no commit | Quint model; property test on the plan; a real second run |
| L2 | After a complete run the cards are exactly what ADO says; hand edits and removed items are gone | Quint model; example tests |
| L3 | A run that stops halfway is never committed, and the next run repairs the files | Quint model; a test that stops the writer |
| L4 | A card that is written and read again is the same card | property test |
| L5 | Every card the backfill writes passes the checker | property test |

`models/backfill.qnt`, Quint 0.33.1, `quint run --invariant=safe --max-steps=25 --max-samples=20000 --seed=6427`: no
violation. The same run with the completeness condition removed from `finish` finds a violation, so the check can fail.
This is a random search within those bounds, not a proof.

## What can go wrong

| Situation | What happens |
|---|---|
| Not signed in, or ADO refuses | The run stops, writes nothing and says how to sign in |
| The connection breaks while reading | The run stops, writes nothing |
| An unknown column or person | An unknown column stops the run. An unknown person is written by display name and reported. |
| The parent is Removed | No `parent`; named in the report |
| Uncommitted changes in the cards folders | The run refuses, so that it never mixes them into its commit |

## Patterns weighed

| Pattern | Decision |
|---|---|
| Ports and adapters | Yes, for the reader and the writer. It is what makes a Jira reader possible. |
| Plan first, then apply | Yes. A dry run comes for free, and the rules can be tested without ADO or files. |
| Stored sync state with changes only | No. Faster, but it can get out of step, and a full read takes minutes at most. |
| Editing single lines in a card | No. Until the switch the backfill owns the whole file. The generic skill (F3) will need it. |
| A database or cache | No. The card files are the only store. |

## Tests

`pytest` in `tools/tests/`, new to that repo. The plan, the format and the rules are tested with made-up source items. The
reader is tested on recorded answers with made-up content, because the repo is public. A run against the real project is a
manual check in `lighthouse-backlog`. PyYAML is the only dependency.

## Slices

| Slice | What can be observed | Size |
|---|---|---|
| F1-S1 (walking skeleton) | Epic #6427 or a similar one, its Initiative, Features and bugs are exported from ADO into `lighthouse-backlog`, and the local board shows them with the right states and dates | M |
| F1-S2 | The checker names what is wrong with a broken card or workflow file, and CI in `lighthouse-backlog` fails for it | M |
| F1-S3 | All items are exported, with a report of what was left out | M |
| F1-S4 | Repeated runs change only what changed in ADO; a run with nothing to do makes no commit | S |

## Open, for the maintainer

| # | Question | Proposal |
|---|---|---|
| O1 | 322 items have 554 comments. ADO is the only place that has them. | Keep them: a "Comments" part at the end of the card, with who and when |
| O2 | 28 items show 38 images, and there are 63 links to ADO attachments. They break when ADO goes away. | Download them into an `attachments/` folder and link them from the card |

If both are kept, they become one more slice (F1-S5).

**Limit found:** the local board reads `cards/` next to one workflow file, so it shows one level at a time.
