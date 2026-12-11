# Mutation results: Story 6782

Run 2026-12-11 on frozen code. Fast tests only (no web host, no container, no live tracker). Config:
`stryker.6782.backend.json`. It mutates the three values, the list refusal, the filter and the two settings checks.

**95.4 %**: 188 of 196 tested mutants killed, 8 survived, and 1 more has no test.

| Survivor | Why it stays |
|---|---|
| `ExceptionHandled = true` in the filter (2) | Equivalent: a filter that sets a result has handled the exception |
| `?? []` after the wait states (3) | Null only for a body or a unit without wait states, where the rule has nothing to judge; as before this Story |
| The message of the list refusal | Nobody reads it: the answer carries the list |
| `entry == null ? -1 : …` in the cycle times | Equivalent: the position of a missing entry is -1 as well |
| The order of two rule set checks for a Team | Older than this Story, untouched |
