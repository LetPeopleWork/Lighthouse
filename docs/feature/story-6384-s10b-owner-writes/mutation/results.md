# Mutation results: Story 6384 S10 B

Run 2026-12-10 on frozen code, rebased onto `origin/main` `fbdfd1e1c`. Fast tests only (no web host, no container, no
live tracker). Config: `stryker.6384-b.backend.json`.

**On the changed lines: 88.7 %** (47 of 53 mutants killed). The first run scored 41 of 53; it showed that no fast test
covered the Feature half of the backdated blocked spells. `BackdatedBlockedSpellsTest` (three rows) closes that, and a
second run on that file alone killed 9 of 9.

| File | Killed | Of |
|---|---|---|
| `ManualFeatureOrder.cs` (new) | 19 | 22 |
| `BackdatedBlockedSpells.cs` (new) | 9 | 9 |
| `OwnerSettingRefusals.cs` | 7 | 7 |
| `FeatureRankingService.cs` | 6 | 6 |
| `FeaturesController.cs` | 3 | 5 |
| `DemoBlockedHistoryBackfillHandler.cs` | 2 | 3 |
| `FeatureRankSeeder.cs` | 1 | 1 |

Not killed by the fast tests:

- `ManualFeatureOrder.cs`: three early returns on an empty list. Without them the code writes nothing either, so two
  change nothing that can be seen; the third skips a read.
- `FeaturesController.cs`: two on whether a child item is blocked when it has no Team. That line only moved here.
- `DemoBlockedHistoryBackfillHandler.cs`: the demo portfolio's write, covered by the slower
  `Slice05DemoPortfolioBlockedHistoryScenarios`, which this run leaves out.

The services of S4 are not in the run: their change is a parameter in place of a property, which the compiler and the
architecture rule check.
