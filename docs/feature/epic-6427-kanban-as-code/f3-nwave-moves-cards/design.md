# Design F3: nWave moves the cards

Story #6981. Decisions are in `../feature-delta.md`. Status: proposed, 2026-12-24. **To be revised for D38 before F3 starts:** nWave first
moves the item in ADO and the card, instead of a trial workflow (DF3, DF8 and the last lines below). No change to the Lighthouse app.

## Pieces

| Piece | Where | Job |
|---|---|---|
| `card` command | `kanban-as-code/tools/` | `create`, `move`, `list`. The only thing that writes cards after the switch. |
| Skill `kanban-as-code` | `kanban-as-code/skills/` | teaches an agent the format, how to read a workflow file, and to use `card` instead of editing files |
| Skill `check-cards` | `kanban-as-code/skills/` | from F1; checks cards and repairs what is clear |
| Skill `break-down-work` | `kanban-as-code/skills/` | splits an item by the definition of value of the level below, and proposes cards; creates them after a yes |
| Our triggers | Lighthouse `.claude/` | say when nWave moves which card |

It reuses the card format and the rules of F1. New is changing **single lines**: a move changes the `status` line and adds
one entry, and leaves every other byte as it is, because people own the file then.

## One move

```
get the newest cards ─► check the card ─► change two lines ─► check again ─► commit this one file ─► push
        ▲                                                                                              │
        └───────────────── refused: someone was faster; start again, at most 3 times ◄─────────────────┘
```

If the card already is in the target state, nothing happens, so repeating a move is harmless. If someone else moved it to a
different state in the meantime, the command stops and says so instead of moving it back.

## When a Feature moves

| Moment | Move | Who calls it |
|---|---|---|
| DELIVER starts the feature | Implementation | the start of `/nw-deliver` or `/nw-bugfix` |
| Its last commits are pushed to `main` | Verification | the step that pushes |
| CI is green for that push | Done | the session that watches CI, as today |

nwdes has no way to call something when its state changes, so these are rules in our command files, exactly as with ADO
now. The feature folder starts with the card number, for example `story-6980-…`, so the right card is always known.
nWave never moves Epics or Initiatives; the command refuses the `LH2` and `LH3` keys unless a person confirms.

**Safety net:** `card list --forgotten` compares the cards with the commits on `main` and their CI result, and names every card
that is behind: still in Next although work is pushed, or still in Verification although CI is green.

## Decisions

| # | Decision | Why |
|---|---|---|
| DF1 | One command does all writing | an agent that edits files by hand forgets the history entry (finding 25) |
| DF2 | The session moves the card to Done, not a CI job | a job in the public repo would need a token for the private one (Q11) |
| DF3 | New numbers: highest over all three levels plus one, and only after the switch. A trial workflow such as `LHT` counts on its own from 1. | a number stays unique without its prefix, and ADO gives out the numbers until then (D8) |
| DF7 | A session works in its own clone. A refused push drops the clone's own commit, fetches, and starts the move again. | nothing half-done stays behind, and parallel sessions do not touch each other's files |
| DF8 | One setting names the workflow that nWave moves: `LHT` during the trial, `LH1` after the switch. | the triggers stay the same |
| DF4 | A failed move never stops the work | it is reported and repeated later (SP8) |
| DF5 | `by` is the person, or `claude` for an agent | the standard has no rule yet |
| DF6 | WIP limits are shown when a card is pulled, and do not block | the rule text needs judgement |

## What must always hold

| # | Law | Checked by |
|---|---|---|
| N1 | Two writers never lose a move | the existing board model (`kanban-as-code-ui`, `kac_board_design.qnt`) extended with push and retry; a test with two clones |
| N2 | A move changes only the status line and adds one entry | property test |
| N3 | Doing the same move twice changes nothing the second time | property test |

The extension of the model is written when F3 starts, before its first test. N1 stays unproven until then.

## Slices

As in DISCUSS: the generic skill with `card` (S1), nWave's three moments (S2), the breakdown skill (S3). S2 is tried on
the trial workflow `LHT` with copies of this Epic's Features.

Breaking work down is its own skill (D28). Whether it ships with the standard can be decided later.
