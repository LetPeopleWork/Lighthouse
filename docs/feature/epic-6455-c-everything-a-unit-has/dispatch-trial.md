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
| S2 | DL56 step 1 (6 test classes + rulings), resumed from the multi-step brief | 40+40+~35 | 1 (635163ea0) | yes, twice | 2 | ~45 min | last baseline-style dispatch; brief had 5 steps |
| S2 | step 2: role-scope migration | 15 | 1 (52888d6d8) | no | 0 | ~12 min | single-step brief, one page |
| S2 | step 3: group-rule wire + OpenAPI | 16 | 1 (8bfbd1704) | no | 0 | ~7 min | open point: ApiKeyScopeDto.level now "required" in v1.json |
| S2 | step 4: optional level for old clients (answer type split) | ~15 | 1 (6db8b1063) | no | 0 | ~10 min | note for finalize: the answer schema is now ApiKeyScopeInfo — check Lighthouse-Clients |
| S2 | step 5: oracle reflection to compile-time + 2 deliberate breaks | ~17 | 1 (88eb29daa) | no | 0 | ~10 min | |
| S2 | step 6: 4 Reports host classes down (did 2) | ~30 | 2 (fccab7d66, 998a720b6) | no (stopped itself) | 0 | ~25 min | brief too big: 2 classes per dispatch fits |
| S2 | step 7: 2 Reports classes down (did 1) | ~29 | 1 (6e58a67cf) | no (stopped itself) | 0 | ~20 min | one big host class per dispatch is the real size |
| S2 | step 8: CreateForSeveralTeams down | ~30+resume | 1 (5a85e95db) | 1 (turn limit before commit) | 0 | ~25 min | |
| S2 | step 9: Slice06 Portfolio reports down | ~40+2 resumes | 1 (1035b68c5) | 2 (turn limit; test seeding bug) | 0 | ~30 min | |
| S2 | FE step 1: access tabs | ~33+resume | 1 (f3993ee16) | 1 (turn limit) | 0 | ~15 min | |
| S2 | FE step 2: API-key scope picker | 16 | 1 (d7431ea96) | no | 0 | ~10 min | |
| S2 | FE step 3: view-everything switch | ~17 | 1 (95c18bcad) | no | 0 | ~10 min | full pnpm test found 1 rule hit from step 1; host fixed it |
