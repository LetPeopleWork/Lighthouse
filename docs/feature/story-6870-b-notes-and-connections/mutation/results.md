# Mutation testing: Story 6870 B (delivery notes and connection settings)

Run 2026-12-24 on frozen code, in two runs. The gate is 80 %.

| Stack | Score | Tested | Killed | Survived | No coverage | Wall clock |
|---|---|---|---|---|---|---|
| Backend (Stryker.NET) | **86.65 %** | 352 | 305 | 29 | 18 | 3 m 34 s and 4 m 04 s |
| Frontend | N/A, because no frontend file changed | | | | | |

**The lines this feature changed: 39 of 41 killed.** The score counts the uncovered mutants as not killed.

## The two runs

- The first run (`stryker.6870-b.backend.json`) covered all seven files and scored 77.27 % (272 of 352). It left out test
  classes that cover older parts of `WorkTrackingSystemConnection.cs`, which scored 74 of 127.
- The second run (`stryker.6870-b.connection.backend.json`) measured that one file again with ten more test classes: 107 of
  127, 84.25 %. The table above takes this file from the second run and the other six from the first.
- No production code and no test changed between the runs. The branch was rebased in between; `main` had not touched any of
  the seven files.

| File | Killed | Survived | No coverage | On changed lines |
|---|---|---|---|---|
| `DeliveryNotesController.cs` | 31 | 1 | 0 | 2 of 3 killed |
| `DeliveryNoteCommands.cs` | 4 | 0 | 0 | 4 of 4 killed |
| `DeliveryNoteStore.cs` | 6 | 0 | 0 | 6 of 6 killed |
| `DeliveryNoteQueries.cs` | no mutant to test | | | |
| `WorkTrackingSystemConnectionController.cs` | 70 | 4 | 0 | 2 of 2 killed |
| `WorkTrackingSystemConnection.cs` | 107 | 15 | 5 | 15 of 15 killed |
| `WorkTrackingSystemFactory.cs` | 87 | 9 | 13 | 10 of 11 killed |

## Accepted survivors on changed lines

- **`Single` to `SingleOrDefault` in `WorkTrackingSystemFactory`**: with the option present both do the same, and without it
  both throw. The options come from the factory itself, so one is always there.
- **The request's cancellation token in `DeliveryNotesController`**: the unit tests cancel no request.

## Accepted survivors on older lines

- **`WorkTrackingSystemConnection`**: the calls that keep the stored level defaults in step with the older per-unit fields,
  two null guards, the text of one exception, and three small members the selected classes do not call. This feature did not
  touch them. A test elsewhere may cover them; the filter leaves out tests that start a host.
- **`WorkTrackingSystemConnectionController`**: the words of one refusal, and the licence condition for sent mappings.
- **`WorkTrackingSystemFactory`**: empty default values, a debug log line, one exception text, and the ServiceNow options, which
  no selected class asks for.

## Not mutated

- `DemoDataFactory`: one line that hands over to the factory above.
- `PromisesModule` and the interfaces: registration and signatures only.
