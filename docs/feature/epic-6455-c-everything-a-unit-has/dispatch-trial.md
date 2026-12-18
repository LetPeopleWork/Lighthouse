# Dispatch-size trial (DL58)

Question: does one crafter dispatch per committed step beat one dispatch per slice?
Decided at the end of feature C from the rows below.

## Baseline: multi-step dispatches (before the trial)

| Slice | Dispatch | Steps in brief | Turns | Commits made | Hit 40-turn limit | Resumes | Note |
|---|---|---|---|---|---|---|---|
| S2 | backend craft #1 | DL54 domain, storage, wire | 40+40+21 | 3 | yes, twice | 2 | one combined commit (snapshot needed the migration) |
| S2 | backend craft #1, DL56 | design + PermissionScope + migration + wire | 40 | 0 | yes | 1 | 24 files left uncommitted |
| S2 | fresh crafter DL56 | 5 steps | 40+~30 | 0 so far | yes | 2 | 40 fast-loop failures sorted, rulings needed |
| S2 | architect DL56 | 1 design change | 40+9 | 1 | yes | 1 | researched without writing |

## Trial: single-step dispatches

| Slice | Step | Turns | Committed | Hit limit | Resumes | Wall clock | Note |
|---|---|---|---|---|---|---|---|
