# Slice 53 — S05h Role-specific ports for the remaining small tables

Epic #6507 · ADO #6735 · `@infrastructure` · job_id: infrastructure-only · **Size M–L** · Pick-up group G2 · Added
2026-11-29 (maintainer)

## Goal

No caller injects the generic `IRepository<X>` for a small table any more. Each caller depends on a named,
role-specific port that offers only what it needs, and EF stays in the persistence adapter.

## IN

Callers that inject `IRepository<X>` directly (counted 2026-11-29, `Program.cs` registrations not counted):

| Table | Callers |
|---|---|
| `OptionalFeature` | AppSettingService, DefaultOptionalFeatureApplier, FeatureOrderingApplier, FeatureOrderingPolicyProvider, OptionalFeaturesController, UsageDataGate, UsageDataMasterSwitch |
| `OAuthCredential` | ConnectionHealthService, OAuthService, WorkTrackingSystemConnectionsController, WriteBackService |
| `RecurringBlackoutRule`, `BlackoutPeriod` | BlackoutPeriodService, RecurringBlackoutRuleService |
| `AppSetting`, `LicenseInformation` | AppSettingService, LicenseService |
| `Feature` (generic, next to `IFeatureRepository`) | FeatureRankChangedForecastTriggerHandler, OverTimeFillTarget, WriteBackService |
| `UserProfile`, `ApiKeyPermission` | ApiKeyService, ApiKeyOwnerReconciliationSeeder |
| `RefreshLog` | RefreshLogService |
| `TerminologyEntry` | TerminologyService |

- Named ports per role (readers and stores, names after ADR-270's glossary), placed in the owning context's
  `Application` folder, with the EF implementation in its `Adapters/Persistence`.
- No `IQueryable`, `Expression` or `Func` in the port signatures.
- A ratchet in the same change: an inline list of the files that still inject `IRepository<X>` for a table this Story
  covers. It only shrinks.

## OUT

- Team, Portfolio and connection repositories (S05c, S05e).
- Role interfaces that inherit `IRepository<T>` (`IFeatureRepository`, `IWorkItemRepository`, the snapshot ports …):
  that is S05g's layer 2.
- Changing `GetByPredicate` / `Exists` themselves (S05b).

## Hypothesis

A handful of named reads and writes per table cover every caller. Most callers read one row by key (`Key`,
`OwnerId`, connection id). **Disproved if** a caller needs ad-hoc predicates; that signals a missing read model.

## Acceptance criteria

- [ ] No production file outside the composition root and the persistence adapters injects `IRepository<X>` for a
      table listed above.
- [ ] Ports carry no `IQueryable`, `Expression` or `Func`.
- [ ] The ratchet list exists and shrinks to empty in this Story.
- [ ] Behaviour-free: same answers, same writes. Each new read is proven on SQLite and Postgres where it filters.
- [ ] Mutation score in the touched files does not drop.

## Dependencies

- Hard: S05a (done).
- Soft: S05b. Not needed first: the new ports are EF queries in the adapter and do not use `GetByPredicate(Func)`;
  they take 18 of its 37 in-memory call sites away (AppSetting 7, OptionalFeature 5, OAuthCredential 5, TerminologyEntry 1), so S05b's fix gets smaller.
- Overlap with Epic 6474: `ApiKeyService` and the refresh-log clean-up change in 6474 slice 3, and terminology changes
  with the level names (6474 feature C). Those three groups go last; the rest has no overlap.

## Notes for DESIGN

- `OptionalFeature` rows all carry `Id = 0` and are keyed by `Key`, so a port never looks one up by id.
- `AppSetting` writes are read, then `Add` or `Update`, then `Save` through the change tracker (no compare-and-set; checked at DESIGN 2026-11-29). Keep that; compare-and-set would be new behaviour.
- OAuth credentials hold encrypted secrets; the store goes through the same save path.
- Re-count at pick-up; the table above drifts.

## Slicing

Carpaccio slicing into ≤ 1-day slices happens at this Story's DESIGN, one context or table group per slice, the
6474-overlapping groups last. More than 5 slices means more than one nwdes feature.
