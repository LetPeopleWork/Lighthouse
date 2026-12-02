# Epic 6474 feature C — levels in Organization, the upgrade notes, rename a level, Teams only

Delivered 2026-12-01 (one fix on 2026-12-02). Feature C of four of Epic 6474 "One structure": DISCUSS slices 05, 05b, 06
and 15, ADO Stories 6487, 6503, 6488 and 6497. Workspace: `docs/feature/epic-6474-c-levels-in-organization/` (nwdes
feature `epic-6474-c-levels-in-organization`, slices S1 to S4). Product authority:
`docs/feature/epic-6474-one-structure/feature-delta.md`.

## What was delivered

The two levels become visible and, for System Admins, changeable. Nobody's numbers change.

- **S1, slice 05 (Story 6487): the levels on Structure & terms.** Organization's "Terminology" tab is now "Structure &
  terms" and opens with a read-only Levels box: one row per level with its number and its unit and item words.
  `GET /api/latest/levels` serves it, and the structure words in Terminology are answered from the levels.
- **S2, slice 05b (Story 6503): the "After the upgrade" box.** A System Admin sees what the first upgrade found: a unit
  that reads no item types, and an item type that sits on both levels of a connection. A type line can be dismissed
  (the dismissal is kept per connection and type); a unit line goes away by itself once a type is ticked.
- **S3, slice 06 (Story 6488): rename a level.** A Premium System Admin renames a level's unit and item with Edit in the
  Levels box (`PUT /levels/{id}/names`, event `LevelRenamed`). The Terminology list no longer lists the eight structure
  words, and `PUT /terminology` refuses them with 400 once the levels exist.
- **S4, slice 15 (Story 6497): Teams only.** A System Admin removes the empty level 2 and adds it back (event
  `LevelRemoved` on removal). Add-back uses the seeded names (Portfolio, Portfolios, Feature, Features). Removal and
  add-back commit by compare-and-set on `OrganisationStructureRecord.ConcurrencyToken`. A Portfolio create that loses
  the compare-and-set to an unrelated structure write tries again at most twice. While level 2 is removed, a Portfolio
  create is refused with 409. The Overview and navigation show no Portfolios, Features or Deliveries at one level. ADR-011
  replaces ADR-010 (`docs/product/architecture/ADR-010.md`, `ADR-011.md`).
- **After the feature, on 2026-12-02 (`ca7d754cc`):** the Levels box lost its role column ("Where the work is done" and
  "Groups the level below"), at the maintainer's request; it repeated what the level number says.

## Commits

Code and test commits by slice. The run records (`chore: record …`), the design documents and the mutation records are in
the same range and are not listed. Commits by other work on `main` in the same range (the unit-port work of Story 6370,
the Postgres 19 move of Story 6739, dependency updates) are not feature C's.

| Slice | Commits |
|---|---|
| S1 | `1b21ba395` oracle, `0f8cd5276` feature, `fb8a677b8`, `c217cefed`, `899957c39`, `4e80e7767` refactors, `581fe17fe` mutation tests, `9887da89f` fix |
| S2 | `4e15f9a4d` stubs, `a06b6e135` feature, `39628408f`, `1dc1f9514`, `a2e48a49c`, `ff191cda6`, `c261f9c5d`, `2dc9e07bd` refactors, `ea47b001c` fix, `33257d7ab` mutation tests |
| S3 | `40b13d9ed` stubs, `90a0dbbc2` feature, `9245132f2`, `8e1cac438`, `d5d8dcf51`, `649e82242` refactors, `b923a7b8f` fix, `fbaccef99` mutation tests, `fec14c129`, `83d740604` test follow-ups |
| S4 | `66f1af022` stubs, `9345d686c` feature, `8c12fd622`, `313e1bc2a`, `52e877f32`, `a96e8dfd6`, `c7b956397`, `62306f9e3` refactors, `c31d99880` fix, `a8b499ee6`, `93b78c585`, `ba454e3bb`, `d009ce655` tests |
| Whole feature | `ae3ca7364`, `dcfad2d91` refactors, `faf8508f7` usage-data page, `ca7d754cc` role column dropped |
| Records | whole-candidate review `7563c5e02`, EXAMINE `b130a5299`, final mutation run `b30bc077f` |

## Gates

- **Slice reviews:** every slice's oracle review, slice review and mutation run passed. S4's review recorded that the
  craft changed seven tests outside its oracle; the host accepted all seven as owned by S4 (see its feature delta).
- **Design:** S4's concurrency rule was modelled in Quint (`models/level_removal.qnt`); the model's mutants refuted a
  check-then-act removal and a retry that re-reads only the token, which is why ADR-011 exists.
