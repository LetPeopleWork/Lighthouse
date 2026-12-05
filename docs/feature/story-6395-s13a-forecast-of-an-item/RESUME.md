# Resume notes — S13 A (story-6395-s13a-forecast-of-an-item), HOLD 2026-12-05 evening

Paused because the machine shut down. Nothing after `71343216a` (A2) is pushed; the maintainer chose one push
after the whole feature (candidate review, final mutation, EXAMINE, finalize).

## State
- A1, A2: on `origin/main`, CI green.
- A3: done locally. Slice re-review accepted (`83ae2c88e`); full gates clean at `83ae2c88e` (17,897 passed; only the
  2 Licensing worktree failures and the 2 A4 oracle tests, RED by design).
- A4: oracle approved (`d69b6531f`). Craft about half done: `85349e0bd` (type split), `a7495ade2` (the round writes
  through the store; the dependency path takes the forecasts), `0285bf861` (harnesses register the store). Any further
  commits and saved work-in-progress: see `~/.cache/nwdes/story-6395-s13a/s4-wip/` and the A4 crafter's hand-back.
- Design: r13 to r15 (`f0c010017`, `2243604ab`, `118297d73`) are not yet design-reviewed. Review them together,
  on a clean tree, before the A4 slice review.

## Still to do for A4
1. `Test-Fast` on the latest A4 commit and fix what is left (the run before `0285bf861` had 134 failures, mostly
   harnesses missing the store registration).
2. Write-back to the port: apply `~/.cache/nwdes/story-6395-s13a/s4-wip/s4-writeback-wip.patch`, then update its tests.
3. Delivery, Promises and the 3 delivery controllers to the port, using the reads without forecasts on
   `IDeliveryRepository` (D11). Drop the temporary Delivery members and the `EndFor` overload for lists of
   completion forecasts.
4. Cut the readers list to `[DeliveryRepository, FeatureRepository, PortfolioRepository]`.
5. Move `DeliveryJointForecastIntegrationTest` rows down a layer, in a separate `test(...)` commit.
6. Done set: S1–S4 oracles, the load-shape set (all of `API/Integration/FastWithManyFeatures`,
   `ItemForecastStoreMaterialisationTest`, `MovedRoutesLoadForecastRowsOnceScenarios`), `Test-Fast`, `dotnet build`.
   Then the craft record.
7. Design review r13–r15; A4 slice review (Sonnet); A4 gates in a worktree.

## Then
A5 (Opus, thorough): remove the navigations and the including reads, empty the readers list, KPI 13 after-run on a
copy of `/storage/repos/Lighthouse-kpi13-baseline/LighthouseAppContext-2026-12-05.db`, ADR, ARCHITECTURE.md. Then one
narrow mutation run on the lasting-logic files (store, `ItemForecast`, the round's write path, the new readers), with
the 2 obligations in `mutation/results.md`. Then the whole-candidate review, EXAMINE (observation-gap waivers allowed),
the finalize checklist and the single push, with CI watched.

## Standing rules from this session
- Every role's root context is `~/.cache/nwdes/story-6395-s13a/root-context.md` (includes the load-shape rule and
  the move-tests-down rule).
- Mutation runs only once, after A5, on files with lasting logic. Not per slice.
- Open findings to settle before the candidate review: the load guard drives services, not controllers (medium);
  DeliveryRules validate and DeliverySources preview have no load guard (host-accepted).
- Worktrees made this session for gates (the maintainer removes them): `/storage/repos/Lighthouse-gates-s13a`,
  `-gates-s13a-s3`, `-gates-s13a-s3b`.

## Update from the A4 crafter's final hand-back (after the notes above)
- Two more A4 commits: `34f166c7f` (the Reality Check and Refinement port fixtures register the store;
  `PortFixtureLifetimes` forwards both forecast ports to `ItemForecastStore`; the `ItemForecast` row in
  `KernelCatalogue.cs` now claims Shared, because Work Items' `DependencyFacts` uses it) and `9941b63ae` (write-back asks
  the forecast port; new double `TestDoubles/ForecastsOfTheFeaturesItIsShown.cs`). Write-back is DONE: do not apply
  `s4-wip/s4-writeback-wip.patch` again.
- Reviewer checks: the `KernelCatalogue.cs` edit (the file is in this feature's handoff; does it stale an earlier
  slice's approval?) and the arrange change in `RecurringBlackoutRulesWriteBackIntegrationTest`.
- Test-Fast on HEAD is NOT measured (the last run was killed by the shutdown).
- Remaining A4 work: Test-Fast; Delivery, Promises and the 3 delivery controllers to the port (the
  `IDeliveryRepository` reads without forecasts; `Delivery.CalculateMetrics` and the teams-without-forecast question
  take the forecasts; `DeliveryCompletionForecast.Build(features, forecasts)`; the projector and the snapshot and
  publishing handlers ask the port with `ForecastParts.Completion`); readers list; the move-down of
  `DeliveryJointForecastIntegrationTest`; done set; craft record.
