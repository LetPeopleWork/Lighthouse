# Mutation testing — 6838 (A3: one holder per item above the leaf units)

Run 2026-12-13 against `main` @ `b9a1a4c3d`. Gate is 80 % kill rate on each stack touched. Stryker.NET 5.2.0, `perTest`
coverage, concurrency 4.

Status: first runs done, kill round and frontend run in progress.

| run | config | scope | tests | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 holding | `stryker.6838.backend.json` | 9 files | 1363 | **77.83 %** | 212 | 165 | 28 | 19 | 4 m 40 s |
| 2 lists | `stryker.6838.lists.backend.json` | 10 files | 134 | **42.17 %** | 230 | 97 | 28 | 105 | 2 m 30 s |

Over the lines the slice added or changed (mutants whose span touches a line of `git diff 46bc976cb..HEAD`): 42 of
118 killed, 35.6 %. Most of the gap is new persistence code (`ItemHolderStore`, `UpgradeNoteSources`, the Delivery and
Work Item repository queries) and the new Delivery handler, reached so far only by `Tests.Acceptance.OneKindOfUnit`.
