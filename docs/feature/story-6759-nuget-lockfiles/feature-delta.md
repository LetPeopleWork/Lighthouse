# Story 6759 — Pin NuGet packages with lockfiles

ADO: Story 6759 (no parent Epic; tagged Continuous Improvement, Release Notes).
Origin: a prospective customer's security review (2026-12-03) found no `packages.lock.json` in the backend.

## Wave Decisions

- The maintainer chose to **skip DISCUSS and DESIGN** (2026-12-04): this is a build-configuration change with no
  product or domain decision.
- **DEVOPS** ran as the one real wave (below).
- **DELIVER** ran directly, without nwdes: no public behaviour to write a test for. The proof is the locked restores
  and negative controls listed in the commit `build(backend): pin NuGet packages with lockfiles`, CI on that commit,
  and one independent review (Haiku) before the push.

## DEVOPS

- **Restore sites:** the `build-backend` composite action (CI build and every package job), `ci_sbom.yml`, and the
  `Dockerfile`. GitHub sets `CI=true`, so `RestoreLockedMode` in `Lighthouse.Backend/Directory.Build.props` covers CI;
  the Dockerfile passes `--locked-mode` itself.
- **Runtimes:** the lockfile records the runtime set, and locked mode fails (NU1004) when a publish asks for a runtime
  outside it. `RuntimeIdentifiers` gained `osx-arm64`, which the macOS package publishes. The Docker restore dropped
  `-a $TARGETARCH`, which would have put `linux-arm64` into every lockfile and never shaped the image.
- **Usage data:** N/A, because this is build infrastructure and the user sees nothing.

## Open: prove Renovate refreshes the lockfiles

**The Story stays Resolved, not Closed, until this is proven.**

Renovate's docs only confirm lock file maintenance for `packages.lock.json`; they do not say that an ordinary NuGet
update PR regenerates the lockfiles, nor which .NET SDK Renovate runs the restore with (the repo has no
`global.json`). Proof is the first Renovate PR that bumps a NuGet package after this change:

- **Proven** when that PR also changes the matching `packages.lock.json` files and its CI is green. Then close the
  Story.
- **Not proven** when the PR changes only a `.csproj` or `Directory.Build.props` and CI fails with NU1004, or the PR
  reports an artifact update error. It will not automerge (the failure is safe). Then fix the Renovate config
  (for example a `global.json` or `constraints.dotnet`) under this Story and wait for the next PR.
