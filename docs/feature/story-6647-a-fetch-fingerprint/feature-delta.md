# Story 6647, item A — `FasterUpdates.Slice05FetchFingerprintTest` to unit level

ADO: User Story #6647, "Clean as we go: move the slowest backend host tests down to the service port or unit level"
(unparented, tagged Continuous Improvement). This is the first item worked from it. Its plan is #6647's description
(the rule, how to pick, acceptance criteria, what not to do), written at the close of Story 6537 (T10).

**Inherited [REF]** (linked, not copied):
- `docs/feature/story-6537-t10-backend-rules-at-unit-level/feature-delta.md`: "What makes improvement work different"
  as T10 applied it, the deliberate-break discipline, and the step 6 reading (2026-11-28).
- `docs/feature/story-6537-t10-backend-rules-at-unit-level/evidence/step2/screen.md`, section 5: the row-by-row screen
  of this class. This item's DESIGN rests on it.
- `.claude/skills/test-writing/SKILL.md` and `references/backend.md`.
- ADR-237 (the time budget and the allowlist rules).

## Wave: DISCUSS / [REF] Product facts

DISCUSS for this item is short, because nothing a user sees changes. Answered here rather than skipped:

| Question | Answer |
|---|---|
| Job | A developer waits less for the backend Integration tier, and a broken fingerprint rule fails a unit test in seconds, not a host test |
| Promise | The rules this class pins today (which edits make the next refresh download everything, and why) stay pinned, each by a test that turns red under a deliberate break |
| Sad paths | A rule loses its test; a DTO field stops reaching the model and no test sees it; a moved row passes for the wrong reason |
| Outcome KPI | Class seconds on CI: 39.8 s median today (6 runs, 2026-11-23 to 27) → a few seconds; host rows 47 → about 7 |
| RBAC impact | N/A, because no endpoint, permission or gate changes |
| Lighthouse-Clients (CLI/MCP) | N/A, because no API shape changes |
| Website marketing surface | N/A, because nothing user-visible changes |
| Context map | Work Items context only (`FetchFingerprint`, `WorkItemService`). No new term, no new concept, no domain event published or consumed. ADR-270 unchanged |
| UI surface | N/A, because nothing is shown to a user |
| Improvement backlog check | This item is itself the improvement item |

## Wave: DISCUSS / [REF] Baseline re-count (2026-11-28, against the T10 screen of 2026-11-13)

| Figure | Screen (2026-11-13) | Today |
|---|---|---|
| Rows of the class | 47 (13 plain + 8 + 10 + 10 + 6) | 47 (17 methods, 4 `TestCaseSource` lists); 47 rows in the newest plain CI CSV |
| CI seconds, median | 39.5 s (10 runs) | 39.8 s (6 runs) |
| Allowlist ceiling | 91 s | 91 s |
| On `HostUsersStillToMove` | yes | yes |
| `ConfigurationChanged` asserted in `WorkItemServiceTest` | not found | still not found; the decision lives in `WorkItemService.FetchShape` (`Modules/WorkItems/Application/WorkItemService.cs`, lines 118 to 131) |
| Pins | `FetchFingerprintTest`, `OwnersWhoseFetchMovedTest`, `FetchShapingPropertyGuardTest` | same, now at `Modules/WorkItems/Domain/FetchFingerprintTest.cs`, `Models/OwnersWhoseFetchMovedTest.cs` |

## Wave: DESIGN / [REF] Shape

**Before.** Every row builds a host, seeds a connection, team or portfolio, sends a real PUT, runs one or two refreshes
through the update queue and reads the connector double. The rule under test is one of two things: what
`FetchFingerprint.For` digests, or what `WorkItemService` does when the stored fingerprint differs from the new one.

**After.** Each rule is pinned where it is decided:

| Rule | Decided in | Pinned by (after) |
|---|---|---|
| A changed fingerprint means a full download with reason `configuration-changed`; a missing one means a full download with no reason; an unchanged one means a delta; the new fingerprint is stored after the cycle | `WorkItemService.FetchShape` and its two callers | **new** rows in `WorkItemServiceTest`, team and portfolio |
| Which settings move the fingerprint, which do not, order does not matter, a connection field moves it, owners are independent | `FetchFingerprint.For` | existing `FetchFingerprintTest` rows, plus new cases where a host case has no unit twin |
| Each fetch-shaping field of the settings DTO reaches the model | the controller's DTO → model mapping | **two host rows that stay** (one team, one portfolio): for each field, one PUT, then the reloaded owner's `FetchFingerprint.For` differs from before. No refresh, no queue |
| Moving to another connection purges, a query change does not | the controller's save path | stays on the host (rows 14 to 17; recorded for #6508) |

