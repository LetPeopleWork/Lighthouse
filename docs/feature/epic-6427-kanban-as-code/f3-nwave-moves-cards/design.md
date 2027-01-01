# Design F3: nWave moves the cards

Story #6981. Decisions are in `../feature-delta.md`. Revised on 2027-01-01 for D38 and D52 to D54: ADO stays the driver, there is no
`card` command and no trial workflow. A proof of concept (D37). No change to the Lighthouse app.

## Pieces

| Piece | Where | Job |
|---|---|---|
| Skill `kanban-as-code` | `kanban-as-code/skills/` | teaches an agent to read a board, and to create, pull, move and repair cards by editing the file |
| Skill `break-down-work` | `kanban-as-code/skills/` | splits an item by the definition of value of the level below, proposes cards, creates them after a yes |
| `check-cards.py`, `backfill-from-ado.py` | `kanban-as-code/tools/` | from F1; the second one can do a single item |
| `/board-sync` | Lighthouse `.claude/commands/` | says when which item moves: first in ADO, then its card |
| `update-card.sh` | Lighthouse `.claude/scripts/` | fetches the newest cards, runs the backfill for the items named, checks, pushes |

The two skills know neither Lighthouse nor nWave (D52). We use them ourselves for boards without ADO, and for
`lighthouse-backlog` after the switch (Story #6982).

## One move, until the switch

```
move the item in ADO -> check that it took -> update-card.sh <id>: newest cards, read the item, write, check, commit, push
```

| Moment | State in ADO | State of the card |
|---|---|---|
| A Story starts | Active | Implementation |
| Its commits are pushed to `main` | Resolved | Verification |
| CI is green for that push | Closed | Done |

These are rules in our command files, because nwdes has no way to call something when its state changes. Epics and Initiatives are
moved by the maintainer only; their cards follow with the next run.

## Decisions

| # | Decision | Why |
|---|---|---|
| DF1 | Replaced by D53: no command for writing cards | the skill was enough in the trial, and the checker finds mistakes |
| DF2 | The session moves the card to Done, not a CI job | a job in the public repo would need a token for the private one (Q11) |
| DF3 | ADO gives out the numbers until the switch | a number stays unique (D8) |
| DF4 | A failed card update never stops the work | it is reported, and the next run repairs it (SP8) |
| DF5 | `by` is the person, or `claude` for an agent | the standard has no rule yet |
| DF6 | WIP limits are looked at when a card is pulled; the agent asks and does not decide | the rule text needs judgement |
| DF7 | One update at a time on a machine, in the shared checkout of the cards. A refused push fetches and tries once more. | parallel sessions wait for each other instead of colliding |
| DF8 | Dropped: no trial workflow | D38 |

## What was tried

A fresh agent used the skills on a sample board with a shop's work: create, move, pull, break down. Two collisions were set up on
purpose, and both ended right: a colleague had moved the same card, and a colleague had taken the same new number. The checker found
no error. `update-card.sh` is used with the Stories of this Epic.

The law "two writers never lose a move" holds until the switch because the cards are written from ADO. For cards written by hand
it rests on git refusing the second push and on the steps of the skill; there is no model for it.
