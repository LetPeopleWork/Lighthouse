# Composite Actions (internal)

This directory contains minimal composite actions used across Lighthouse CI workflows:

- `build-frontend` - builds frontend with the Node version from `.nvmrc` and the pnpm version from `packageManager`, and runs its tests when `run-tests` is set.
- `build-backend` - builds backend using .NET 11. `publish` names the targets to publish self-contained to `artifacts/publish/<target>`: any of `win-x64`, `linux-x64` and `osx-arm64`, separated by spaces. With targets it builds `Lighthouse.Shipped.slnf`, the app and its migrations without the tests. Without targets it builds the whole solution and publishes nothing.
- `build-docs` - builds the docs site into `docs/_site`. `pages.yml` publishes it from main; on a pull request the check `Docs site` only builds it.
- `package-app` - builds frontend & backend and uploads artifacts used for releases.

Notes:
- SonarCloud is not part of the build actions. `ci_sonar_gates.yml` analyses the changed stacks in one job beside the tests.

Design principles:
- Minimal inputs: versions and paths are embedded in the composite actions to keep callers simple.
- Reuse: workflows call these composites to avoid duplicating build steps.

Pinning external actions:
- Every `uses:` is pinned as `@<sha> # <version>`, so Renovate can keep it current. The workflow-scripts check rejects any other form.

Dependency updates:
- Renovate (`renovate.json` at the repository root) proposes an update once a release is 7 days old.
- Updates merge themselves when the required checks pass.
- Some wait for a maintainer instead: Node and pnpm majors, .NET runtime image majors, Ruby versions, Postgres, and chart value updates.
- Security fixes skip the 7-day wait.
- A vulnerable indirect dependency gets no bot update, even when GitHub's vulnerability alerts flag it. The pnpm audit on main catches it, and a maintainer adds an override.
