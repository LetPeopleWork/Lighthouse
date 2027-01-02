# Resume: Story 6966 after A-S4

Written 2027-01-02. Part A has five slices: S1 to S4 are done, **S5 is next**. After S5 come the whole-candidate review,
EXAMINE and the last gates of part A. B0 starts beside that EXAMINE in its own worktree, U follows, then a hold (O24).
B starts only on the maintainer's word.

Start with `/afk story 6966, part A, from S5`. Feature: `docs/feature/story-6966-a-set-up-once-on-graphql/` (nwdes, no lane).
Decisions: `feature-delta.md` in this folder. Briefs for the agents: `briefs.md`. What proves the rules of deleted host tests: `deleted-host-tests.md`.

## What the maintainer chose for this run

- Each slice wraps up with refactor, review and mutation, and is pushed on its own once its gates are green.
- Own unpushed commits may be rebased onto `origin/main` whenever it moved, for all of part A. Both builds after each rebase,
  regenerate the GraphQL schema, stop on a conflict that is not trivial, never force.
- No 5-minute review window: this Story counts as continuous improvement.
- Hold after U. The full backend run stays, once per slice, and so does the full frontend run.
- Story 6980 and Story 7034 had priority for heavy runs on 2027-01-01. Ask again which sessions are running.

## Rigor

S5 `standard` (crafter and designer `sonnet`, reviewers `haiku`), B0 `thorough` (`opus`, `sonnet`), U-S1 and U-S3 `standard`, U-S2 `thorough`.

## Lessons for the briefs

- A service that gets a new constructor argument breaks the tests that build their own service list. Find them with
  `git grep -n "NameOfTheService>" -- '*.cs'` and run each.
- Every new class that adds a field to the schema goes on the list in `AccessModuleBoundariesArchUnitTest`
  (`OtherOutsideTypesReachingTheApplication`). S3 forgot it, and only the full backend run showed it.
- Marking REST addresses as replaced raises `OtherDeprecatedOperations` in `MetricsRoutesAreDeprecatedTest` by their number.
- Agents stop at 40 turns. Ask the crafter to hand back after the behaviour-free move, commit it, then send them on.
- Give the slice reviewer the table of deleted host tests from the start.
- Moving a read from REST to GraphQL breaks the tests that fake the network at the axios adapter, in other modules too:
  the schema-backed kits in `src/tests` (`MetricsReportKit`, `PrintedMetricsReportKit`, `ChangedMetricsReportKit`) and the
  `...OutsideTheTab` tests. S3 broke 16 files that way, and only the full frontend run showed it. Before the review, search
  `src` for the old address and run `pnpm test --changed`. The helpers are `tests/blackoutDaysAsked.ts` and `tests/levelsAsked.ts`.
- A change that writes an entity with a version can be overtaken by another save between its check and its write. REST answers
  409 through a filter; over GraphQL it is an unexpected error until the field catches it (`OvertakenSave`). Ask for a row
  on it in the oracle. Only S4's slice review found it.
- Two modules of the frontend that need the same converter take it from `services/Api`; one importing the other's index
  closes a circle through `ApiServiceContext`.
- Leave the generated nwdes documents out of a reviewer's bundle; they double its size.
- Run the two mutation halves one after the other. Leave whole-page tests out where a smaller test covers the lines.

## To show the maintainer at the hold of part A

- Host decisions H1 to H11, and the `SetUpLicence` row in the licensing architecture test.
- The S1 slice-review record says rejected, and the second S2 record is thin: the other answers are in the first one, at `89cbde7d6d`.
- H12: should the server say per tracker whether the connection wizard shows its item types step? Recommended, as a small change of its own.
- H13: "Linear does not use types; nothing to map." could read "This connection does not use item types; there is nothing to map."
- EXAMINE may stumble over E3: it says a person is told that the System Admin right is missing. GraphQL says "You are not
  allowed to do this.", from the gate all changes share since Story 6967; REST answers a bare 403.
- The `...OverGraphQl` classes that were over the CI test-time budget are within it since Story 7042 shares one schema between the tests.
- The examine command for S1 to S5 is built beside S5, on the Playwright page objects.
- Found by the S3 review and older than this Story: adding, renaming or removing a level does not read the upgrade notes again
  (`UpgradeNotesBox`, on the same tab), nor the "mapped on" column. Both can show an old answer until the page is opened again.
- Older bug, found by the CSV browser test and fixed in `ec35ad2fb0`: a second click on a settings area while its first page
  was still loading left the page empty. CI had hidden it behind its retries. No ADO Bug was created for it.
- EXAMINE may also stumble over E11: when someone else changed the item types, the public answer says so, but the app says "Could not
  save. Try again.", as it did before this Story. Published expectations cannot be reworded in nwdes, so E3 and E11 stay as written. If
  the examiner finds one unmet as `expectation_defect`, it is removed after the first EXAMINE, because O1 says that nothing changes for the user.
- A level change that somebody else's overtook is refused with the reason `NOT_ACCEPTED`, a change of a mapping with `CHANGED_MEANWHILE`. The
  sentences are right in both, and no page reacts to the reason (H8), so it was left. The approved test of S3 pins it.
- For the finalize: `ARCHITECTURE.md` section 4 does not name `Adapters.GraphQl`, `Mapping`, `Structure` and `Units` of the organisation set-up yet.
- Two older gaps the maintainer asked to fix here (O25, O26): the scatterplot marks the days of recurring rules, and the Cycle Times part of a
  unit's settings uses the organisation's word. Its heading now reads "Cycle Time" instead of "Cycle Times" where nobody changed the word.
- E16 and `AppSettings/FeatureOrdering`: marked deprecated without a field of its own name, because the switch `FeatureOrdering` among the
  optional features does the same (O6).
- `RenameLevelTest` (63 s on CI) starts a host and was not on the list of slow tests of this Story: a follow-up.
- Notes of the whole-candidate review (accepted at `1e5f981ba3`), all left as they are:
  - `blackoutDays` has no limit on the width of its range. The metric reads over REST have none either. Not measured.
  - The server's refusals about cycle times ("Duplicate cycle time name ...", "A cycle time name is required.") use the built-in word, not the
    organisation's. The editor refuses the same things first, in the organisation's word. To ask: fix it with the cycle times in B-S2?
  - `1e5f981ba3` is typed `test` and also takes two needless checks out of `TimeBlackoutOverlay.tsx`; it should have been two commits.
  - `CycleTimesEditor` has a property `validationErrors` that nobody sets. Older.
  - `ApiServiceContext` still calls the levels port `levelService`.
