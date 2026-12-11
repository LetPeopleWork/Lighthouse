# Mutation results: Story 6781

Run 2026-12-11 on frozen code, rebased onto `origin/main` `cb353bf6c`.

**Backend: 97.4 %** (38 of 39 mutants killed). Fast tests only (no web host, no container, no live tracker). Config:
`stryker.6781.backend.json`: the shared checks of Team and Portfolio and the staleness check. The survivor swaps
which refusal wins when the stage rules and another rule set are both wrong.

**Frontend: 93 %** (25 of 27). StrykerJS does not start on `main`: the security pin of `cross-spawn` to 8.0.0 removed
the default export that Stryker's `execa` imports. So the changed lines were broken by hand, one at a time, against the
tests of the wizards and the two hooks. The first round caught 16; five hook tests were added and catch nine more. Not
caught:

- a list body that holds something other than texts: the server sends none;
- the error box shown on every wizard step: the steps before never hold an error, so nothing changes.
