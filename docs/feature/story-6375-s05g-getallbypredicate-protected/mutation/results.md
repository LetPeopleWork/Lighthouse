# Mutation testing — Story 6375 S05g feature A

## A1 — named reads replace the predicate reads in the work-item sync and the blocked-spell handlers

Run 2026-12-04 against `08c49a69b` (A1 craft, refactor and slice review; slice base `bc21866d4`). Per-slice run.
Gate: 80 % on the backend lines the slice changed. The frontend is N/A: A1 changes no frontend file.

| run | config | score (whole files) | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| A1 | `stryker.6375-a1.backend.json` | 65.91 % | 395 | 319 | 76 | 89 | 13 m 59 s |

The filter selects the `Modules.WorkItems.Application` test namespace (the `WorkItemService` tests and the
blocked-spell handler tests under `Policies`) and the three repository test classes the slice extended
(`WorkItemRepositoryTest`, `FeatureRepositoryTest`, `WorkItemBlockedTransitionRepositoryTests`). It leaves out
`Tests.Acceptance`, `API.Integration` and the live-connector categories. The interfaces
(`IFeatureRepository`, `IWorkItemBlockedTransitionRepository`, `IWorkItemRepository`) carry nothing to mutate.

Stryker.NET ignores line ranges, so every file is mutated whole and the changed lines were read off
`mutation-report.json` by location (each mutant's start to end line). The whole-file score is low because
`WorkItemService` (1,529 lines) and `FeatureRepository` carry much code the slice did not touch.

| file | changed lines | changed-line result |
| --- | --- | --- |
| `Modules/WorkItems/Application/WorkItemService.cs` | 164, 647, 753, 954, 1255, 1323, 1402, 1445 | no scoreable mutant: 2 compile errors (the `true`/`false` conditional at 1253–1255), enclosing block removals ignored (block already covered); the `[.. x]` collection expressions and the named calls carry no mutator |
| `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCaptureHandler.cs` | 16 | no mutant of its own; enclosing block ignored (already covered) |
| `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCloseHandler.cs` | 15 | no mutant of its own; enclosing block ignored (already covered) |
| `Services/Implementation/Repositories/WorkItemRepository.cs` | 42–43 (`ItemsWithParent`) | 1 killed (`==` to `!=`) |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 191–192 (`FeatureWithReferenceId`) | 1 killed (`==` to `!=`) |
| `Services/Implementation/Repositories/WorkItemBlockedTransitionRepository.cs` | 18–19 (`GetOpenSpell`) | 3 killed (`&&` to `\|\|`, both `==` to `!=`) |

**Changed-line score: 5 killed, 0 survived, 0 no coverage of 5 scoreable (100 %).** The predicates the slice
moved out of the callers now live in the three named reads, and every mutant of them is killed.

No kill round: no survivor and no uncovered mutant sits on a line the slice changed, so no test was added.

### Whole-file figures

| file | killed | survived | no coverage | compile error | ignored |
| --- | --- | --- | --- | --- | --- |
| `WorkItemService.cs` | 271 | 71 | 24 | 92 | 137 |
| `WorkItemBlockedTransitionCaptureHandler.cs` | 7 | 0 | 0 | 0 | 2 |
| `WorkItemBlockedTransitionCloseHandler.cs` | 6 | 0 | 0 | 0 | 2 |
| `WorkItemRepository.cs` | 6 | 1 | 17 | 1 | 2 |
| `FeatureRepository.cs` | 17 | 4 | 48 | 11 | 8 |
| `WorkItemBlockedTransitionRepository.cs` | 12 | 0 | 0 | 0 | 1 |

### Surviving and uncovered mutants outside the changed lines (not chased)

All predate the slice; none is on a line A1 changed, so none is an A1 gap. Equivalent-mutant verdicts were not
needed for a changed line.

| file | lines | note |
| --- | --- | --- |
| `WorkItemService.cs` | survived at 71–122, 182–183, 333–558, 631–637, 733–783, 848–911, 955–995, 1274–1311, 1355–1466, 1503–1514; no coverage at 60–116, 384–389, 588–591, 1201–1206, 1283–1307, 1482–1526 | sync logging, fetch-mode branches, the feature-size and parent-feature updates; 955 is the `existingFeature != null &&` guard next to the changed read on 954, unchanged by the slice |
| `FeatureRepository.cs` | survived at 115, 145, 156; no coverage at 32–37, 92–184 | the feature-list and include reads the filtered tests do not reach |
| `WorkItemRepository.cs` | survived at 28; no coverage at 31–37, 53, 58 | the older team-scoped reads the filtered tests do not reach |

**A1 gate: met. 5 of 5 scoreable changed-line mutants killed; no kill round needed.**
