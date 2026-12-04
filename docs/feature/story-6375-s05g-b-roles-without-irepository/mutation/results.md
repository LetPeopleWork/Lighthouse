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