- **Whole-candidate review:** accepted (`7563c5e02`). Two refactors followed from it (`ae3ca7364`, `dcfad2d91`).
- **EXAMINE:** accepted (`b130a5299`). Three expectations (E5, E11, E15) cannot be observed source-blind, because the
  admitted probes run only the test suites and not a running instance. The maintainer waived each one on 2026-12-01 and
  each waiver names the tests that cover it.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Deferred by the maintainer (2026-12-01) to the Epic 6474 wrap-up or the release before it, in case a later Epic changes the same screens. |
| Screenshots | Deferred by the maintainer (2026-12-01) to the Epic 6474 wrap-up or the release before it, in case a later Epic changes the same screens. |
| Demo data | N/A: the levels are seeded for every install, so the demo instance already shows the Levels box; the demo units are created through `IUnitStore` on those two levels, and renaming or removing a level acts on the structure row, not on demo records. `DemoDataFactoryTest` needs no change. |
| Website assets | N/A for the whole of Epic 6474 (maintainer, 2026-12-01): the next website story is n-level hierarchies, with Epic 6455. No image under `docs/assets` changed in this feature, so no hot-linked image moved. |
| Clients (CLI, MCP) | Deferred to slice 14 (feature D, Story 6496): the 400 on structure keys in `PUT /terminology` and the 409 on Portfolio create break clients until that major client release; accepted because nothing is released before the whole Epic. |
| Context map, `ARCHITECTURE.md` | Done in this commit. ADR-270's Organisation set-up row, its events table (`LevelRenamed`, `LevelRemoved`; no context reacts to them yet) and its glossary (Structure & terms, Upgrade notes, Renaming a level, Removing and adding back a level, and updated Level, Terminology, Work level and Levels above) match what shipped. `ARCHITECTURE.md` §4 describes the level administration. |
| Usage-data event | Done: `LevelRenamed` = 34 and `LevelRemoved` = 35 are in `UsageDataEventName` (backend and frontend), sent name-only by the page after a saved rename and a saved removal, and listed in `docs/settings/usagedata.md` (the "A level was renamed" and "A level was removed" rows). Add-back, S1 and S2 emit nothing, as DEVOPS decided. |
| Mutation | Done per slice, each stack at or above 80 % (`mutation/results-S1.md` to `results-S4.md`, `results-final.md`): S1 backend 93.55 %, frontend 87.23 %; S2 backend 100 %, frontend 84.78 %; S3 backend 97.42 %, frontend 96.63 %; S4 backend 88.06 %, frontend 98.00 %; final cross-slice refactor backend 100 % (23 mutants), frontend 100 % (10 mutants). |
| Release notes | N/A; written at /release. |

## Decisions taken in AFK mode, worth a look

- The per-level Data Freshness values stay on Refresh & ordering. Feature B planned to move them to each level's page,
  but no level page exists yet, so they move with Epic 6476 or 6455.
- Copy the sketches did not cover: the Levels box reads "Your organization has one level." after level 2 is removed; a
  failed dismiss, remove or add back reads "Could not save. Try again."; the disabled Remove explains itself in a tooltip.
- A level 2 added back gets the seeded names, not the last names (maintainer, 2026-12-01).
- A unit whose connection no longer exists reads "{unit} reads no {work item} types and is not refreshed until one is
  ticked." (no brackets); a type line for a connection that no longer exists is not shown (maintainer, 2026-12-01).
- `PUT /terminology` refusing the structure words and the 409 on Portfolio create break the clients until feature D.
- ADR-010 and ADR-011 keep nwdes's file names, as feature B's ADRs did.
- EXAMINE's observation gaps were waived in the maintainer's name.

## Left open (follow-ups)

- `OrganisationStructureMigrator`: S4's run scored the file at 43.48 %, because the file is mutated whole and no slice
  mutated its older code (first-start refusals, the race with another instance, the loss notices). Its scenarios live in
  `API.Integration` and `Integration.Containers`, which the mutation config leaves out. Needs its own run with port scenarios.
- `UnitLifecycleService` lines 36 and 55: the save of the connection's item-type list after a refused Team or Portfolio is
  not read by any test in the mutation filter. Not feature C's code; for the owner of the item-type narrowing.
- Possibly flaky under load, not reproduced here: the `usageDataEvents.test.ts` test "hands in what it noticed when the
  tab is put away", and `RbacSettingsNoDirectRole`. Re-run alone before treating a red as a regression.
- The crafter's fast loop never runs host tests, so a change that only a wire contract or `API.Integration` test sees shows
  up at the slice gates, not in the loop.
- The per-level Data Freshness values stay on Refresh & ordering until Epic 6476 or 6455.
- EXAMINE gaps E5, E11 and E15 stay waived; they need a running instance to observe.
- `ARCHITECTURE.md` §4 still lists five events in the open-host rule (`OrganisationSetupIsAnOpenHostArchUnitTest`); the
  test does not name `LevelRenamed` and `LevelRemoved`, so the rule text was left as the test has it.
