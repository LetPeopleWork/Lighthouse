# Mutation results: Story 6384 S10 C

Run 2026-12-10 on frozen code, rebased onto `origin/main` `aea3dcc27`. Fast tests only (no web host, no container, no
live tracker). Config: `stryker.6384-c.backend.json`. Two later passes ran single files against test classes that the
first selection had left out; a mutant counts as killed when one of the three killed it.

**On the changed lines: 79.1 %** (91 of 115 mutants killed). Ten of the 24 others only change the wording of a log line
or of the message for a wrong pairing. **Without those: 86.7 %** (91 of 105).

Not killed by the fast tests, and changing more than wording:

- `WorkItemService.cs`: a Portfolio whose connection is gone, which the foreign key forbids; and the sweep that closes
  blocked periods of Features that left the query, a line that only changed its argument.
- `APIHelpers.cs`: whether the refinement view reads the connection, covered by the host tests of the refinement
  routes, which this run leaves out; and the Team metrics helper, covered by the S3 oracle.
- `TeamController.cs`, `TeamsController.cs`, `PortfoliosController.cs`, `PortfolioController.cs`: an object initialiser
  whose value the next call sets again, the placeholder for a connection that does not exist, and calls whose argument
  is now the pair; the save and create routes' host tests cover them.
- `UnitOnItsConnection.cs`: the guard against no unit at all, which no caller can reach.

The five connectors are not in the run: their change is a type in place of another, which the compiler checks and the
S1 oracle pins.
