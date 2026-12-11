# Mutation results: Story 6788

Run 2026-12-11 on frozen code. Fast tests only (no web host, no container, no live tracker). Config:
`stryker.6788.backend.json`. It mutates the two entities, `BlackoutPeriod` and `RecurringBlackoutRule`.

**92.3 %**: 24 of 26 tested mutants killed.

The two survivors replace the empty default of `Description` in each entity. They are equivalent: the public
constructor sets the description, and loading a stored row sets it from a required column.
