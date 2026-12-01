# Mutation testing — Story 6371 S05c

## S1 — the unit reader and store; Organisation set-up and the connection delete check

Run 2026-12-01 against `ccbb07115` (S1 craft, review fixes and records). Per-slice run of the AFK
`refactor-review-mutation` wrap-up. Gate: 80 % on the backend; the frontend is N/A because S1 changes no frontend file.

| run | config | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | `stryker.6371-s1.backend.json` | **92.36 %** | 149 (+8 no coverage) | 145 | 4 | 8 | 8 m 25 s |

The filter selects the `Modules.OrganisationSetup` test namespace (the new adapter tests included) and
`WorkTrackingSystemConnectionControllerTest`.

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| `Adapters/Persistence/UnitReader.cs` | 20 | 2 | 0 |
| `Adapters/Persistence/UnitStore.cs` | 4 | 0 | 2 |
| `Application/Connections/ConnectionSaveService.cs` | 76 | 0 | 2 |
| `Application/Connections/WorkTrackingSystemConnectionUsage.cs` | 2 | 2 | 0 |
| `Application/Units/UnitDirectory.cs` | 5 | 0 | 0 |
| `Application/Units/UnitLifecycleService.cs` | 17 | 0 | 3 |
| `Application/Units/UnitSettingsService.cs` | 21 | 0 | 1 |

### Accepted survivors (equivalent)

- `UnitReader` lines 68–69, `AsEnumerable()` to `Reverse()` in `AllUnits`: its only caller,
  `WorkTrackingSystemConnectionUsage.FollowerGroupsByConnection`, groups the units by connection and then by what they
  follow, and the group's representative value is the same for every member, so the order cannot be observed.
- `WorkTrackingSystemConnectionUsage` line 32, `First()` to `FirstOrDefault()`: a `GroupBy` group is never empty.
- `WorkTrackingSystemConnectionUsage` line 31, the `","` separator to `""` in the follow key: moved unchanged from
  before the slice; it differs only for follow lists whose names concatenate to the same text, which the setting
  names cannot produce.

### No coverage

- `UnitStore` line 29: the throw for a unit whose level is neither Team nor Portfolio; `UnitId` cannot construct one.
- `ConnectionSaveService` line 193, `UnitLifecycleService` lines 25, 39, 91 and `UnitSettingsService` line 49:
  logging and a failure branch that predate the slice and were moved with their callers unchanged.

No kill round was needed.
