# Story 6377 (S07a): WorkItemService split into the Team and Portfolio refresh

Delivered 2026-12-13. Story #6377 of Epic 6455 (improvement item S07a of the modular-monolith catalogue).
Workspace: `docs/feature/story-6377-s07a-split-workitemservice/`.

## What was delivered

No behaviour change: what Lighthouse downloads, stores and shows is the same; the work is how the code is cut.

- **S1. The remaining-work refresh has its own owner.** The default Feature size and the remaining-work refresh left
  `WorkItemService` for `DefaultFeatureSize` and `RemainingWorkRefresh`. Pushed at `5000bca50`.
- **S2. The Portfolio half is its own set of classes.** `PortfolioFeatureRefresh` behind `IPortfolioFeatureRefresh`,
  with `FeatureSync`, `FeatureDownload`, `ParentFeatureRefresh` and `FeatureTransitionWriter`, the one writer of
  Feature state transitions. Pushed at `04da7bca0`.
- **S3. The Team half is its own set of classes.** `TeamWorkItemRefresh` behind `ITeamWorkItemRefresh`, with
  `TeamItemSync`, `TeamItemDownload` and `WorkItemTransitionWriter`, the one writer of work item state transitions;
  `IncrementalSync` and `StateTransitionRules` are shared by both halves. Pushed at `25a518615`.
- **S4. `WorkItemService` is gone.** `TeamDataService` and `PortfolioUpdater` call the two ports; the old interface,
  class and registration are deleted, and an architecture test forbids their return. Pushed at `b7a7a2d3b`.
- **S5. The capability tests sit with their module, and the docs say what shipped.** Two capability tests moved to
  `Tests/Modules/TrackerIntegration/Application`; ADR-270, `ARCHITECTURE.md`, the ATDD policy and the brief name
  the new classes. Pushed at `b3d99ec92`.

Gates: every slice ran the full filtered suite (last: 18656 passed, 0 failed, build 0 warnings). Mutation: S1 100 %,
S2/S3 Feature half 85.57 %, Team half 83.05 %; S4 and S5 had nothing new to mutate (`mutation/results.md`).

## What was learnt

- **Run the full suite at every slice, not only the fast tests.** A2 (the slice before this Story) was green on the
  fast tests and had 50 failures in the full suite.
- **A logger recorded by type stops hearing a class that moves.** Fixtures that listened on
  `ILogger<WorkItemService>` lost the warnings once the code moved; `RecordingLoggerFactory` listens by namespace
  prefix instead.
- **A full type or namespace name in a `private const` of a test trips the pattern-role ratchets.** Build such
  strings from `typeof(...).Namespace`.
- **A test filter on an abstract base class selects nothing.** Name the concrete classes and check the count with
  `--list-tests`.
- **Moving a test class out of a namespace drops it from every filter built on that namespace.** The EXAMINE
  architecture command missed the moved capability tests until it named them (`83d08ab41`).
- **Every verification log needs its command line and commit on line 1.** Two slice reviews rejected logs without.

## Knowingly left open

- About 32 S2/S3 mutants stay alive, each listed in `mutation/results.md` with the test that would kill it. The gate
  is met; they are input for the Epic wrap-up's check of which host tests can move down.
- Four controller tests still end in `...FromWorkItemService` (`PortfoliosControllerTest`, `TeamsControllerTest`).
  The names are stale; the tests are right.

## Review and EXAMINE

The whole-candidate review accepted with no findings (`37457f656`). EXAMINE met E1–E3 and E5–E8. It judged E4 unmet
because `git grep 'disable S107'` also matches the one `disable S1075` file (`StubOAuthProvider.cs`); counted on the
rule alone the list goes 19 → 18, as E4 says. The maintainer waived E4 as an examiner miscount on 2026-12-13.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, the Story changes no behaviour |
| Screenshots | N/A, nothing a user sees changed |
| Demo data | N/A, no new data shape |
| Website assets | N/A, nothing to market |
| Lighthouse-Clients (CLI/MCP) | N/A, no API change |
| Context map and `ARCHITECTURE.md` | Updated in S5 (`ccf2f61e1`) |
| Usage data | N/A, no new user action |
| Mutation | Recorded in `docs/feature/story-6377-s07a-split-workitemservice/mutation/results.md` |
| Release notes | N/A, behaviour-free improvement |
