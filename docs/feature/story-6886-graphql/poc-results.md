# PoC results: the Deliveries tab over GraphQL (2026-12-23)

**Question.** Is a feature simpler to build over GraphQL than over REST, so that the whole API should move?

**Answer.** It works, and nothing found stands in the way. It is safer, not shorter: a field needs as many edits as today,
but a mismatch between backend and screen stops the build instead of staying unseen. The decision is the maintainer's.

**Built.** The real Deliveries tab of a unit, with a switch (`?api=graphql` / `?api=rest`): the list with forecasts and items,
archiving, and the metrics history. Everything else on the tab stays REST. Throwaway code on the branch
`worktree-iterative-giggling-pancake`, never to be merged.

## Against the agreed criteria

| Criterion | Result |
|---|---|
| One more field touches fewer places | **No, the same number.** Two by hand each: REST the DTO and the frontend schema, GraphQL the C# type and the query. Both also regenerate a file. |
| Refusals and conflicts at least as clear | **Yes.** Archiving returns one of six named outcomes. A new outcome does not compile in the frontend until it has an answer. |
| A forgotten access check is caught | **Yes.** A test names every entry field that does not declare how it checks access. |
| Tests not slower or harder | **Yes.** 12 tests in about 10 s without a web host, using the real access rules. |
| Not much special plumbing | **Acceptable.** About 260 lines in the backend and 210 in the frontend plus the queries; much of it is needed once. |
| The maintainer enjoys it | Open |

## What the field comparison showed

The field was a real gap: archived items never show their link. The backend stores it, the REST answer leaves it out, and the
frontend schema accepts that it is missing, so nothing failed. Over GraphQL, asking for the field before the backend had it
stopped the type generation with the line and the field name. **The gap is still open on `main`**; the fix is one property
on `DeliveryFeatureMetricDto` plus the regenerated OpenAPI file.

Types generated from the OpenAPI document (#6716) would catch the same mistake. This gain is therefore not GraphQL's alone.

## Measured (debug build, SQLite, demo data)

| | REST | GraphQL |
|---|---|---|
| Delivery list, 7 active and 2 archived | 45 ms | 50 ms |
| Items of the unit (20) | 28 ms | 37 ms |
| Two years of history, 40 items a day | 273 ms, 4.6 MB | 189 ms, 4.6 MB |
| The same, only the burnup's fields | not possible | 65 ms, 47 KB |

Speed is no reason to move. The default cost limits let every query of the tab through and refused one asking for 100 histories at once.
 Asking only for what a chart needs is a real gain where answers are large.

## What we learned

- **Logic has to leave the controllers first.** Archiving, the delivery rows and the item rows moved into classes that both APIs
  call. That is the subject of #6387, and #6388 for the DTOs (Epic #6508). On a yes, #6387 shrinks: take the logic out module
  by module just before that module's GraphQL part, and skip splitting controllers that will go away. On a no it stays as written.
- **MVC filters do not run for GraphQL.** Blocked mode and turning exceptions into answers had to be done again. Every other
  filter needs the same question during a move.
- **Mark injected services with `[Service]`.** Otherwise a service that is not registered is taken for user input.
- **No maps with free keys.** Remaining and total work per unit became lists.
- **REST DTOs were reused as schema types** to stay quick. That breaks our own rule that schema types are their own types, and
  some `...Dto` names show in the schema. The real build needs its own types.
- **Generated frontend types stay out of git.** They break Sonar rule S4782, and our commit check refuses them. The build and the
  tests write them from the committed `schema.graphql` instead.
- **Two sets of models remain in the frontend.** Generated types are mapped into the hand-written `Delivery` class, once with a
  forced cast. The gain is complete only when screens use the generated types directly.
- **The list shows an empty area while it loads,** in both styles. That is so today; a move is the moment to fix it.

## Not tested

Docker, Windows, macOS, Standalone, PostgreSQL, and what Sonar says. The spike ran the published linux-x64 program, not this PoC.
