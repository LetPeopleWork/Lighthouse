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
