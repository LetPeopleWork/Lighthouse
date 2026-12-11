# Mutation results: Story 6785

Run 2026-12-11 on frozen code. Fast tests only (no web host, no container, no live tracker). Config:
`stryker.6785.backend.json`.

**83 %** on the lines this Story changed: 48 of 58 tested mutants killed. The run killed 47; the 48th showed that no test
noticed when a Delivery only loses a Feature, so a row was added and seen to fail on that mutant by hand.

What survives on the changed lines is older code that moved along or sits beside the change (the all-done marker, a
completion that cannot be built, which conflicts a refresh may let go of), a null guard, and two mutants that change
nothing (the order of Features and the early answer for no ids, both settled again by the caller).

The whole files score 82 % (287 of 350); the controller and the repository hold older code that tests with a host cover.
