# Mutation results: Story 6784

Run 2026-12-11 on frozen code. Fast tests only (no web host, no container, no live tracker). Config:
`stryker.6784.backend.json`.

**97 %** on the lines this Story changed: 33 of 34 tested mutants killed. The survivor is the empty default text of a
note, which `Write` and EF both overwrite.

The whole files score 72.6 %, because the two Delivery controllers are mutated in full. What survives or has no test
there is older code (archiving, forecast publishing, cancellation), which tests that start a host cover; this run leaves
those out.
