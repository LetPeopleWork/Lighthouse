# Mutation testing — Epic 6474 feature B, slice S4 (access, free-tier limits and report owners through the unit)

Run 2026-11-30 against branch `wip/epic-6474-feature-b-s1`, production code as of `2613725bc` (unchanged since). Gate is 80 % kill
rate on each stack touched. S4 touched the backend only.

## Backend

**S4's backend meets the gate on both runs: run A 90.00 % (45 of 50) after one kill round, up from 78.00 % (39 of 50); run B 84.21 %
(32 of 38) as reviewed**, on the lines S4 changed (`git diff -U0 b50137bff HEAD`, counter `scratchpad/b-s4/mut-count.py`). Tests only,
no production edit. Every run A mutant left is equivalent or unreachable (see below). Run B already met the gate; its six survivors
got tests too, proven by a deliberate break rather than a second Stryker run.

| run | score | mutants | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| run A (S4 as reviewed), changed lines | 78.00 % | 50 | 39 | 8 | 0 | 3 | — |
| **run A kill round**, changed lines | **90.00 %** | 50 | 45 | 5 | 0 | 0 | 3 m 19 s |
| **run B (S4 as reviewed)**, changed lines | **84.21 %** | 38 | 32 | 4 | 0 | 2 | — |

The kill round re-ran only `EffectiveAccess.cs` and `StoredUnitKind.cs` (config `stryker.6474b.S4.backend.killA.json`, same test filter as
run A, whose `Tests.Modules.Access` and `Tests.Models` terms already take in the new classes). The run A total adds `AppliesTo.cs`
(1 of 1 killed in run A, not re-run). One `EffectiveAccess.cs:175` mutant became a compile error in the kill round and drops out of
the count; the file still has 43 counted mutants on changed lines.

