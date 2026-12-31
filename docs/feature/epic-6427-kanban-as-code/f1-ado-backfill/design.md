# Design F1: ADO backfill and card checker

Part of Epic #6427. Decisions D1 to D34 are in `../feature-delta.md`. Status: built on 2026-12-31 as a proof of concept (D37). Where D36 and this document differ, D36 and the
tool are right: a re-run keeps hand-made cards, fields a person added, and text below `<!-- keep -->`. The model in `models/`
still describes the exact copy from before D36.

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
├── initiatives/  workflow.md  cards/LH3-6935.md
├── epics/        workflow.md  cards/LH2-6427.md
└── features/     workflow.md  cards/LH1-6870.md  attachments/LH1-6870/<ADO attachment id>-<name>
```

The Lighthouse repo keeps the nwdes records of F1. The CI in `lighthouse-backlog` uses the checker at a fixed commit of
`kanban-as-code`, so a change there cannot break it unnoticed.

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
| DD4 | Nothing is written until the read is complete. Complete means: every continuation of the history was followed to its end, the item list was read in parts that each stay below the limit of a query, and every listed item has a history. | A partial read would look like removed items and delete their cards. It gives no error: on 2026-12-28 `az boards query` returned exactly 1,000 Stories although there are more. |
| DD5 | More than 20 deletions stop the run unless they are allowed explicitly. | Second guard for the same danger. |
| DD6 | Columns map to states by name in `mapping.yaml`. A state can list several old names. An unknown column stops the run and is named. | Old columns are renames, so the history keeps its meaning and no retired state is needed. Guessing would hide a mistake. |
| DD7 | A revision without a column uses the ADO state. `mapping.yaml` lists the states next to the columns, and an unknown one stops the run as well (DD6). | 6 items have such revisions. |
| DD8 | Revisions that do not change the state are dropped. | A card stores moves, not edits. |
| DD9 | If a time is earlier than the one before it, it becomes equal to that one, and the report names the card and the original time. | 6 items go back in time; the spec wants time order. |
| DD10 | Times are written in UTC with `Z`; text ends with one newline; keys have a fixed order. | The same input gives the same bytes. |
| DD11 | `order` is the ADO rank as it is, not 1, 2, 3. | Moving one item changes one card, not all of them. |
| DD12 | People are mapped to short names in `mapping.yaml`. Email addresses are never written. | A card should not carry personal data it does not need. |
| DD13 | `mapping.yaml` says that ADO is the source of truth. After the switch this line changes and the backfill refuses to run. | A run after the switch would overwrite real work. |
| DD14 | YAML values are read as text, and a repeated key is an error. | The usual YAML reader turns dates and `yes` into other types, and silently keeps the last of two equal keys. |
| DD15 | Every planned card passes the checker before the first file is written. | The tool cannot commit what CI would refuse, and a refusal leaves no files behind. |
| DD16 | Before writing, a run leaves a marker inside `.git`, and removes it after its commit. If a run finds a marker, it throws away uncommitted changes in the folders it owns and starts again. Without a marker, uncommitted changes make it refuse. | Otherwise the leftovers of a stopped run would block every later run. Hand edits made between a stop and the next run are lost too; the report names the files. |
| DD17 | The run owns only `cards/<KEY>-<number>.md` and `attachments/<KEY>-<number>/`. | It never deletes a file it did not name. |
| DD18 | ADO text in HTML becomes markdown through one library at a fixed version. Text that ADO already stores as markdown is kept. | A new library version could otherwise change every card. |
| DD19 | Comments are read only for items that have some, attachments only when the file is not there yet. | 322 items have comments and there are 83 embedded files. The other calls would be for nothing. |
| DD20 | A comment or file that cannot be read stops the run. | Same reason as DD4. |
| DD22 | A run for one named Epic adds and updates cards and never deletes one. Only a run over the whole project deletes. | Otherwise it would take the cards of every other Epic for removed. |
| DD21 | An ADO item with the tag `Blocked` becomes `blocked: true`. | One item has it today, and it is the only mark we use. |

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

ADO states, for revisions without a column (DD7): Feature as in `../feature-delta.md`. Epic: New is `ideas`, Planned
`planned`, Active `implementation`, Resolved `ready_to_release`, Released `released`, Closed `done`. Initiative: the same
names. Categories of the Initiative states: `new` is todo, `active` is doing, `closed` is done.

The two odd names are written out only in the private `mapping.yaml`. A run without them stops and names them.

## What the checker reports

**Error (exit code 1):** unreadable YAML; a repeated key; a missing `id`, `title`, `status` or `transitions`; an ID without
the workflow key; two cards with one ID; an unknown state; a status that differs from the last move; times out of order or
without a time zone; a workflow without `key`, `states`, or a body; a state without a category; a `wip` limit that names an
unknown state or has `min` above `max`.
**Warning (exit code 0):** a `parent` or `dependencies` entry that is not found; a workflow without `sle` (assumption A9);
a card file not named by its ID.

It does not check whether WIP limits are kept. That is about how work flows, not about valid files.

## Where the checker runs

| Where | What happens for an error |
|---|---|
| By hand, and at the end of a backfill | it is listed with file and line |
| Pre-commit hook in `lighthouse-backlog` | the commit is refused. Git does not switch on a hook by itself, so each clone runs one set-up command once; the README says which. It checks all cards, because two cards with one ID are only seen together. |
| CI in `lighthouse-backlog` | the run fails. It catches what came in without the hook. |
| Skill `check-cards` in `kanban-as-code/skills/` | the agent runs the checker and repairs what has one right answer, such as a file name or a time without a zone where git knows it. It never invents history or guesses a status: it shows what is in git and asks. |

The hook and CI use the same fixed version of the checker. **Until the switch** a repair by hand does not last, because the
next backfill writes the card again. The skill then says that the cause is in ADO or in `mapping.yaml`.

## What must always hold

| # | Law | Checked by |
|---|---|---|
| L1 | Two runs without a change in between: the second changes no byte and makes no commit | Quint model; property test on the plan; a real second run |
| L2 | After a complete run the cards are exactly what ADO says; hand edits and removed items are gone | Quint model; example tests |
| L3 | A run that stops halfway is never committed, and the next run repairs the files | Quint model; a test that stops the writer and then runs again |
| L6 | A run never starts over uncommitted work of a person, unless a run stopped before | Quint model; example test |
| L4 | A card that is written and read again is the same card | property test |
| L5 | Every card the backfill writes passes the checker | property test |

The model is `models/backfill.qnt`, its results are in `models/results.txt`. All rules held in 20,000 random runs of 25 steps.
For each rule one deliberate break of the model was found, so each check can fail. This is a search within those bounds, not
a proof. The model treats the read as one step, so it says nothing about a partial read; DD4 covers that with tests. It
also leaves out a person who commits the leftovers of a stopped run by hand. That is harmless: the next run starts from that
commit and brings the cards back in line with ADO.

## What can go wrong

| Situation | What happens |
|---|---|
| Not signed in, or ADO refuses | The run stops, writes nothing and says how to sign in |
| The connection breaks while reading | The run stops, writes nothing |
| An unknown column or person | An unknown column stops the run. An unknown person is written by display name and reported. |
| The parent is Removed | No `parent`; named in the report |
| Uncommitted changes in its folders | The run refuses, so that it never mixes them into its commit |
| The run stops while writing | The next run throws the leftovers away and starts again (DD16) |
| ADO shows an item differently in its two reads | The history wins (DD3); the next run catches up |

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
manual check in `lighthouse-backlog`. PyYAML and the HTML library are the only dependencies.

## Slices

| Slice | What can be observed | Size |
|---|---|---|
| F1-S1 (walking skeleton) | It includes the checker's rules as a library (DD15), the marker (DD16) and the complete read (DD4). Epic #6427 or a similar one, named on the command line, its Initiative, Features and bugs are exported from ADO into `lighthouse-backlog`, and the local board shows them with the right states and dates | M |
| F1-S2 | Adds the command, the hook, the CI and the skill around those rules. The checker names what is wrong with a broken card or workflow file. A commit in `lighthouse-backlog` is refused for it, CI fails for it, and an agent can repair it with the skill | M |
| F1-S3 | All items are exported, with a report of what was left out. It deletes nothing yet | M |
| F1-S4 | Repeated runs change only what changed in ADO, deletions included (DD5); a run with nothing to do makes no commit. The backfill refuses to run when ADO is no longer the source of truth (DD13) | S |
| F1-S5 | Cards show the comments, images and attachments of their ADO item, without a link that needs ADO: links to ADO files in the text point to the downloaded copy. It starts by measuring the total size, because every refresh in Lighthouse downloads these files too (ADR-303). Above 50 MB we decide again. | M |

## Decided by the maintainer (2026-12-24)

| # | Decision |
|---|---|
| D24 | Comments are kept: a "Comments" part at the end of the card, with who and when |
| D25 | Images and attachments are downloaded into an `attachments/` folder and linked from the card |

**Limit found:** the local board reads `cards/` next to one workflow file, so it shows one level at a time.