**Decision D1: the DTO-seam row stays in this class, not in a new `Contracts` class.** The screen proposed one
`Contracts` row. A new contract class would build its own host fixture, and #6647 forbids adding fixtures to split a
class (a split can be slower). The class keeps a host anyway for rows 1 and 14 to 17, so the seam row costs one PUT per
field and no fixture. One row per field would catch a single unmapped field; one row per owner that loops over the fields
catches it too, and names the field in the failure.

**Decision D2: the 34 cases of rows 3, 4, 9 and 10 do not each get a unit twin by name.** `FetchFingerprintTest` already
covers every registered property (`For_ARegisteredPropertyChanges_…`, with `EveryRegisteredPropertyHasACaseInThisFile`) and a
representative excluded list. The crafter checks each of the 16 "changes nothing" cases against the excluded list and adds a
case for any that is missing; each of the 18 "changes the fetch" cases maps to a registered property.

**Counts.** 47 host rows → 7 (rows 1, 14, 15, 16, 17, and the two new seam rows). 42 leave and 2 are added on the host,
so 40 fewer, plus the new unit rows.
**Estimated** saving: 40 rows at about 0.85 s, so about 30 to 34 s of CI time, about 1.8 % of the tier.

**Hexagonal view.**

```
 driving adapter        application                 domain                  driven
 TeamsController ──PUT──> (save path, purge)         FetchFingerprint.For    connector double
 PortfoliosController                               (pure, unchanged)
                         WorkItemService.FetchShape ── compares stored vs new
                         (unchanged)                 ──> full / delta, Reason
 tests before: all 47 rows enter at the controller and run the queue
 tests after:  5 skeleton/purge rows + 2 seam rows at the controller;
               the decision at WorkItemService (unit, doubles); the digest at FetchFingerprint (pure)
```

No production file changes. Patterns weighed: **test at the owner of the rule** (chosen: the decision has one owner,
`FetchShape`); **one contract class for every DTO seam** (rejected for now, D1: a new fixture costs more than it saves);
**property-based test over all settings** (rejected: the registered-property list is closed and already enumerated, so a
table is exact and cheaper).

## Wave: DESIGN / [REF] Slices

| Slice | What it delivers | Host rows leaving |
|---|---|---|
| S1 | `WorkItemServiceTest` rows for the fetch decision (changed → full with reason; missing → full, no reason; unchanged → delta; stored after success), team and portfolio; then host rows 2 and 11 leave | 2 |
| S2 | The two DTO-seam host rows (team, portfolio: every fetch-shaping field through one PUT each, the owner's fingerprint moves); then rows 3 and 4 (18 cases) leave | 18 |
| S3 | `FetchFingerprintTest` gaps closed (owners independent; a state moved between columns; each "changes nothing" case on the excluded list); then rows 5 to 10 (rows 9 and 10 are 16 cases), 12 and 13 leave | 22 |

Each slice: an oracle with a deliberate break per moved rule, RED observed before any craft; the old host rows are
removed only after their new rows are seen red and green. The class stays on `HostUsersStillToMove` (it keeps a host).
The allowlist entry (91 s) stays until five plain CI runs show the class's largest time × 2.1 at or under 34 s; it is
lowered or removed then, with the run ids.

## Wave: DEVOPS / [REF] Platform and usage data

No platform risk: test code only, no pipeline, environment or deployment change. **Usage data: N/A, because the item is
behaviour-free and adds nothing a user can use.**

## Checklist (ticked through DELIVER)

- [ ] Behaviour-free: no production file changes (`git log` over the item's commits on `Lighthouse.Backend/Lighthouse.Backend/`)
- [ ] No rule loses its test: an id table maps each removed row to its new row(s)
- [ ] Each moved rule has a deliberate break, seen red, then restored (`git diff` clean)
- [ ] Host rows only leave after their new rows are red then green
- [ ] Ceilings only go down; no timeout or retry added; no new host fixture
- [ ] No nWave scenario tags; no internal references in comments
- [ ] The test classes touched are left better (test-writing skill)
- [ ] `dotnet build` clean, filtered `dotnet test` green, `Test-Fast.ps1` used inside the slices
- [ ] #6647's table refreshed when the item closes
- [ ] Mutation: N/A, because no production code changes (stated at close)

## Wave: DELIVER / [REF] Maintainer decisions (2026-11-28)

- **Slices S1 to S3 and D1 accepted** as in DESIGN. The seam rows of S2 go in a new partial file of the same fixture
  (`Slice05FetchFingerprintSeamScenarios.cs`), so no new host is built. S1's new rows go in a new
  `WorkItemServiceFetchDecisionTest.cs`, so the 3,400-line `WorkItemServiceTest` is not frozen by an oracle approval.
- **Rigor profile: `standard` for every slice** (acceptance designer and crafter `sonnet`; reviewers and EXAMINE `haiku`).
- UI sketch review: N/A, because nothing a user sees changes. Architecture review owed: none; no shared decision or ADR changes.
- No lane: the item runs in this worktree and is committed here.