Configs, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs>/stryker.6474b.S4.backend.<run>.json --output <abs>/out-S4-<run>`. The output folders are not committed.

### Per file, changed lines (score / mutants / killed / survived / no coverage)

| file | before | kill round |
| --- | --- | --- |
| `Models/Authorization/AppliesTo.cs` | 100.00 % / 1 / 1 / 0 / 0 | not re-run |
| `Models/StoredUnitKind.cs` | 33.33 % / 6 / 2 / 3 / 1 | 66.67 % / 6 / 4 / 2 / 0 |
| `Modules/Access/Domain/EffectiveAccess.cs` | 83.72 % / 43 / 36 / 5 / 2 | 93.02 % / 43 / 40 / 3 / 0 |
| **run A total** | **78.00 % / 50 / 39 / 8 / 3** | **90.00 % / 50 / 45 / 5 / 0** |
| `API/ReportOwnerWriteAccess.cs` | 100.00 % / 3 / 3 / 0 / 0 | not re-run |
| `Modules/Licensing/Adapters/Http/LicenseGuardAttribute.cs` | 80.95 % / 21 / 17 / 3 / 1 | not re-run (tests added, break check below) |
| `Modules/Licensing/Domain/FreeTierLimit.cs` | 100.00 % / 5 / 5 / 0 / 0 | not re-run |
| `Modules/Licensing/Domain/FreeTierLimits.cs` | 33.33 % / 3 / 1 / 1 / 1 | not re-run (tests added, break check below) |
| `Modules/Reports/Application/ReportMetricSeriesByOwner.cs` | 100.00 % / 3 / 3 / 0 / 0 | not re-run |
| `Modules/Reports/Application/ReportOwnerLookup.cs` | 100.00 % / 3 / 3 / 0 / 0 | not re-run |
| **run B total** | **84.21 % / 38 / 32 / 4 / 2** | not re-run |

### Kill round

New classes only; the approved oracle classes `EffectiveAccessTest` and `LicenseGuardAttributeTest` are unchanged.

| mutant (before) | killed by |
| --- | --- |
| `EffectiveAccess.cs:152` `return false` to `true` (a System row read as a unit row) | `EffectiveAccessAdministersTest.A_System_Admin_row_alone_administers_no_unit` |
| `EffectiveAccess.cs:165` `!Reaches` to `Reaches` | already killed by the oracle `EffectiveAccessTest` in the kill round; run A's "Survived" did not reproduce (inverting the line by hand turned six oracle rows red) |
| `EffectiveAccess.cs:170` admin-rule translation to `Role` | `EffectiveAccessAdministersTest.An_admin_rule_on_all_units_writes_every_Team_and_Portfolio` |
| `EffectiveAccess.cs:175` `==` to `!=` (no coverage) | `EffectiveAccessAdministersTest.A_Viewer_rule_administers_no_unit` |
| `StoredUnitKind.cs:30` refusal text to `""`, `$""` | `StoredUnitKindTest.A_stored_scope_that_names_no_level_is_refused_as_a_unit` |
| `LicenseGuardAttribute.cs:30` `return` removed after the 500 (no coverage) | `LicenseGuardAttributeRefusalTest.Without_a_licence_service_the_guard_answers_500` (the mutant reads the missing service and throws); by reading, not probed |
| `LicenseGuardAttribute.cs:45` `return` removed after the premium refusal | `LicenseGuardAttributeRefusalTest.A_premium_refusal_is_not_replaced_by_the_limit_message` |
| `LicenseGuardAttribute.cs:65` `\|\|` to `&&` | `LicenseGuardAttributeRefusalTest.Without_the_structure_query_the_limit_check_answers_500` |
| `LicenseGuardAttribute.cs:89` `FirstOrDefault` to `First` | `LicenseGuardAttributeRefusalTest.A_structure_without_the_counted_level_names_the_unit_by_its_level_key` |
| `FreeTierLimits.cs:21` `Enum.IsDefined` to `true`; `:24` refusal text (no coverage) | `FreeTierLimitsTest.A_level_role_with_no_limit_is_refused_with_the_roles_that_have_one` |

Break check: run A's rows are the kill round's `killedBy`. For run B, lines 45, 65, 89 and `FreeTierLimits.cs:21` were broken by hand in
one build (line 79 given a `!` so the `&&` mutant compiles) and the four tests went red; the source was restored with `git checkout`.

### Mutants left, with the reason each is equivalent or unreachable

| location | mutation | verdict |
| --- | --- | --- |
| `EffectiveAccess.cs:104` | `ownerGives > 0` to `>= 0` | equivalent: with `ownerGives` 0 the key row passes only when its own role gives 0 on that unit too (a role foreign to the unit), and such a row reads, writes and administers nothing |
| `EffectiveAccess.cs:161` | `\|\|` to `&&` in `Reach.Administers` | equivalent: a rule only applies to all units with Viewer or Unit Admin; Unit Admin administers every level and Viewer none, so both sides always agree |
| `EffectiveAccess.cs:237` | `>` to `>=` in `HigherOn` | equivalent: on a unit a tie is either the same role, or two roles that both give 0 there and so read, write and administer nothing |
| `StoredUnitKind.cs:39` | `ignoreCase: false` to `true` | equivalent: the ordinal `LevelKeys` check before it lets only exact-case level keys through |
| `StoredUnitKind.cs:44` | refusal text to `$""` | unreachable today: building the exception formats the unit, whose `ToString` asks for `Role`, which throws first for any off-level unit. The refusal still happens (the test accepts either exception); the message is a production defect, see below |

Defect found, not fixed (no production change in this round; owner: product code of the shared kernel): `StoredUnitKind.KindNamedBy`
passes the `UnitId` as `actualValue` to `ArgumentOutOfRangeException`, and the record's generated `ToString` reads `Role`, which throws
`InvalidOperationException` for a level that is neither Team nor Portfolio. The reader gets the unit's message instead of the stored-kind
one. Fix: pass `unit.Level` (or a formatted string) as `actualValue`.

### Runs

- `Lighthouse.Backend/Test-Fast.ps1` (builds first): "Passed! - Failed: 0, Passed: 13223, Skipped: 0, Total: 13223".
- Stryker run A kill round: "The final mutation score is 88.16 %" (both mutated files, all lines), 89.80 % (44 of 49) on their changed
  lines, 90.00 % (45 of 50) with `AppliesTo.cs`, 3 m 19 s.
- Stryker run B: not re-run (`not measured` after the new tests).
- Full gates (`dotnet build`, filtered `dotnet test`): not run in this round.
