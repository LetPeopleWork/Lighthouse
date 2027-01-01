# Resume: Story 6966 after A-S3

Written 2027-01-01. Part A has five slices: S1, S2 and S3 are done, **S4 is next**, then S5. After S5 come the
whole-candidate review, EXAMINE and the last gates of part A, then a hold. B0, U and B start only on the maintainer's word.

Start with `/afk story 6966, part A, from S4`. Feature: `docs/feature/story-6966-a-set-up-once-on-graphql/` (nwdes, no lane).
Decisions: `feature-delta.md` in this folder. Briefs for the agents: `briefs.md`. What proves the rules of deleted host tests: `deleted-host-tests.md`.

## What the maintainer chose for this run

- Each slice wraps up with refactor, review and mutation, and is pushed on its own once its gates are green.
- Own unpushed commits may be rebased onto `origin/main` whenever it moved, for all of part A. Both builds after each rebase,
  regenerate the GraphQL schema, stop on a conflict that is not trivial, never force.
- No 5-minute review window: this Story counts as continuous improvement.
- Hold after part A. The full backend run stays, once per slice, and so does the full frontend run.
- Story 6980 and Story 7034 had priority for heavy runs on 2027-01-01. Ask again which sessions are running.

## Rigor

S4 `thorough` (crafter and designer `opus`, reviewers `sonnet`), S5 `standard` (`sonnet`, `haiku`).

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
- Run the two mutation halves one after the other. Leave whole-page tests out where a smaller test covers the lines.

## To show the maintainer at the hold of part A

- Host decisions H1 to H11, and the `SetUpLicence` row in the licensing architecture test.
- The S1 slice-review record says rejected, and the second S2 record is thin: the other answers are in the first one, at `89cbde7d6d`.
- Three proposals for part U: read the unit again after a settings save on every level; offer only connections that fill the
  level, on create and on edit; show the wizard's placeholder and help text on every level. Once accepted, O1 names them.
- EXAMINE may stumble over E3: it says a person is told that the System Admin right is missing. GraphQL says "You are not
  allowed to do this.", from the gate all changes share since Story 6967; REST answers a bare 403.
- Seven of the ten classes over the CI test-time budget are `...OverGraphQl` classes. Each case builds its own container,
  database and schema. Building the schema once per class would help them all: an improvement item of its own.
- The examine command for S1 to S5 is built beside S5, on the Playwright page objects.
- Found by the S3 review and older than this Story: adding, renaming or removing a level does not read the upgrade notes again
  (`UpgradeNotesBox`, on the same tab), nor the "mapped on" column. Both can show an old answer until the page is opened again.
