# Mutation results: Story #6375 S05g feature B (role ports without IRepository<T>)

Scope rule (maintainer, 2026-12-04): mutation per slice covers only the repository and adapter files whose change adds a
named read or other logic; a file whose change is a type, base-list or registration swap is left out, with the reason here.

## B1 (S1)

**No run: nothing to mutate.** The slice removes the `IRepository<T>` base from the four Flow metrics snapshot ports and
declares `Add` and `Save` on them (interface declarations, which Stryker.NET does not mutate), and forwards two of the
snapshot repositories by type in `FlowMetricsModule` (a DI registration; a mutant that drops a forward fails the build or
every container test that resolves the port, which the feature push runs in full). The behaviour the slice must keep is
pinned by the oracle (5/5) and the four snapshot repository test classes (12, 14, 19, 2), all green at `a2eaf63af`.

## B2 (S2)

**No run: nothing to mutate.** The five Work Items ports drop the `IRepository<T>` base and declare the members their
consumers call (interface declarations), `Program.cs` forwards the blocked-transition port and `IRepository<T>` to one
scoped `WorkItemBlockedTransitionRepository` (a registration), and the test double `WriteRecordingWorkItemRepository`
drops four forwarding members its interface no longer declares. No named read or other logic was added. Kept behaviour is
pinned by the S2 oracle (2/2), Test-Fast (14458/0), `Slice01ServerMarksStaleTest` (21/21), `Slice08BlockedDrilldownTest`
and the other classes listed in `runs/craft.S2.json`; the B1 re-wired `PercentilesOverTime` integration classes ran
67/67 at the same commit.

## B3 (S3)

**No run: nothing to mutate.** `IFeatureRepository` and `IPortfolioRepository` drop the `IRepository<T>` base and declare
what their consumers call (interface declarations); `Program.cs` registers `FeatureRepository` by type and forwards the
port, `IFeatureListReader` and `IRepository<Feature>` to one scoped instance (a registration, pinned by
`FeatureListReaderRegistrationTest`, which a separate registration turns red). The rest is test wiring: port fixtures
register by type as the host does, and `PortFixtureLifetimes` lists the new forwarders. Kept behaviour: the S3 oracle (3/3)
and the full filtered backend suite at `eae0f1090` (17787 passed, 0 failed).

## B4 (S4)

**No run: nothing to mutate.** `IDeliveryRepository`, `IDeliveryMetricSnapshotRepository` and `IApiKeyRepository` drop the
`IRepository<T>` base and declare what their consumers call (interface declarations); `Program.cs` registers
`DeliveryRepository` by type and forwards the port and `IRepository<Delivery>` to one scoped instance (a registration). No
named read or other logic was added. Kept behaviour: the S4 oracle (2/2), the consumer tests `ApiKeyServiceTest` (38),
`DeliveryMetricSnapshotRecordingHandlerTest` (24), `DemoDataServiceTest` (24), the slice review's runs at `20411d517`, and
the full filtered backend suite at `6622a4f91` (17803 passed, 0 failed).

## B5 (S5)

Run 2026-12-05 against `main` @ `86b99c297`, config `stryker.6375-b5.backend.json` (Stryker.NET, `perTestInIsolation`,
filter: `UpdateServiceBaseTest`, `TeamUpdaterTest`, `PortfolioUpdaterTest`, `ForecastUpdaterTest`, `LicenseGuardAttribute*`,
`UnitReaderTest`, `TeamRepositoryTest`, `PortfolioRepositoryTest`; acceptance and `API.Integration` excluded). 296 mutants
tested across the 8 files, 10 m 18 s.

**Score on the lines B5 changed: 100 % (9 killed of 9 tested, 0 survived).** Stryker.NET mutates whole files, so its
whole-scope score (79.50 %) is dominated by untouched code; every survivor and no-coverage mutant it reports sits on a
line B5 did not change and is out of scope for this slice.

| file | changed-line mutants | outcome |
| --- | --- | --- |
| `LicenseGuardAttribute.cs` | 7 | all killed: both `RefuseAboveTheLimit` call statements removed (49, 54), the four null-guard mutations (63), the dropped `!` around `Exceeded(storedUnits(units))` (70) |
| `TeamRepository.cs` | 1 (+1 CompileError) | `Count()` predicate `_ => true` to `false` killed (81); `Count()` to `Sum()` does not compile, never tested |
| `PortfolioRepository.cs` | 1 (+1 CompileError) | as for `TeamRepository.cs` (111) |
| `UnitReader.cs` | 0 (2 CompileError) | `TeamCount()`/`PortfolioCount()` are plain delegations; only `Count()` to `Sum()` was generated, and it does not compile |
| `UpdateServiceBase.cs` | 0 | the `foreach (var entity in StoredEntities(scope))` line has no mutator; the loop body is unchanged and its block-removal mutant is ignored by config |
| `TeamUpdater.cs`, `PortfolioUpdater.cs`, `ForecastUpdater.cs` | 0 | the expression-bodied `StoredEntities` overrides are a single service call returning a list; Stryker.NET generates no mutant for them |

### Closed by this pass

None needed: no mutant on a changed line survived.

### Accepted survivors

None on changed lines. The known gap, `ForecastUpdater.StoredEntities` having no driving test, produced no mutant, so the
run neither shows nor hides it. Its wiring has the same shape as the `TeamUpdater` and `PortfolioUpdater` overrides, which
`TeamUpdaterTest` and `PortfolioUpdaterTest` drive through `UpdateAll`.

### Tests added

None.
